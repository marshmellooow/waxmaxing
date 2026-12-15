"""Run four Windows players through isolated, impaired localhost UDP links.

python Tools/Tests/NetPlayers.py Builds/M2/Windows/WaxMaxing.exe --seconds 30
python Tools/Tests/NetPlayers.py Builds/M3/Windows/WaxMaxing.exe --seconds 1800
python Tools/Tests/NetPlayers.py --check-link
"""
import argparse
import csv
import ctypes
from ctypes import wintypes
from functools import lru_cache
import heapq
import json
import math
import os
from pathlib import Path
import random
import selectors
import shutil
import socket
import statistics
import subprocess
import tempfile
import time
import uuid


def local_socket():
    sock = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)
    sock.bind(("127.0.0.1", 0))
    sock.setblocking(False)
    return sock


class Counters(ctypes.Structure):
    _fields_ = [("size", wintypes.DWORD), ("faults", wintypes.DWORD),
                ("peak", ctypes.c_size_t), ("working", ctypes.c_size_t)] + [
                    (name, ctypes.c_size_t) for name in
                    ("paged_peak", "paged", "nonpaged_peak", "nonpaged", "pagefile", "pagefile_peak")]


@lru_cache(maxsize=1)
def memory_api():
    kernel = ctypes.WinDLL("kernel32", use_last_error=True)
    kernel.OpenProcess.argtypes = [wintypes.DWORD, wintypes.BOOL, wintypes.DWORD]
    kernel.OpenProcess.restype = wintypes.HANDLE
    kernel.K32GetProcessMemoryInfo.argtypes = [wintypes.HANDLE, ctypes.POINTER(Counters), wintypes.DWORD]
    kernel.CloseHandle.argtypes = [wintypes.HANDLE]
    return kernel


def windows_working_set(pid):
    kernel=memory_api()
    handle = kernel.OpenProcess(0x0410, False, pid)  # query information and read memory counters
    if not handle:
        raise ctypes.WinError(ctypes.get_last_error())
    try:
        counters = Counters(size=ctypes.sizeof(Counters))
        if not kernel.K32GetProcessMemoryInfo(handle, ctypes.byref(counters), counters.size):
            raise ctypes.WinError(ctypes.get_last_error())
        return counters.working
    finally:
        kernel.CloseHandle(handle)


class Link:
    """Each client gets its own pair of localhost sockets. UTP owns all retries."""
    def __init__(self, host_port):
        self.host = ("127.0.0.1", host_port)
        self.select = selectors.DefaultSelector()
        self.pending = []
        self.count = self.dropped = self.wire_bytes = 0
        self.sockets = []

    def add(self, seed):
        front, back = local_socket(), local_socket()
        self.sockets.extend((front, back))
        client = [None]
        self.select.register(front, selectors.EVENT_READ, (True, back, client, random.Random(seed)))
        self.select.register(back, selectors.EVENT_READ, (False, front, client, random.Random(seed+1)))
        return front.getsockname()[1]

    def step(self, timeout=.01):
        if not self.sockets:
            time.sleep(timeout)
            return
        now = time.monotonic()
        if self.pending:
            timeout = max(0, min(timeout, self.pending[0][0] - now))
        for key, _ in self.select.select(timeout):
            incoming, out, client, rng = key.data
            for _ in range(128):
                try:
                    data, source = key.fileobj.recvfrom(65535)
                except BlockingIOError:
                    break
                except ConnectionResetError:
                    break  # Windows may signal the previous datagram's closed port.
                if incoming:
                    if client[0] is None:
                        client[0] = source
                    if client[0] != source:
                        continue
                    target = self.host
                elif source == self.host and client[0]:
                    target = client[0]
                else:
                    continue
                self.count += 1
                self.wire_bytes += len(data)
                if rng.random() < .02:
                    self.dropped += 1
                    continue
                heapq.heappush(self.pending, (time.monotonic()+.075, self.count, out, target, data))
        while self.pending and self.pending[0][0] <= time.monotonic():
            _, _, out, target, data = heapq.heappop(self.pending)
            out.sendto(data, target)

    def close(self):
        self.select.close()
        for sock in self.sockets:
            sock.close()


def check_link():
    host, client = local_socket(), local_socket()
    link = Link(host.getsockname()[1])
    rtt = []
    try:
        port = link.add(20261129)
        start = time.monotonic()
        sent = {}
        for i in range(125):
            packet = i.to_bytes(2, "big")
            sent[packet] = time.monotonic()
            client.sendto(packet, ("127.0.0.1", port))
            link.step(0)
        while time.monotonic() < start + 1:
            link.step(.005)
            for sock in (host, client):
                while True:
                    try:
                        packet, src = sock.recvfrom(1024)
                    except BlockingIOError:
                        break
                    if sock is host:
                        host.sendto(packet, src)
                    else:
                        rtt.append(1000*(time.monotonic()-sent[packet]))
        assert 85 < len(rtt) < 125 and link.dropped > 0 and min(rtt) >= 149
        print(f"PASS localhost UDP delay/loss; {len(rtt)}/125 echoes,"
              f" median RTT {statistics.median(rtt):.1f} ms, {link.dropped}/{link.count} datagrams dropped")
    finally:
        link.close()
        host.close()
        client.close()


def summarize(run_dir):
    record=json.loads((run_dir/"result.json").read_text(encoding="utf-8"))
    with (run_dir/"working-set-and-udp.csv").open(encoding="utf-8-sig",newline="") as src:
        windows=list(csv.DictReader(src,delimiter=";"))
    if not windows:
        raise ValueError("Windows-Messreihe leer.")
    roles=[]
    for role in range(4):
        path=max(run_dir.glob(f"frames-{role}-*.csv"),key=lambda p:p.stat().st_size)
        with path.open(encoding="utf-8-sig",newline="") as src:
            frames=list(csv.DictReader(src,delimiter=";"))
        if not frames:
            raise ValueError(f"Frame-Messreihe leer für Rolle {role}.")
        def values(key):
            return [float(row[key]) for row in frames]
        def p95(key):
            seq=sorted(values(key))
            return seq[math.ceil(len(seq)*.95)-1]
        memory_key=("host_bytes","guest1_bytes","guest2_bytes","guest3_bytes")[role]
        player=dict(role=role,frame_windows=len(frames),p95_of_window_mean_frame_ms=p95("mean_frame_ms"),
                    max_single_frame_ms=max(values("max_frame_ms")),memory_first_bytes=int(windows[0][memory_key]),
                    memory_peak_bytes=max(int(w[memory_key]) for w in windows),memory_last_bytes=int(windows[-1][memory_key]))
        if "timed_gpu_frames" in frames[0]:
            player.update(p95_of_window_mean_main_cpu_ms=p95("main_thread_cpu_ms_per_frame"),
                          p95_of_window_mean_main_ms=p95("main_frame_mean_ms"),
                          max_single_main_ms=max(values("main_frame_max_ms")),
                          p95_of_window_mean_gpu_ms=p95("gpu_mean_ms"),max_single_gpu_ms=max(values("gpu_max_ms")),
                          mesh_queue_peak=int(max(values("mesh_queue_peak"))),collider_queue_peak=int(max(values("collider_queue_peak"))),
                          main_timed_frames=int(sum(values("timed_main_frames"))),gpu_timed_frames=int(sum(values("timed_gpu_frames"))))
        roles.append(player)
    span=float(windows[-1]["elapsed_s"])-float(windows[0]["elapsed_s"])
    traffic=int(windows[-1]["udp_payload_bytes"])-int(windows[0]["udp_payload_bytes"])
    summary=dict(duration_s=record["duration_s"],sampled_windows=len(windows),sampled_span_s=span,
                 measurement_udp_payload_bytes=traffic,measurement_udp_bytes_per_s=traffic/span,roles=roles)
    destination=run_dir/"profiling.json"
    destination.write_text(json.dumps(summary,indent=2),encoding="utf-8")
    print(destination)


def run(player, seconds, full_world, heat_pad_profile=None, build_stage=None):
    if not player.is_file():
        raise FileNotFoundError(f"Windows-Player zuerst bauen: {player}")
    if not 8 <= seconds <= 7200:
        raise ValueError("--seconds erlaubt 8 bis 7200 Sekunden")
    report_dir = Path(__file__).resolve().parents[2] / "Reports" / "Logs"
    report_dir.mkdir(parents=True, exist_ok=True)
    folder_stage=player.resolve().parent.parent.name
    stage=folder_stage if folder_stage in ("M2","M3","M4","M5","M6") else ("M4" if full_world else "M2")
    if build_stage is not None:
        stage=f"M{build_stage}"
    name = stage+"-NetPlayers-"
    if heat_pad_profile:
        name = stage+"-NetPlayers-Waerme-Pads-"
    run_dir = report_dir / (name + uuid.uuid4().hex[:12])
    run_dir.mkdir()
    with local_socket() as reserve:
        host_port = reserve.getsockname()[1]
    link = Link(host_port)
    procs = {}
    all_procs = []
    profiles = tempfile.TemporaryDirectory(prefix="WaxMaxing-QA-Profiles-")
    if heat_pad_profile:
        if not full_world:
            raise ValueError("--heat-pad-profile benötigt --full-world.")
        host_profile=Path(profiles.name)/"0"
        host_profile.mkdir()
        for asset in ("coop-profile.key","Werkstatt.wax"):
            shutil.copy2(heat_pad_profile/asset,host_profile/asset)
    deadline = time.monotonic() + seconds + 160
    measurement_start = None
    memory = []
    next_sample = 0
    metrics = (run_dir / "working-set-and-udp.csv").open("w", encoding="utf-8", buffering=1)
    metrics.write("elapsed_s;host_bytes;guest1_bytes;guest2_bytes;guest3_bytes;udp_datagrams;udp_drops;udp_payload_bytes\n")

    def launch(role, reconnect=False):
        port = host_port if role == 0 else link.add(20261129+role*10+int(reconnect)*2)
        log = run_dir / f"player-{role}{'-return' if reconnect else ''}.log"
        args = [str(player.resolve()), "-waxSilent", "-screen-fullscreen", "0",
                "-screen-width", "1920", "-screen-height", "1080", "-waxNetCheck",
                "-waxCheckRole", str(role), "-waxCheckPort", str(port), "-waxCheckDir",
                str(run_dir), "-waxCheckSeconds", str(seconds), "-logFile", str(log)]
        args.extend(["-waxCheckProfiles", profiles.name])
        if full_world:
            args.append("-waxCheckFullWorld")
        if heat_pad_profile:
            args.append("-waxCheckHeatPads")
        else:
            args.append("-batchmode")
        flags = subprocess.CREATE_NO_WINDOW if os.name == "nt" else 0
        procs[role] = subprocess.Popen(args, creationflags=flags)
        all_procs.append(procs[role])

    def wait_until(ready, context, exiting=None):
        nonlocal next_sample
        while not ready():
            for role, proc in procs.items():
                if role != exiting and proc.poll() is not None:
                    raise RuntimeError(f"Player {role} endet vor {context}: Exit {proc.returncode}")
            if time.monotonic() > deadline:
                raise TimeoutError(context)
            if measurement_start is not None and time.monotonic() >= next_sample:
                elapsed = time.monotonic()-measurement_start
                memory.append((round(elapsed, 3), *(windows_working_set(procs[i].pid) for i in range(4))))
                metrics.write(";".join(map(str, (*memory[-1], link.count, link.dropped, link.wire_bytes)))+"\n")
                next_sample = time.monotonic()+1
            link.step()

    def wait_marker(marker):
        wait_until((run_dir / marker).exists, marker)

    try:
        print(f"Berichte: {run_dir}", flush=True)
        launch(0)
        wait_marker("host-ready")
        launch(1)
        launch(2)
        wait_marker("late-ready")
        launch(3)
        wait_marker("four-ready")
        wait_marker("repaired")
        (run_dir / "disconnect").touch()
        wait_until(lambda: procs[1].poll() is not None and (run_dir / "member-left").exists(),
                   "reconnect", exiting=1)
        if procs[1].returncode != 0:
            raise RuntimeError("Unterbrochener Gast hat einen Laufzeitfehler.")
        launch(1, True)
        wait_marker("measurement")
        measurement_start = time.monotonic()
        print(f"Vier verbundene Player. Messung läuft {seconds} Sekunden.", flush=True)
        results = [run_dir / f"result-{i}.txt" for i in range(4)]
        wait_until(lambda: all(f.exists() for f in results), "result hashes")
        hashes = [f.read_text(encoding="utf-8-sig").splitlines()[0] for f in results]
        if full_world:
            for result in results:
                if "cells=400x48x200" not in result.read_text(encoding="utf-8-sig").splitlines():
                    raise AssertionError("Falsche Größe des Wachsbetts.")
        if len(set(hashes)) != 1 or link.dropped == 0:
            raise AssertionError("Spielstände divergieren oder Leitungsstörung fehlt.")
        if not memory or any(value <= 0 for sample in memory for value in sample[1:]):
            raise AssertionError("Windows-Prozessspeicher konnte nicht gemessen werden.")
        (run_dir / "exit").touch()
        if any(proc.wait(timeout=20) for proc in procs.values()):
            raise RuntimeError("Player-Endstatus fehlerhaft.")
        for log in run_dir.glob("player-*.log"):
            if "Exception:" in log.read_text(encoding="utf-8-sig", errors="replace"):
                raise AssertionError(f"Unity-Ausnahme in {log}")
        record = dict(duration_s=seconds, seed=20261129, udp_rtt_added_ms=150, loss_probability=.02,
                      cells=[400,48,200] if full_world else [48,16,32],
                      udp_datagrams=link.count, udp_drops=link.dropped, udp_payload_bytes=link.wire_bytes,
                      players=4, state_sha256=hashes[0], player=str(player.resolve()),
                      max_sampled_working_set_bytes=[max(s[i] for s in memory) for i in range(1,5)],
                      pressure_heat_pads=bool(heat_pad_profile),
                      renderer_mode="Vier gerenderte 1080p-Player" if heat_pad_profile else "Batch-Player")
        if heat_pad_profile:
            proofs=[dict(line.split("=",1) for line in f.read_text(encoding="utf-8-sig").splitlines()[1:]) for f in results]
            record["confirmed_heating_actions_per_player"]=[int(v) for v in proofs[0]["accepted_heat_per_member"].split(",")]
            record["confirmed_cuts_per_pad"]=[int(v) for v in proofs[0]["accepted_cuts_per_pad"].split(",")]
            record["active_wax_p95_ms"]=[float(p["active_wax_p95_ms"]) for p in proofs]
            record["graphics"]=[{k:p[k] for k in ("graphics_device","graphics_api","resolution","quality")} for p in proofs]
            if any(g["resolution"]!="1920x1080" or g["graphics_api"]=="Null" for g in record["graphics"]):
                raise ValueError("Vollständig gerenderte 1080p-Player für Aufbauprüfung erforderlich.")
            if any(len(v)!=4 or min(v)<seconds//3 for v in (record["confirmed_heating_actions_per_player"],record["confirmed_cuts_per_pad"])):
                raise ValueError("Vier aktive Heizquellen oder Pads fehlen.")
            for role in range(4):
                report=max(run_dir.glob(f"frames-{role}-*.csv"),key=lambda p:p.stat().st_size)
                with report.open(encoding="utf-8-sig",newline="") as src:
                    frames=list(csv.DictReader(src,delimiter=";"))
                if not frames or not all(sum(float(row[key]) for row in frames)>0 for key in
                    ("main_thread_cpu_ms_per_frame","timed_main_frames","timed_gpu_frames","mesh_queue_peak","collider_queue_peak")):
                    raise ValueError(f"CPU-, GPU- oder Wachs-Messreihe fehlt für Rolle {role}.")
        (run_dir / "result.json").write_text(json.dumps(record, indent=2), encoding="utf-8")
        summarize(run_dir)
        print("PASS: 4 Windows-Player, Spätbeitritt, Snapshot-Reparatur,"
              " Wiederbeitritt, Transaktionswiederholung und Ressourcenbilanz.")
    finally:
        metrics.close()
        for proc in all_procs:
            if proc.poll() is None:
                proc.terminate()
                proc.wait(timeout=10)
        link.close()
        profiles.cleanup()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", nargs="?", type=Path)
    parser.add_argument("--seconds", type=int, default=30)
    parser.add_argument("--check-link", action="store_true")
    parser.add_argument("--summarize",type=Path,help="Sekundenwerte eines fertigen Laufes auswerten.")
    parser.add_argument("--full-world", action="store_true", help="M4: 100 × 50 × 12 m und Spätbeitritt nach 500 Revisionen.")
    parser.add_argument("--heat-pad-profile", type=Path, help="Vier Heizquellen und vier erworbene Padplätze auf der Vollwelt messen.")
    parser.add_argument("--stage",type=int,choices=(2,3,4,5,6),help="Berichtsstufe externer Playerkopien.")
    args = parser.parse_args()
    if args.check_link:
        check_link()
    elif args.summarize:
        summarize(args.summarize)
    elif args.player:
        run(args.player, args.seconds, args.full_world,args.heat_pad_profile,args.stage)
    else:
        parser.error("Pfad zur WaxMaxing.exe oder --check-link fehlt.")
