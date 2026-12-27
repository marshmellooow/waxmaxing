using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace WaxMaxing.Network
{
    [DisallowMultipleComponent]
    public sealed class CoopSession : MonoBehaviour
    {
        const string Channel = "waxmaxing/1";
        static readonly string[] NoPlayers = new string[0];
        CoopIdentity identity;
        Task<CoopIdentity> openingProfile;
        CoopProtocol protocol;
        NetworkManager manager;
        UnityTransport transport;
        bool hosting, registered;
        double relayDeadline;
        IUnityServices testServices;
        string testProfile;
        Task<IRelayService> signingIn;
        int generation;
        Func<byte[]> capture;
        Action<byte[]> restore, apply;
        Action<string,byte[]> command;

        public string LocalPlayerId { get { return identity == null ? null : identity.Id; } }
        public string HostPlayerId { get { return protocol == null ? null : protocol.HostId; } }
        public bool IsHost { get { return protocol != null && hosting; } }
        public bool IsConnected { get { return protocol != null && protocol.Connected; } }
        public bool IsBusy { get { return protocol != null || (manager && manager.ShutdownInProgress); } }
        public IList<string> PlayerIds { get { return protocol == null ? (IList<string>)NoPlayers : protocol.Members; } }
        public string JoinCode { get; private set; }
        public long BytesSent { get { return protocol == null ? 0 : protocol.BytesSent; } }
        public long BytesReceived { get { return protocol == null ? 0 : protocol.BytesReceived; } }
        public long PayloadBytesSaved => protocol?.PayloadBytesSaved ?? 0;
        public event Action<string> PlayerJoined, PlayerLeft, StatusChanged;
        public event Action<string,byte[]> PresenceReceived;

        public void Configure(string profileFolder, Func<byte[]> snapshot, Action<byte[]> load,
            Action<byte[]> applyDelta, Action<string,byte[]> handleCommand)
        {
            if (IsBusy) throw new InvalidOperationException("Die Werkstatt ist verbunden.");
            if (openingProfile != null) throw new InvalidOperationException("Das Profil wird bereits geöffnet.");
            if (identity == null) identity = CoopIdentity.Open(profileFolder);
            SetHandlers(snapshot, load, applyDelta, handleCommand);
        }

        internal Task PrepareProfile(string profileFolder)
        {
            if (identity != null || openingProfile != null) throw new InvalidOperationException("Profil bereits geöffnet.");
            openingProfile = Task.Run(() => CoopIdentity.Open(profileFolder));
            return openingProfile;
        }

        internal void ConfigurePrepared(Func<byte[]> snapshot, Action<byte[]> load,
            Action<byte[]> applyDelta, Action<string,byte[]> handleCommand)
        {
            var ready = openingProfile;
            if (ready == null || !ready.IsCompleted) throw new InvalidOperationException("Profil noch nicht bereit.");
            openingProfile = null;
            identity = ready.GetAwaiter().GetResult();
            SetHandlers(snapshot, load, applyDelta, handleCommand);
        }

        void SetHandlers(Func<byte[]> snapshot, Action<byte[]> load,
            Action<byte[]> applyDelta, Action<string,byte[]> handleCommand)
        {
            capture = snapshot;
            restore = load;
            apply = applyDelta;
            command = handleCommand;
        }

        void EnsureManager()
        {
            if (manager != null) return;
            var go = new GameObject("WaxMaxing • Netzwerk");
            go.SetActive(false);
            transport = go.AddComponent<UnityTransport>();
            manager = go.AddComponent<NetworkManager>();
            manager.NetworkConfig = new NetworkConfig {
                NetworkTransport = transport, ProtocolVersion = 11, TickRate = 30,
                EnableSceneManagement = false, ForceSamePrefabs = false
            };
            manager.OnServerStarted += OnServerStarted;
            manager.OnClientStarted += Register;
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
            manager.OnClientStopped += OnStopped;
            manager.OnTransportFailure += TransportFailed;
            go.SetActive(true);
        }

        bool Begin(bool asHost)
        {
            if (identity == null) throw new InvalidOperationException("Configure muss zuerst aufgerufen werden.");
            if (IsBusy || manager != null && (manager.IsListening || manager.ShutdownInProgress))
            {
                Notify("Die vorherige Verbindung ist noch aktiv.");
                return false;
            }
            EnsureManager();
            generation++;
            hosting = asHost;
            registered = false;
            protocol = new CoopProtocol(identity, hosting, () => Time.realtimeSinceStartupAsDouble) {
                Transmit = Send, Disconnect = Reject,
                Capture = capture, Restore = restore, Apply = apply, Command = command,
                Joined = id => PlayerJoined?.Invoke(id), Left = id => PlayerLeft?.Invoke(id),
                Status = Notify, Presence = (id,data) => PresenceReceived?.Invoke(id,data)
            };
            return true;
        }

        public bool HostDirect(ushort port, bool loopbackOnly = false)
        {
            if (port == 0 || !Begin(true)) return false;
            transport.SetConnectionData("127.0.0.1", port, loopbackOnly ? "127.0.0.1" : "0.0.0.0");
            if (manager.StartHost()) { Notify("Werkstatt geöffnet · UDP " + port); return true; }
            Close(); Notify("Der Netzwerkport konnte nicht geöffnet werden."); return false;
        }

        public bool JoinDirect(string address, ushort port)
        {
            if (string.IsNullOrWhiteSpace(address) || port == 0 || !Begin(false)) return false;
            transport.SetConnectionData(address.Trim(), port);
            if (manager.StartClient()) { Notify("Verbindung zur Werkstatt wird aufgebaut …"); return true; }
            Close(); Notify("Die Verbindung konnte nicht gestartet werden."); return false;
        }

        public Task<bool> HostRelayAsync() => StartRelay(true, null);
        public Task<bool> JoinRelayAsync(string code) => StartRelay(false, NormalizeCode(code));

        public static string NormalizeCode(string input)
        {
            if (string.IsNullOrEmpty(input) || input.Length > 64) return "";
            var result = new System.Text.StringBuilder(8);
            foreach (char ch in input)
            {
                if (char.IsWhiteSpace(ch) || ch == '-') continue;
                char next = char.ToUpperInvariant(ch);
                if ((next < 'A' || next > 'Z') && (next < '0' || next > '9')) return "";
                result.Append(next);
            }
            return result.Length >= 5 && result.Length <= 12 ? result.ToString() : "";
        }

        // Only the explicit live check uses independent SDK profiles in a single process.
        internal void UseRelayTestProfile(string name, bool additionalGuest)
        {
            if (IsBusy || !Application.isBatchMode) throw new InvalidOperationException();
            testProfile = name;
            if (additionalGuest) testServices = UnityServices.CreateServices();
        }

        async Task<IRelayService> SignIn()
        {
            var options = new InitializationOptions();
            if (testProfile != null) options.SetProfile(testProfile);
            if (testServices == null)
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                    await UnityServices.InitializeAsync(options);
            }
            else if (testServices.State != ServicesInitializationState.Initialized)
                await testServices.InitializeAsync(options);
            var auth = testServices == null ? AuthenticationService.Instance : testServices.GetAuthenticationService();
            if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            return testServices == null ? RelayService.Instance : testServices.GetRelayService();
        }

        public bool RelayBound => transport && manager && manager.IsListening && !manager.ShutdownInProgress
            && transport.GetNetworkDriver().IsCreated
            && transport.GetNetworkDriver().GetRelayConnectionStatus() == RelayConnectionStatus.Established;

        async Task<bool> StartRelay(bool asHost, string code)
        {
            if (!asHost && string.IsNullOrEmpty(code))
            {
                Notify("Bitte gib den vollständigen Einladungscode des Hosts ein.");
                return false;
            }
            if (string.IsNullOrWhiteSpace(Application.cloudProjectId))
            {
                Notify("Diese Spielversion unterstützt nur LAN. Bitte lade die Online-Version.");
                return false;
            }
            if (!Begin(asHost)) return false;
            int attempt = generation;
            relayDeadline = Time.realtimeSinceStartupAsDouble + 45;
            try
            {
                Notify("Online-Zugang wird verbunden …");
                // An in-flight sign-in may finish after the user cancelled the previous attempt.
                if (signingIn == null || signingIn.IsCompleted) signingIn = SignIn();
                var relay = await signingIn;
                if (attempt != generation) return false;

                // Only an invitation is needed. The host owns the world and Relay owns the
                // allocation lifetime, so there is no separate lobby to keep alive or rejoin.
                RelayServerData data;
                if (asHost)
                {
                    Notify("Private Online-Schicht anlegen");
                    var allocation = await relay.CreateAllocationAsync(3);
                    if (attempt != generation) return false;
                    data = allocation.ToRelayServerData("dtls");
                    code = await relay.GetJoinCodeAsync(allocation.AllocationId);
                }
                else
                {
                    Notify("Einladungscode prüfen");
                    var allocation = await relay.JoinAllocationAsync(code);
                    if (attempt != generation) return false;
                    data = allocation.ToRelayServerData("dtls");
                }
                if (attempt != generation) return false;
                if (string.IsNullOrEmpty(code)) throw new InvalidOperationException();
                Notify("Sichere Verbindung aufbauen");
                transport.SetRelayServerData(data);
                if (!(asHost ? manager.StartHost() : manager.StartClient())) throw new InvalidOperationException();
                // NGO starts locally before the encrypted Relay bind is confirmed.
                while (attempt == generation && !RelayBound)
                {
                    if (!manager.IsListening || manager.ShutdownInProgress) throw new InvalidOperationException();
                    await Task.Yield();
                }
                if (attempt != generation) return false;
                JoinCode = code;
                relayDeadline = asHost || IsConnected ? 0 : Time.realtimeSinceStartupAsDouble + 30;
                Notify(asHost ? "Online-Schicht offen. Mit Esc siehst du den Code wieder."
                              : "Werkstatt gefunden. Revier wird geladen.");
                return true;
            }
            catch (Exception error)
            {
                if (attempt == generation)
                {
                    Close();
                    // Avoid recording the invitation, authentication tokens or service response bodies.
                    string reason = error is RequestFailedException request ? request.ErrorCode.ToString() : error.GetType().Name;
                    Debug.LogWarning("WAX_RELAY_ERROR " + reason);
                    Notify(RelayFailure(error, asHost));
                }
                return false;
            }
        }

        static string RelayFailure(Exception error, bool asHost)
        {
            if (error is RelayServiceException relay)
            {
                switch (relay.Reason)
                {
                    case RelayExceptionReason.JoinCodeNotFound:
                    case RelayExceptionReason.AllocationNotFound:
                    case RelayExceptionReason.EntityNotFound:
                    case RelayExceptionReason.Gone:
                        return "Code ungültig oder abgelaufen. Frag den Host nach dem aktuellen Code.";
                    case RelayExceptionReason.RateLimited:
                        return "Zu viele Versuche. Warte kurz und versuche es erneut.";
                    case RelayExceptionReason.PaymentRequired:
                    case RelayExceptionReason.InactiveProject:
                    case RelayExceptionReason.Forbidden:
                        return "Unity Relay ist momentan nicht verfügbar. LAN bleibt möglich.";
                    case RelayExceptionReason.NetworkError:
                    case RelayExceptionReason.RequestTimeOut:
                        return "Unity Relay ist nicht erreichbar. Prüfe deine Internetverbindung.";
                }
            }
            return asHost ? "Online-Schicht konnte nicht starten. Prüfe deine Internetverbindung."
                          : "Beitritt fehlgeschlagen. Prüfe den Code und ob ein Platz frei ist.";
        }

        void OnServerStarted()
        {
            Register();
            protocol?.StartHost();
        }

        void Register()
        {
            if (registered || protocol == null) return;
            manager.CustomMessagingManager.RegisterNamedMessageHandler(Channel, Receive);
            registered = true;
        }

        void OnConnected(ulong handle)
        {
            if (hosting) protocol?.AddConnection(handle);
        }

        void OnDisconnected(ulong handle)
        {
            if (protocol == null) return;
            if (hosting) protocol.DropConnection(handle);
            else if (handle == manager.LocalClientId || handle == NetworkManager.ServerClientId)
            {
                string reason = manager.DisconnectReason;
                Close();
                Notify(string.IsNullOrWhiteSpace(reason) ? "Verbindung zur Werkstatt beendet." : reason);
            }
        }

        void OnStopped(bool wasHost)
        {
            registered = false;
            if (protocol == null) return;
            Close();
            Notify("Verbindung zur Werkstatt beendet.");
        }

        void Reject(ulong handle, string reason)
        {
            if (hosting && handle != NetworkManager.ServerClientId) manager.DisconnectClient(handle, reason);
            else { Close(); Notify(reason); }
        }

        void Send(ulong handle, byte[] data, bool reliable)
        {
            if (!manager.IsListening || manager.ShutdownInProgress) return;
            using (var writer = new FastBufferWriter(data.Length, Allocator.Temp))
            {
                writer.WriteBytesSafe(data);
                manager.CustomMessagingManager.SendNamedMessage(Channel, handle, writer,
                    reliable ? NetworkDelivery.ReliableSequenced : NetworkDelivery.UnreliableSequenced);
            }
        }

        void Receive(ulong from, FastBufferReader reader)
        {
            int length = reader.Length - reader.Position;
            if (length < 1 || length > CoopProtocol.MaxPacket || protocol == null) return;
            var data = new byte[length];
            reader.ReadBytesSafe(ref data, length);
            protocol.ReceiveOwned(from, data);
            if (relayDeadline > 0 && !hosting && protocol != null)
                relayDeadline = protocol.Connected ? 0 : Time.realtimeSinceStartupAsDouble + 30;
        }

        public void SendCommand(byte[] data) { protocol?.Submit(data); }
        public void SendPresence(byte[] data) { protocol?.SubmitPresence(data); }
        public void PublishDelta(byte[] data) { protocol?.Publish(data); }
        public void RequestSnapshot() { protocol?.RequestSnapshot(); }
        void Update()
        {
            if (relayDeadline > 0 && Time.realtimeSinceStartupAsDouble >= relayDeadline)
            {
                Close();
                Notify("Die Verbindung dauert zu lange. Prüfe dein Netz und versuche es erneut.");
                return;
            }
            protocol?.Tick();
        }
        void Notify(string message) { StatusChanged?.Invoke(message); }

        public void Close()
        {
            // Let Open finish its atomic write. Release an unclaimed result even after
            // Unity has stopped dispatching continuations on the main thread.
            if (openingProfile != null)
            {
                openingProfile.ContinueWith(static done => {
                    if (done.IsFaulted) done.Exception.Handle(_ => true);
                    else if (!done.IsCanceled) done.Result.Dispose();
                }, System.Threading.CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                openingProfile = null;
            }
            generation++;
            JoinCode = null;
            relayDeadline = 0;
            var old = protocol;
            protocol = null;
            old?.Close();
            if (manager != null && manager.IsListening && !manager.ShutdownInProgress) manager.Shutdown();
        }

        void TransportFailed()
        {
            if (protocol == null) return;
            Close();
            Notify("Die Netzwerkverbindung wurde unterbrochen. Bitte neu verbinden.");
        }

        void OnDestroy()
        {
            Close();
            if (manager != null)
            {
                manager.OnServerStarted -= OnServerStarted;
                manager.OnClientStarted -= Register;
                manager.OnClientConnectedCallback -= OnConnected;
                manager.OnClientDisconnectCallback -= OnDisconnected;
                manager.OnClientStopped -= OnStopped;
                manager.OnTransportFailure -= TransportFailed;
                Destroy(manager.gameObject);
            }
            identity?.Dispose();
        }
    }
}
