"""Build and check the SPT 5.0 parts and package them with the plugin for SPT 3.8.3-4.1.5 in one release ZIP.

That plugin is the published 2.1.1 release, byte for byte. Its files do not get in the way of the 5.0 parts: BepInEx 5
and 6 skip each other's plugins, and the server mod does nothing on SPT 4.1.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import subprocess
import zipfile

from package_release_versions import resolve_dotnet

ROOT = Path(__file__).resolve().parents[1]
MOD_VERSION = "3.0.0"
# Registered on the Forge, which compares it with the server mod and the client plugin without regard to case.
MOD_GUID = "com.golani.koreanpatchfix"
SPT_VERSION = "5.0.0"
LOADER_NAME = "GoLani.KoreanLocalization.Server.dll"
DLL_NAME = "GoLani.KoreanLocalization.Server50.dll"
PLUGIN_NAME = "GoLani.KoreanModFix50.dll"
LOADER_PROJECT = ROOT / "src/ServerLocaleLoader"
PROJECT = ROOT / "src/ServerLocaleMod50"
PLUGIN_PROJECT = ROOT / "src/ClientModFixPlugin50"
CONTRACT = ROOT / "tests/ServerLocale50Contract"
MOD_FOLDER = PurePosixPath("SPT_Runtime/user/mods/SPT-Korean")
# The server searches only the top of the mod folder for assemblies.
SPT50_FOLDER = MOD_FOLDER / "spt5"
PLUGIN_FOLDER = PurePosixPath("BepInEx/plugins/SPT-Korean")
OLDER_PLUGIN = PurePosixPath("BepInEx/plugins/GoLani.KoreanModFix.dll")
OLDER_RELEASE = "v.2.1.1"
OLDER_ARCHIVE = "SPT-KR-2.1.1.zip"
OLDER_SHA256 = "0d3316cfbb276f04207dd31dc7c30d15f8e67af7b20e8faa2748a17a882dc596"
SOURCES = ("global", "quests", "dialogue", "shop", "menu")
BILINGUAL_SOURCES = ("global",)
ARCHIVE_NAME = f"SPT-KR-{MOD_VERSION}.zip"
ZIP_TIME = (1980, 1, 1, 0, 0, 0)


def read_json(path: Path) -> dict[str, str]:
    with path.open(encoding="utf-8") as file:
        return json.load(file)


def check_translations(translation_root: Path) -> dict[str, bytes]:
    """Return both editions after comparing them with the pinned English inputs."""
    output = translation_root / f"output/spt-{SPT_VERSION}"
    inputs = translation_root / f"input/spt-{SPT_VERSION}"
    english = {name: read_json(inputs / f"{name}.en.json") for name in SOURCES if name != "shop"}
    payloads: dict[str, bytes] = {}
    for name in SOURCES:
        path = output / f"{name}.kr.json"
        texts = read_json(path)
        # Shop strings live in the shop database and in the global locale under the same keys.
        source = english["global"] if name == "shop" else english[name]
        if name == "shop":
            unknown = [key for key in texts if key not in source]
            if not texts or unknown:
                raise SystemExit(f"{name}: keys are not in the English source: {unknown[:5]}")
        elif list(texts) != list(source):
            raise SystemExit(f"{name}: keys or key order differ from the English source")
        blank = [key for key, value in texts.items() if source[key].strip() and not value.strip()]
        if blank:
            raise SystemExit(f"{name}: {len(blank)} translations are blank: {blank[:5]}")
        payloads[f"locale/{name}.kr.json"] = path.read_bytes()
        if name in BILINGUAL_SOURCES:
            payloads[f"locale/{name}.kr-en.json"] = check_bilingual(output / f"{name}.kr-en.json", texts)
    if {path.name for path in output.glob("*.kr-en.json")} != {f"{name}.kr-en.json" for name in BILINGUAL_SOURCES}:
        raise SystemExit("Bilingual outputs differ from the sources this package expects")
    return payloads


def check_bilingual(path: Path, korean: dict[str, str]) -> bytes:
    """The bilingual edition must keep every Korean text and only add English around it.

    The package leaves out the texts that are the same in both editions; the server mod takes them from the
    Korean edition.
    """
    texts = read_json(path)
    if list(texts) != list(korean):
        raise SystemExit(f"{path.name}: keys or key order differ from the Korean edition")
    lost = [key for key, value in korean.items() if value.strip() not in texts[key]]
    if lost:
        raise SystemExit(f"{path.name}: Korean text is missing from {len(lost)} entries: {lost[:5]}")
    changed = {key: value for key, value in texts.items() if value != korean[key]}
    if not changed:
        raise SystemExit(f"{path.name}: no English was added")
    return (json.dumps(changed, ensure_ascii=False, indent=2) + "\n").encode("utf-8")


def read_older_release(archive: Path) -> dict[str, bytes]:
    """Return the files for SPT 3.8.3-4.1.5 exactly as they were published."""
    if not archive.is_file():
        raise SystemExit(
            f"{archive} is missing. Download it once:\n"
            f"gh release download {OLDER_RELEASE} -p {OLDER_ARCHIVE} -D {archive.parent}"
        )
    if hashlib.sha256(archive.read_bytes()).hexdigest() != OLDER_SHA256:
        raise SystemExit(f"{archive} is not the published {OLDER_ARCHIVE}")
    with zipfile.ZipFile(archive) as package:
        return {name: package.read(name) for name in package.namelist()}


def write_archive(archive: Path, payloads: dict[str, bytes]) -> None:
    """Write a deterministic archive: sorted names, fixed time, fixed permissions."""
    archive.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as package:
        for name in sorted(payloads):
            entry = zipfile.ZipInfo(name, ZIP_TIME)
            entry.compress_type = zipfile.ZIP_DEFLATED
            entry.external_attr = 0o644 << 16
            entry.create_system = 3
            package.writestr(entry, payloads[name])


def verify_archive(archive: Path, payloads: dict[str, bytes]) -> None:
    with zipfile.ZipFile(archive) as package:
        names = package.namelist()
        if names != sorted(payloads):
            raise SystemExit(f"Unexpected archive contents: {names}")
        for name in names:
            path = PurePosixPath(name)
            inside = path == OLDER_PLUGIN or path.is_relative_to(MOD_FOLDER) or path.is_relative_to(PLUGIN_FOLDER)
            if not inside or ".." in path.parts or "\\" in name:
                raise SystemExit(f"Unsafe archive path: {name}")
            if package.read(name) != payloads[name]:
                raise SystemExit(f"Archive content differs: {name}")


def check_version_consistency() -> None:
    for project in (
        LOADER_PROJECT / "ServerLocaleLoader.csproj",
        PROJECT / "ServerLocaleMod50.csproj",
        PLUGIN_PROJECT / "GoLani.KoreanModFix50.csproj",
    ):
        if f"<Version>{MOD_VERSION}</Version>" not in project.read_text(encoding="utf-8"):
            raise SystemExit(f"{project.name}: version differs from the package version")
    metadata = (LOADER_PROJECT / "ModMetadata.cs").read_text(encoding="utf-8")
    if not re.search(rf'Version \{{ get; init; \}} = new\("{re.escape(MOD_VERSION)}"\)', metadata):
        raise SystemExit("Mod metadata version differs from the package version")
    if f'Version = "{MOD_VERSION}";' not in (PLUGIN_PROJECT / "Plugin.cs").read_text(encoding="utf-8"):
        raise SystemExit("Plugin version differs from the package version")


def check_guid_consistency() -> None:
    for path, pattern in (
        (LOADER_PROJECT / "ModMetadata.cs", r'ModGuid \{ get; init; \} = "([^"]+)"'),
        (PLUGIN_PROJECT / "Plugin.cs", r'const string Id = "([^"]+)"'),
    ):
        found = re.findall(pattern, path.read_text(encoding="utf-8"))
        if [guid.lower() for guid in found] != [MOD_GUID]:
            raise SystemExit(f"{path.name}: GUID {found} differs from the one registered on the Forge ({MOD_GUID})")


def run(dotnet: str, *arguments: str) -> str:
    environment = {**os.environ, "DOTNET_NOLOGO": "1", "DOTNET_CLI_TELEMETRY_OPTOUT": "1"}
    result = subprocess.run(
        [dotnet, *arguments], cwd=ROOT, env=environment, text=True, encoding="utf-8", capture_output=True
    )
    print(result.stdout, end="")
    if result.returncode:
        print(result.stderr, end="")
        raise SystemExit(result.returncode)
    return result.stdout


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dotnet", help=".NET 10 SDK executable; the default is artifacts/dotnet10, then the PATH")
    parser.add_argument("--translation-root", type=Path, default=ROOT.parent / "spt-korean-translate")
    parser.add_argument(
        "--game-root", type=Path, default=Path("D:/SPT"),
        help="SPT 5.0 game folder that was started once with BepInEx; the plugin is built against its assemblies",
    )
    parser.add_argument(
        "--older-release", type=Path, default=ROOT / "artifacts/older" / OLDER_ARCHIVE,
        help=f"the published {OLDER_ARCHIVE}, which holds the plugin for SPT 3.8.3-4.1.5",
    )
    parser.add_argument("--out-dir", type=Path, default=ROOT / f"artifacts/release-{MOD_VERSION}")
    args = parser.parse_args()
    dotnet = resolve_dotnet(args.dotnet, ROOT)

    check_version_consistency()
    check_guid_consistency()
    if not (args.game_root / "BepInEx/interop/Assembly-CSharp.dll").is_file():
        raise SystemExit(f"{args.game_root}: BepInEx/interop is missing; start the game once or set --game-root.")
    payloads = read_older_release(args.older_release)
    payloads |= {str(SPT50_FOLDER / name): data for name, data in check_translations(args.translation_root).items()}

    if "SPT50 LOCALE CONTRACT PASS" not in run(dotnet, "run", "--project", str(CONTRACT), "-c", "Release"):
        raise SystemExit("Contract success marker was not returned; no package created.")
    run(dotnet, "build", str(PROJECT), "-c", "Release", "-v", "minimal")
    run(
        dotnet, "build", str(PLUGIN_PROJECT), "-c", "Release", "-v", "minimal",
        f"-p:SptRoot={args.game_root.resolve()}",
    )

    binaries = ROOT / "artifacts/bin"
    payloads[str(MOD_FOLDER / LOADER_NAME)] = (binaries / "ServerLocaleLoader/Release" / LOADER_NAME).read_bytes()
    payloads[str(SPT50_FOLDER / DLL_NAME)] = (binaries / "ServerLocaleMod50/Release" / DLL_NAME).read_bytes()
    payloads[str(PLUGIN_FOLDER / PLUGIN_NAME)] = (
        binaries / "ClientModFixPlugin50/Release" / PLUGIN_NAME
    ).read_bytes()
    payloads[str(MOD_FOLDER / "LICENSE-mod.txt")] = (ROOT / "LICENSE.md").read_bytes()
    payloads[str(MOD_FOLDER / "LICENSE-translations.txt")] = (args.translation_root / "LICENSE").read_bytes()

    archive = args.out_dir / ARCHIVE_NAME
    write_archive(archive, payloads)
    verify_archive(archive, payloads)

    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    (args.out_dir / "SHA256SUMS.txt").write_text(f"{digest}  {ARCHIVE_NAME}\n", encoding="utf-8")
    report = {
        "modVersion": MOD_VERSION,
        "sptVersion": SPT_VERSION,
        "olderRelease": {"archive": OLDER_ARCHIVE, "sha256": OLDER_SHA256},
        "archive": ARCHIVE_NAME,
        "sha256": digest,
        "translationCounts": {
            name: len(json.loads(payloads[str(SPT50_FOLDER / f"locale/{name}.kr.json")])) for name in SOURCES
        },
        "files": {name: hashlib.sha256(value).hexdigest() for name, value in sorted(payloads.items())},
    }
    (args.out_dir / "verification.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(f"{archive}\nSHA-256 {digest}")


if __name__ == "__main__":
    main()
