"""Verify clothing, animated gaze and rejoining in a two-player local session."""
import argparse
import json
from pathlib import Path
import socket
from PlayerProcess import start_player
import tempfile
import time
import uuid


def run(player, reports_root, quarry=False, forge=False, arcade=False, gold=False):
    player = player.resolve(strict=True)
    reports = reports_root.resolve() / ("Umkleide-LAN-" + uuid.uuid4().hex[:12])
    reports.mkdir(parents=True)
    print(reports, flush=True)
    with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as reserve:
        reserve.bind(("127.0.0.1", 0))
        port = reserve.getsockname()[1]
    started = time.monotonic()
    processes = []
    with tempfile.TemporaryDirectory(prefix="WaxMaxing-Umkleide-") as temporary:
        def launch(role):
            args = [str(player), "-batchmode", "-nographics", "-waxCrewCheck", str(reports),
                    "-waxCrewRole", str(role), "-waxLookPair", "-waxCrewPort", str(port),
                    "-waxCrewProfile", str(Path(temporary) / f"Platz-{role}"),
                    "-logFile", str(reports / f"player-{role}.log")]
            if quarry:
                args.append("-waxQuarryPair")
            if forge:
                args.append("-waxForgePair")
            if arcade:
                args.append("-waxArcadePair")
            if gold:
                args.append("-waxGoldPair")
            processes.append(start_player(args,True))

        def wait_until(check, timeout):
            end = time.monotonic() + timeout
            while not check():
                for role, process in enumerate(processes):
                    if process.poll() not in (None, 0):
                        raise RuntimeError(f"Rolle {role} beendete sich mit {process.returncode}. Siehe {reports}")
                if time.monotonic() >= end or all(p.poll() is not None for p in processes):
                    raise RuntimeError(f"Prüfung ohne Abschluss. Siehe {reports}")
                time.sleep(.1)

        try:
            launch(0)
            wait_until((reports / "host-ready").is_file, 75)
            launch(1)
            wait_until(lambda: all(p.poll() is not None for p in processes), 135)
            saved = []
            for role, process in enumerate(processes):
                log = (reports / f"player-{role}.log").read_text(encoding="utf-8-sig", errors="replace")
                marker = f"WAX_LOOK_PAIR_PASS role={role} profile="
                match = next((line.partition(marker)[2] for line in log.splitlines() if marker in line), "")
                if process.returncode or not match.isdigit() or "Exception:" in log:
                    raise RuntimeError(f"Prüfung für Platz {role} fehlgeschlagen. Siehe {reports}")
                saved.append(int(match))
            if len(set(saved)) != 2:
                raise RuntimeError("Beide Sitzprofile haben dieselbe Endauswahl.")
            phases = ["guest-first", "host-first", "gaze-seen", "host-alone", "host-again", "host-updated", "guest-done"]
            checks = [(reports / phase).read_text(encoding="utf-8-sig") for phase in phases]
            revision = int((reports / "host-ready").read_text(encoding="utf-8-sig"))
            if revision < 1:
                raise ValueError("Gast ist keiner bearbeiteten Werkstatt beigetreten.")
            result = dict(players=2, headless=True, seconds=round(time.monotonic()-started, 2),
                          late_join_revision=revision, final_profile_outfits=saved, checks=checks)
            if quarry:
                result["quarry"] = (reports / "quarry-return").read_text(encoding="utf-8-sig")
                result["upgrade_id"] = int((reports / "quarry-prize").read_text(encoding="utf-8-sig"))
            if forge:
                result["blade"] = (reports / "blade-return").read_text(encoding="utf-8-sig")
            if gold:
                result["gold"] = (reports / "gold-return").read_text(encoding="utf-8-sig")
                result["dispatched_milliwu"] = int((reports / "gold-sent").read_text(encoding="utf-8-sig"))
            if arcade:
                result["arcade"] = (reports / "arcade-return").read_text(encoding="utf-8-sig")
            (reports / "result.json").write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding="utf-8")
            print(json.dumps(result, ensure_ascii=False), flush=True)
        finally:
            for process in processes:
                if process.poll() is None:
                    process.terminate()
                    process.wait(timeout=10)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player", type=Path)
    parser.add_argument("--reports", type=Path, default=Path(__file__).resolve().parents[2] / "Reports" / "Logs")
    parser.add_argument("--quarry", action="store_true", help="Auch Gelände und Schatzgewinn im Koop prüfen")
    parser.add_argument("--forge", action="store_true", help="Persönliche Gussklinge, Abbau und Crew-Abdruck im Koop prüfen")
    parser.add_argument("--arcade", action="store_true", help="Wachseinsatz, Gewinnfach und Wiederbeitritt an der Honigwalze prüfen")
    parser.add_argument("--gold",action="store_true",help="Fächerschnitt, Gruppenstempel und Talpost prüfen.")
    options = parser.parse_args()
    run(options.player, options.reports, options.quarry, options.forge, options.arcade, options.gold)
