"""Build, check and package the SPT 5.0 Korean server mod."""
from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import subprocess
import zipfile

ROOT = Path(__file__).resolve().parents[1]
MOD_VERSION = "2.3.0"
SPT_VERSION = "5.0.0"
DLL_NAME = "GoLani.KoreanLocalization.Server50.dll"
PROJECT = ROOT / "src/ServerLocaleMod50"
CONTRACT = ROOT / "tests/ServerLocale50Contract"
MOD_FOLDER = PurePosixPath("SPT_Runtime/user/mods/SPT-Korean")
SOURCES = ("global", "quests", "dialogue", "shop", "menu")
BILINGUAL_SOURCES = ("global", "quests")
ARCHIVE_NAME = f"SPT-KR-{MOD_VERSION}-SPT5.0.zip"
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
    """The bilingual edition must keep every Korean text and only add English around it."""
    texts = read_json(path)
    if list(texts) != list(korean):
        raise SystemExit(f"{path.name}: keys or key order differ from the Korean edition")
    lost = [key for key, value in korean.items() if value.strip() not in texts[key]]
    if lost:
        raise SystemExit(f"{path.name}: Korean text is missing from {len(lost)} entries: {lost[:5]}")
    if texts == korean:
        raise SystemExit(f"{path.name}: no English was added")
    return path.read_bytes()


def write_archive(archive: Path, payloads: dict[str, bytes]) -> None:
    """Write a deterministic archive: sorted names, fixed time, fixed permissions."""
    archive.parent.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(archive, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as package:
        for name in sorted(payloads):
            entry = zipfile.ZipInfo(str(MOD_FOLDER / name), ZIP_TIME)
            entry.compress_type = zipfile.ZIP_DEFLATED
            entry.external_attr = 0o644 << 16
            entry.create_system = 3
            package.writestr(entry, payloads[name])


def verify_archive(archive: Path, payloads: dict[str, bytes]) -> None:
    with zipfile.ZipFile(archive) as package:
        names = package.namelist()
        expected = sorted(str(MOD_FOLDER / name) for name in payloads)
        if names != expected:
            raise SystemExit(f"Unexpected archive contents: {names}")
        for name in names:
            path = PurePosixPath(name)
            if path.is_absolute() or ".." in path.parts or "\\" in name:
                raise SystemExit(f"Unsafe archive path: {name}")
            if package.read(name) != payloads[str(path.relative_to(MOD_FOLDER))]:
                raise SystemExit(f"Archive content differs: {name}")


def check_version_consistency() -> None:
    project = (PROJECT / "ServerLocaleMod50.csproj").read_text(encoding="utf-8")
    metadata = (PROJECT / "KoreanLocalizationMod.cs").read_text(encoding="utf-8")
    if f"<Version>{MOD_VERSION}</Version>" not in project:
        raise SystemExit("Project version differs from the package version")
    if not re.search(rf'Version \{{ get; init; \}} = new\("{re.escape(MOD_VERSION)}"\)', metadata):
        raise SystemExit("Mod metadata version differs from the package version")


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
    parser.add_argument("--dotnet", default=shutil.which("dotnet") or "dotnet", help=".NET 10 SDK executable")
    parser.add_argument("--translation-root", type=Path, default=ROOT.parent / "spt-korean-translate")
    parser.add_argument("--out-dir", type=Path, default=ROOT / f"artifacts/release-{MOD_VERSION}-spt5")
    args = parser.parse_args()

    check_version_consistency()
    payloads = check_translations(args.translation_root)

    if "SPT50 LOCALE CONTRACT PASS" not in run(args.dotnet, "run", "--project", str(CONTRACT), "-c", "Release"):
        raise SystemExit("Contract success marker was not returned; no package created.")
    run(args.dotnet, "build", str(PROJECT), "-c", "Release", "-v", "minimal")

    payloads[DLL_NAME] = (ROOT / "artifacts/bin/ServerLocaleMod50/Release" / DLL_NAME).read_bytes()
    payloads["config.json"] = (PROJECT / "config.json").read_bytes()
    payloads["LICENSE-mod.txt"] = (ROOT / "LICENSE.md").read_bytes()
    payloads["LICENSE-translations.txt"] = (args.translation_root / "LICENSE").read_bytes()

    archive = args.out_dir / ARCHIVE_NAME
    write_archive(archive, payloads)
    verify_archive(archive, payloads)

    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    (args.out_dir / "SHA256SUMS.txt").write_text(f"{digest}  {ARCHIVE_NAME}\n", encoding="utf-8")
    report = {
        "modVersion": MOD_VERSION,
        "sptVersion": SPT_VERSION,
        "archive": ARCHIVE_NAME,
        "sha256": digest,
        "translationCounts": {
            name: len(json.loads(payloads[f"locale/{name}.kr.json"])) for name in SOURCES
        },
        "files": {name: hashlib.sha256(value).hexdigest() for name, value in sorted(payloads.items())},
    }
    (args.out_dir / "verification.json").write_text(
        json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8"
    )
    print(f"{archive}\nSHA-256 {digest}")


if __name__ == "__main__":
    main()
