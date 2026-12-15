"""Run a four-person LAN shift, capture the host's camera, optionally launch the ship."""
import argparse
import json
from pathlib import Path
import shutil
import socket
import tempfile
import time
import uuid
from NetPlayers import windows_working_set
from PlayerProcess import start_player


def run(player, finale_profile, work_seconds=0, offscreen=False):
    player=player.resolve(strict=True)
    if work_seconds and (not finale_profile or not 30<=work_seconds<=3600):
        raise ValueError("Die gerenderte Schicht braucht ein Kampagnenprofil und 30–3600 Sekunden.")
    if finale_profile:
        finale_profile=finale_profile.resolve(strict=True)
        if not (finale_profile/"Werkstatt.wax").is_file():
            raise ValueError("Geprüfter Hostspielstand Werkstatt.wax fehlt.")
    reports=Path(__file__).resolve().parents[2]/"Reports"/"Logs"/("Crew-LAN-"+uuid.uuid4().hex[:12])
    reports.mkdir(parents=True)
    with socket.socket(socket.AF_INET,socket.SOCK_DGRAM) as reserve:
        reserve.bind(("127.0.0.1",0))
        port=reserve.getsockname()[1]
    print(reports,flush=True)
    processes=[]
    with tempfile.TemporaryDirectory(prefix="WaxMaxing-Crew-") as temporary:
        profiles=Path(temporary)
        if finale_profile:
            shutil.copytree(finale_profile,profiles/"0",ignore=shutil.ignore_patterns("*.session","*.log"))
        def launch(role):
            log=reports/f"player-{role}.log"
            args=[str(player),"-screen-fullscreen","0","-screen-width","1280","-screen-height","720",
                  "-waxCrewCheck",str(reports),"-waxCrewRole",str(role),"-waxCrewPort",str(port),
                  "-waxCrewProfile",str(profiles/str(role)),"-logFile",str(log)]
            if work_seconds:
                args[args.index("-screen-width")+1]="1920"
                args[args.index("-screen-height")+1]="1080"
                args.extend(["-popupwindow","-force-d3d11","-force-d3d11-bitblt-model","-waxCrewWork",str(work_seconds)])
            elif role:
                args.extend(["-batchmode","-nographics"])
            if finale_profile:
                args.append("-waxCrewFinale")
            processes.append(start_player(args,offscreen))
        def wait_until(ready,timeout,phase,sample=None):
            end=time.monotonic()+timeout
            while not ready():
                for i,proc in enumerate(processes):
                    if proc.poll() is not None:
                        raise RuntimeError(f"Player {i} endet vor {phase} mit {proc.returncode}, siehe {reports}")
                if time.monotonic()>end:
                    raise TimeoutError(f"{phase}: {reports}")
                if sample:
                    sample()
                time.sleep(.1)
        try:
            launch(0)
            wait_until((reports/"host-ready").is_file,75,"Hoststart")
            for role in (1,2,3):
                launch(role)
            started=time.monotonic()
            next_sample=started
            peak=[0]*4
            with (reports/"speicher.csv").open("w",encoding="utf-8") as memory:
                memory.write("sekunden;host_bytes;gast1_bytes;gast2_bytes;gast3_bytes\n")
                def sample_memory():
                    nonlocal next_sample
                    now=time.monotonic()
                    if now<next_sample:
                        return
                    values=[windows_working_set(p.pid) for p in processes]
                    for i,value in enumerate(values):
                        peak[i]=max(peak[i],value)
                    memory.write(f"{now-started:.2f};"+";".join(map(str,values))+"\n")
                    memory.flush()
                    next_sample=now+1
                wait_until(lambda: all((reports/f"complete-{r}").is_file() for r in range(4)),
                           230+work_seconds,"Gruppenabschluss",sample_memory)
            (reports/"exit").touch()
            if any(proc.wait(timeout=25) for proc in processes):
                raise RuntimeError("Mindestens ein Player mit Fehler beendet.")
            for role in range(4):
                log=(reports/f"player-{role}.log").read_text(encoding="utf-8-sig",errors="replace")
                if "Exception:" in log:
                    raise ValueError(f"Laufzeitfehler in Rolle {role}.")
            image=reports/"Vier-Spieler-LAN.png"
            data=image.read_bytes()
            if data[:8]!=b"\x89PNG\r\n\x1a\n" or len(data)<5000:
                raise ValueError("Gruppenaufnahme fehlt.")
            profiles_seen=[(reports/f"complete-{r}").read_text(encoding="utf-8-sig") for r in range(4)]
            if len(set(profiles_seen))!=4:
                raise ValueError("Vier eindeutige Profile erwartet.")
            record=dict(players=4,finale=bool(finale_profile),image=image.name,offscreen=offscreen,
                        peak_working_set_bytes=peak,
                        tool_credits_milliwu=[int((reports/f"work-{r}").read_text(encoding="utf-8-sig")) for r in range(4)],
                        remote_walking_degrees=[float(v) for v in (reports/"gallery").read_text(encoding="utf-8-sig").split(",")])
            if work_seconds:
                record["rendered_shift_seconds"]=work_seconds
                record["resolution"]=[1920,1080]
                record["per_player"]=[]
                for role in range(4):
                    cuts,heat,drops,wax=(reports/f"arbeit-{role}").read_text(encoding="utf-8-sig").split(",")
                    record["per_player"].append(dict(cuts=int(cuts),heat=int(heat),deposits=int(drops),wax_p95_ms=float(wax)))
            (reports/"result.json").write_text(json.dumps(record,indent=2),encoding="utf-8")
            print(json.dumps(record),flush=True)
        finally:
            for proc in processes:
                if proc.poll() is None:
                    proc.terminate()
                    proc.wait(timeout=10)


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player",type=Path)
    parser.add_argument("--finale-profile",type=Path)
    parser.add_argument("--offscreen",action="store_true",help="Mit verdecktem Player in eine RenderTexture zeichnen.")
    parser.add_argument("--work-seconds",type=int,default=0,help="Normaler Werkstattbetrieb in vier gerenderten 1080p-Fenstern.")
    options=parser.parse_args()
    run(options.player,options.finale_profile,options.work_seconds,options.offscreen)
