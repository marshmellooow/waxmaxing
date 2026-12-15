"""Measure the Windows game at 1080p, one quality tier and one process at a time."""
import argparse
import csv
import json
import math
from pathlib import Path
import re
import subprocess
import tempfile
import time
import uuid

from NetPlayers import windows_working_set
from PlayerProcess import start_player


def percentile(values, p):
    ordered = sorted(values)
    return ordered[math.ceil(len(ordered)*p)-1]


def summarize(folder, quality, gpu, seconds, peak_bytes):
    meta = json.loads((folder/"device.json").read_text(encoding="utf-8-sig"))
    with (folder/"frames.csv").open(encoding="utf-8-sig", newline="") as source:
        frames = [{key: float(value) for key, value in row.items()} for row in csv.DictReader(source)]
    if not frames or not all(math.isfinite(v) and v >= 0 for f in frames for v in f.values()):
        raise ValueError("Ungültige Frametime-Messwerte.")
    if "camera_frames" in meta and abs(meta["camera_frames"]-len(frames))>1:
        raise ValueError(f"Unerwartete Zahl der Kamerabilder {meta['camera_frames']} für {len(frames)} Frames")
    if meta.get("queue_limit") and (meta["gpu_submitted"]!=meta["gpu_completed"] or meta["gpu_completed"]<len(frames)):
        raise ValueError("Nicht alle gezeichneten Bilder wurden von der Grafikkarte bestätigt.")
    if meta["quality"] != quality or meta["batch_mode"] or (meta["width"],meta["height"]) != (1920,1080):
        raise ValueError("Auflösung, Qualitätsstufe oder Render-Modus weicht ab.")
    log = (folder/"player.log").read_text(encoding="utf-8-sig",errors="replace")
    renderer = re.search(r"^\s*Renderer:\s*(.+)$", log, re.MULTILINE)
    if not renderer or gpu.lower() not in renderer[1].lower() or gpu.lower() not in meta["gpu"].lower():
        raise ValueError(f"GPU nicht bestätigt: {meta['gpu']} / {renderer[1] if renderer else 'kein Logeintrag'}")
    if meta["api"] != "Direct3D11" or meta["stage"]<4 or meta["width_m"]!=100 or meta["length_m"]!=(60 if meta["stage"]>=6 else 50):
        raise ValueError("Unpassender Renderpfad, Meilenstein oder Wachsbett.")
    if meta["cuts"]<seconds or meta["deposits"]<1 or not meta["drained"] or peak_bytes<=0:
        raise ValueError("Schnittfolge, Abgabe, geleerte Warteschlange oder Arbeitsspeicher fehlt.")
    times = [r["frame_ms"] for r in frames]
    span = frames[-1]["elapsed_s"]-frames[0]["elapsed_s"]
    if not (seconds-.5 <= span <= seconds+1.5) or min(times)<=0:
        raise ValueError("Messdauer oder Zeitstempel unvollständig.")
    # Unity reports unscaledDeltaTime on the next frame. An expensive final
    # draw can otherwise be invisible in both the mean and the peak.
    intervals=[(b["elapsed_s"]-a["elapsed_s"])*1000 for a,b in zip(frames,frames[1:])]
    if not intervals or min(intervals)<=0:
        raise ValueError("Zeitstempel der Spielkamera nicht aufsteigend.")
    def series(key):
        return [r[key] for r in frames]
    main = [x for x in series("main_ms") if x>0]
    if len(main)<len(frames)*.90:
        raise ValueError("Zu wenige gültige Hauptthread-Messwerte.")
    wax = [r["density_ms"]+r["mesh_ms"]+r["collider_ms"] for r in frames]
    active = [x for x in wax if x>0]
    if not active or any(not max(series(key)) for key in ("density_ms","mesh_ms","collider_ms")):
        raise ValueError("Zeitmessung für Dichte, Mesh oder Collider fehlt.")
    fps = len(intervals)/span
    return dict(device=meta,frames=len(times),duration_s=span,average_fps=fps,
                interval_p95_ms=percentile(intervals,.95),max_interval_ms=max(intervals),
                intervals_over_100ms=sum(v>100 for v in intervals),
                frame_p50_ms=percentile(times,.5),frame_p95_ms=percentile(times,.95),
                frame_p99_ms=percentile(times,.99),max_frame_ms=max(times),main_p95_ms=percentile(main,.95),
                gpu_p95_ms=(percentile([x for x in series("gpu_ms") if x>0],.95)
                            if max(series("gpu_ms"))>0 else None),
                wax_active_frames=len(active),wax_active_p95_ms=percentile(active,.95),wax_max_ms=max(active),
                density_max_ms=max(series("density_ms")),mesh_max_ms=max(series("mesh_ms")),
                collider_max_ms=max(series("collider_ms")),mesh_queue_max=max(series("mesh_pending")),
                collider_queue_max=max(series("collider_pending")),peak_sampled_working_set_bytes=peak_bytes,
                meets_mean_60fps=fps>=60,meets_2ms_for_95pct_active_wax_frames=percentile(active,.95)<=2)


def run(player,seconds,adapter,gpu,stage=None,offscreen=False,high=False,limit=None,only=None):
    player=player.resolve(strict=True)
    if not 30<=seconds<=1800:
        raise ValueError("--seconds muss zwischen 30 und 1800 liegen.")
    if limit is not None and not 30<=limit<=144:
        raise ValueError("--limit muss zwischen 30 und 144 liegen.")
    folder_stage=player.parent.parent.name
    stage=stage or (int(folder_stage[1:]) if re.fullmatch("M[4-6]",folder_stage) else None)
    if stage is None:
        raise ValueError("Bei externen Playerkopien den Meilenstein mit --stage angeben.")
    root=Path(__file__).resolve().parents[2]/"Reports"/"Logs"/(f"M{stage}-Grafik-"+uuid.uuid4().hex[:12])
    root.mkdir(parents=True)
    summary=[]
    tiers=("Niedrig","Mittel","Hoch")
    if only is not None and only not in tiers:
        raise ValueError("Unbekannte Grafikstufe.")
    for tier,quality in enumerate(tiers):
        if (only and quality!=only) or (not only and tier==2 and not high):
            continue
        folder=root/quality
        folder.mkdir()
        with tempfile.TemporaryDirectory(prefix="WaxMaxing-Benchmark-") as test_profile:
            args=[str(player),"-force-d3d11","-force-device-index",str(adapter),"-screen-fullscreen","0",
                  "-popupwindow","-screen-width","1920","-screen-height","1080","-waxBenchmark",str(folder),
                  "-waxBenchProfile",test_profile,"-waxBenchQuality",str(tier),"-waxBenchSeconds",str(seconds),
                  "-logFile",str(folder/"player.log")]
            if limit is not None:
                args+=["-waxBenchRate",str(limit)]
            print(f"{quality} · {folder}",flush=True)
            process=start_player(args,offscreen)
            peak=0
            start=time.monotonic()
            try:
                with (folder/"process.csv").open("w",encoding="utf-8",buffering=1) as samples:
                    samples.write("elapsed_s,working_set_bytes\n")
                    while process.poll() is None:
                        elapsed=time.monotonic()-start
                        if elapsed>seconds+150:
                            raise TimeoutError("Player-Benchmark ohne Abschluss.")
                        try:
                            ws=windows_working_set(process.pid)
                        except OSError:
                            if process.poll() is None:
                                raise
                            break
                        peak=max(peak,ws)
                        samples.write(f"{elapsed:.3f},{ws}\n")
                        try:
                            process.wait(timeout=1)
                        except subprocess.TimeoutExpired:
                            pass
            finally:
                if process.poll() is None:
                    process.terminate()
                    process.wait(timeout=10)
            if process.returncode:
                raise RuntimeError(f"Player Exit {process.returncode}. Protokoll unter {folder/'player.log'}")
        result=summarize(folder,quality,gpu,seconds,peak)
        if limit is not None and result["device"]["target_fps"]!=limit:
            raise ValueError("Bildratenlimit im Player nicht aktiv.")
        if result["device"]["stage"]!=stage:
            raise ValueError("Angegebener Meilenstein weicht vom gebauten Player ab.")
        summary.append(result)
    (root/"result.json").write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding="utf-8")
    for result in summary:
        print(f"{result['device']['quality']}: {result['average_fps']:.1f} FPS, "
              f"P95 Frame {result['frame_p95_ms']:.2f} ms, P95 aktive Wachsarbeit {result['wax_active_p95_ms']:.2f} ms")
    print(root/"result.json")


if __name__=="__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("player",type=Path)
    parser.add_argument("--seconds",type=int,default=60)
    parser.add_argument("--adapter",type=int,default=1)
    parser.add_argument("--offscreen",action="store_true",help="Mit verdecktem Player in eine RenderTexture zeichnen.")
    selection=parser.add_mutually_exclusive_group()
    selection.add_argument("--high",action="store_true",help="Auch die hohe Qualitätsstufe messen.")
    selection.add_argument("--only",choices=("Niedrig","Mittel","Hoch"),help="Nur eine Grafikstufe testen.")
    parser.add_argument("--limit",type=int,help="Bildrate für eine Messung mit begrenzter Last in jeder Stufe.")
    parser.add_argument("--gpu",default="AMD Radeon(TM) Graphics")
    parser.add_argument("--stage",type=int,choices=(4,5,6),help="Meilenstein bei einer Playerkopie außerhalb des Buildordners.")
    args=parser.parse_args()
    run(args.player,args.seconds,args.adapter,args.gpu,args.stage,args.offscreen,args.high,args.limit,args.only)
