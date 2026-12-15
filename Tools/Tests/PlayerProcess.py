"""Run a Unity check on Windows with or without a presentable swap chain."""
import os
import subprocess

def start_player(args,offscreen=False):
    args = [*args, "-waxSilent"]
    if not offscreen:
        return subprocess.Popen(args)
    if os.name!="nt":
        raise RuntimeError("Die verdeckte Grafikprüfung benötigt den Windows-Player.")
    info=subprocess.STARTUPINFO()
    info.dwFlags|=subprocess.STARTF_USESHOWWINDOW
    info.wShowWindow=subprocess.SW_HIDE
    return subprocess.Popen([*args,"-waxOffscreen"],startupinfo=info,creationflags=subprocess.CREATE_NO_WINDOW)
