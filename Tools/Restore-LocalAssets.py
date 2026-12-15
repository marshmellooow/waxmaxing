"""Install the selected Unity assets from the developer's own licensed downloads."""
import argparse
import hashlib
import os
from pathlib import Path
import sys
import tarfile

PROJECT = Path(__file__).resolve().parents[1]
PACKAGES = {
    "Low-poly Industrial Pack": "bd6f2da84ba98159a7097c3a678ec8c8c664a8723b70948a2eaade917ee6013b",
    "Star Sparrow Modular Spaceship": "387134e019e847d9d3229eca431e5d8cef9b064ac57df93948c04afc23b2af5a",
}

# Asset GUIDs are stable inside these two package versions. Never use a path
# supplied by an archive as an output path.
FILES = dict(line.split(" ", 1) for line in """
e79f0179f33baf841b228409a6c70b53 Art/Donthrukat/Lowpolyindustrialpack.fbx
24a25ef35f0bd684091bec49a16bb472 Art/Donthrukat/Lowpolyindustrialpackmat_URP.mat
b81ec9a662508fe4db9ef704e1c34431 Art/Donthrukat/Lowpolyindustrialpacktexture.png
e6410bc16bfc7294299a005ada80d987 Resources/Industrial/barrel_yellow.prefab
9a5a8f7908215734d9f1f4c734e550cc Resources/Industrial/bigcrate_green.prefab
373314cad9baf2044a19e8a2d5ca67f1 Resources/Industrial/coil_dark.prefab
45ab27bf114419740975f76d17473063 Resources/Industrial/conveyorbelt_desk.prefab
968b7c44096c25244883e9b2b8d091a4 Resources/Industrial/cylindertank_orange.prefab
909ea0fb68c07ce42b39e976a61692b2 Resources/Industrial/electrolocker.prefab
c70267caa268fca44beb61a984d689f4 Resources/Industrial/locker1.prefab
ba2b5e0c3a018f04187b7c11ae5e3679 Resources/Industrial/pallet.prefab
87a9523b578e2484297381bd68f6054c Resources/Industrial/shelf2.prefab
bd317f681af05f844a78426f9b6fe561 Resources/Industrial/smallcrate_yellow.prefab
b96f6027ebfcb4e4487f233745a61760 Resources/Finale/StarSparrow26.prefab
0a2587353c58fbd40bcf4a87e8169849 ThirdParty/StarSparrow/Materials/StarSparrow_White.mat
c50598859cb210047a75c1ab419fd582 ThirdParty/StarSparrow/Meshes/StarSparrow26.fbx
372fb2f31201a1446a3056609569de7d ThirdParty/StarSparrow/Shaders/EbalStudios_ColorizeSparrow.shadergraph
f76b0f14e5d957243b6a04fc94cff428 ThirdParty/StarSparrow/Textures/StarSparrow_Masks_BC.png
50494a5b2acb42840bf266dee887028c ThirdParty/StarSparrow/Textures/StarSparrow_Masks_E.png
715be51eb21e33245bd4e16a01cae05d ThirdParty/StarSparrow/Textures/StarSparrow_Masks_LogosCockpit.png
7f3d505b674e90745814a32a06fb797b ThirdParty/StarSparrow/Textures/StarSparrow_Masks_Wearout.png
e7128189f1c122644bcb832b07dbb58e ThirdParty/StarSparrow/Textures/StarSparrow_MetallicSmoothness.png
c3269f7bf26348f49ac936a2733e5b0d ThirdParty/StarSparrow/Textures/StarSparrow_Normal.png
0b699cb7d72a4e04590a00eba144232c ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_ChannelMixerMult.shadersubgraph
a644c43b284e2a041a4b6b5f863ed6ad ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_ChannelOver3Color.shadersubgraph
4a98512b4eae337488a66d54d2c46757 ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_Metallic.shadersubgraph
2ef8657d283375743aa21d85dcb56711 ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_Smoothness.shadersubgraph
9c572ccddb0864449968df14190f5297 ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_TriColorAdd.shadersubgraph
05a9c85da8e9fbe4c93e27f628f8a84a ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_TriColorAddMultSplit.shadersubgraph
90c504fb50dbca84198d06d169746290 ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_Wearout.shadersubgraph
bdf9b1da84cc1d249be9d8b74fa1e34e ThirdParty/StarSparrow/Shaders/SubGraphs/EbalStudios_WearoutColor.shadersubgraph
""".strip().splitlines())


def package_path(cache, name, digest):
    candidates = sorted(cache.rglob(name + ".unitypackage"))
    for path in candidates:
        if hashlib.sha256(path.read_bytes()).hexdigest() == digest:
            return path
    detail = "andere Version" if candidates else "fehlt"
    raise ValueError(f"{name} {detail}. Siehe Dokumentation/Projektstart.md. Erwartete SHA-256 {digest}")


def adapt(path, data):
    if path.startswith("Resources/Industrial/"):
        # Use the URP material supplied with the pack.
        return data.replace(b"3d7104705f2bdbd4886462b64a9ada18", b"24a25ef35f0bd684091bec49a16bb472")
    if path.endswith("/StarSparrow_White.mat"):
        # Apply the same material upgrade as Unity 6000.3.29f1.
        return (data.replace(b"  disabledShaderPasses: []\n", b"  disabledShaderPasses:\n  - MOTIONVECTORS\n")
                    .replace(b"  m_BuildTextureStacks: []\n", b"  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n")
                    .replace(b"  version: 5\n", b"  version: 10\n"))
    return data


def prepare(cache):
    contents = {}
    for name, digest in PACKAGES.items():
        archive = package_path(cache, name, digest)
        with tarfile.open(archive, mode="r:gz") as package:
            for entry in package:
                if not entry.isfile() or "/" not in entry.name:
                    continue
                guid, kind = entry.name.split("/")[-2:]
                if guid not in FILES or kind not in ("asset", "asset.meta"):
                    continue
                path = FILES[guid]
                data = package.extractfile(entry).read()
                if kind == "asset":
                    data = adapt(path, data)
                else:
                    path += ".meta"
                if path in contents:
                    raise ValueError(f"Doppeltes Ziel {path}")
                contents[path] = data
    if len(contents) != 2 * len(FILES):
        raise ValueError("Auswahl unvollständig. Bitte beide Originalpakete prüfen.")
    return contents


def install(contents, root, check):
    target = root.resolve() / "Assets" / "WaxMaxing"
    missing = {}
    for name, data in contents.items():
        path = target / name
        if target not in path.resolve().parents:
            raise ValueError(f"Ziel außerhalb des Projekts für {name}")
        if path.exists():
            if path.read_bytes() != data:
                raise ValueError(f"{name} wurde lokal geändert. Datei sichern und Abweichung prüfen.")
        else:
            missing[path] = data
    if check and missing:
        raise ValueError(f"Es fehlen {len(missing)} Dateien. Import ohne --check ausführen.")
    for path, data in missing.items():
        path.parent.mkdir(parents=True, exist_ok=True)
        with path.open("xb") as stream:
            stream.write(data)
    print(f"{len(FILES)} Assets samt Metadaten geprüft. {len(missing)} Dateien ergänzt.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    default = Path(os.environ["APPDATA"]) / "Unity/Asset Store-5.x" if "APPDATA" in os.environ else None
    parser.add_argument("--cache", type=Path, default=default, required=default is None,
                        help="Ordner mit den zwei Originalpaketen, auch in Unterordnern")
    parser.add_argument("--project", type=Path, default=PROJECT, help="Unity-Projektordner")
    parser.add_argument("--check", action="store_true", help="Nur vergleichen")
    args = parser.parse_args()
    try:
        install(prepare(args.cache), args.project, args.check)
    except (OSError, ValueError, tarfile.TarError) as error:
        sys.exit(str(error))


if __name__ == "__main__":
    main()
