"""Install the packaged mod into an isolated SPT 5.0 server and compare every text of both languages."""
from __future__ import annotations

import argparse
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import ssl
import subprocess
import time
import urllib.error
import urllib.request
import zipfile

from package_server_mod50 import (
    ARCHIVE_NAME, BILINGUAL_SOURCES, MOD_FOLDER, MOD_VERSION, ROOT, SOURCES, run
)

PROBE = ROOT / "tests/ServerLocale50Probe"
PROBE_DLL = "ServerLocale50Probe.dll"
LANGUAGE_NAMES = {"kr": "한국어 (Korean)", "kr-en": "한국어 (한영 병기)"}
OTHER_MOD_KEY = "korean-probe text"
# The probe adds this to two texts of the game before most mods load. It must survive in both languages.
OTHER_MOD_CHANGES = {"global": "5447a9cd4bdc2dbd208b4567 Name", "quests": "657315ddab5a49b71f098853 name"}
OTHER_MOD_ADDITION = " (다른 모드)"
# The server replaces this text with its own, which the mod translates.
SERVER_TEXTS = dict.fromkeys(
    ("UI/MainQuests/PvEWipeRequired", "UI/mainquest/pvewiperequired"),
    "스토리 퀘스트를 이용하려면 SPT 런처에서 프로필을 초기화해야 합니다.",
)


def compare(served_texts: dict, expected: dict[str, dict[str, str]]) -> dict[str, dict[str, int]]:
    """Every packaged text must be served exactly; other server keys are allowed.

    The server keeps the global locale case-insensitively, so source keys that differ only by case
    share one entry and any of their packaged values is correct.
    """
    result = {}
    for name, texts in expected.items():
        served = served_texts[name]
        if name == "global":
            merged = {key.lower(): value for key, value in served.items()}
            accepted: dict[str, set[str]] = {}
            for key, value in texts.items():
                accepted.setdefault(key.lower(), set()).add(value)
            wrong = [key for key in texts if merged.get(key.lower()) not in accepted[key.lower()]]
        else:
            wrong = [key for key, value in texts.items() if served.get(key) != value]
        if wrong:
            raise SystemExit(f"{name}: {len(wrong)} texts are not served as packaged: {wrong[:5]}")
        result[name] = {"matched": len(texts), "served": len(served)}
    return result


def check_languages(languages: dict[str, str]) -> None:
    """The game lists the languages in this order, so the bilingual edition must follow Korean."""
    names = list(languages)
    if {name: languages.get(name) for name in LANGUAGE_NAMES} != LANGUAGE_NAMES:
        raise SystemExit(f"Language names differ: {languages}")
    if names.index("kr-en") != names.index("kr") + 1:
        raise SystemExit(f"Unexpected language order: {names}")


def check_report(report: dict, expected: dict[str, dict[str, dict[str, str]]]) -> dict:
    """Compare the database of the running server with the package."""
    check_languages(report["languages"])
    if any(report["english"].get(key) == value for key, value in expected["kr"]["menu"].items()):
        raise SystemExit("English locale was modified")
    result = {}
    for language, texts in expected.items():
        result[language] = compare(report[language], texts)
        for source in ("global", "quests"):
            if OTHER_MOD_KEY not in report[language][source]:
                raise SystemExit(f"{language} {source}: a text added by another mod is missing")
            if len(report[language][source]) != len(report["kr"][source]):
                raise SystemExit(f"{language} {source}: number of texts differs from Korean")
    return result


def fetch(address: str, path: str, deadline: float) -> dict:
    """Request a path of the game. The server signs its own certificate."""
    context = ssl.create_default_context()
    context.check_hostname = False
    context.verify_mode = ssl.CERT_NONE
    request = urllib.request.Request(f"https://{address}{path}", headers={"responsecompressed": "0"})
    while True:
        try:
            with urllib.request.urlopen(request, timeout=30, context=context) as response:
                answer = json.load(response)
            break
        except urllib.error.HTTPError:
            raise
        except OSError:
            if time.monotonic() > deadline:
                raise
            time.sleep(1)
    if answer.get("err"):
        raise SystemExit(f"{path}: {answer}")
    return answer["data"]


def check_responses(address: str, expected: dict[str, dict[str, dict[str, str]]], deadline: float) -> None:
    """Compare the language requests of the game with the package."""
    check_languages(fetch(address, "/client/languages", deadline))
    for language, texts in expected.items():
        served = {
            "global": fetch(address, f"/client/locale/{language}", deadline),
            "menu": fetch(address, f"/client/menu/locale/{language}", deadline)["menu"],
        }
        compare(served, {name: texts[name] for name in served})


def packaged_texts(locale_folder: Path) -> dict[str, dict[str, dict[str, str]]]:
    """The bilingual files contain only the texts that differ from the Korean edition."""
    def read(name: str, language: str) -> dict[str, str]:
        return json.loads((locale_folder / f"{name}.{language}.json").read_text(encoding="utf-8"))

    korean = {name: read(name, "kr") for name in SOURCES}
    return {"kr": korean, "kr-en": korean | {name: korean[name] | read(name, "kr-en") for name in BILINGUAL_SOURCES}}


def with_later_changes(packaged: dict[str, dict[str, dict[str, str]]]) -> dict[str, dict[str, dict[str, str]]]:
    """Add what the server and the probe change after the package was applied.

    The bilingual edition copies such a text from Korean, so it has no English there.
    """
    changed = {
        source: {key: packaged["kr"][source][key] + OTHER_MOD_ADDITION} for source, key in OTHER_MOD_CHANGES.items()
    }
    changed["global"] |= SERVER_TEXTS
    return {
        language: {source: texts | changed.get(source, {}) for source, texts in sources.items()}
        for language, sources in packaged.items()
    }


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--server-root", type=Path, required=True, help="isolated copy containing SPT_Data")
    parser.add_argument("--server", required=True, help="server executable or DLL name inside --server-root")
    parser.add_argument("--dotnet", default=shutil.which("dotnet") or "dotnet", help=".NET 10 SDK executable")
    parser.add_argument("--package", type=Path, default=ROOT / f"artifacts/release-{MOD_VERSION}-spt5/{ARCHIVE_NAME}")
    parser.add_argument("--timeout", type=int, default=240)
    args = parser.parse_args()

    root = args.server_root.resolve()
    mods = root / "user/mods"
    if (mods.exists() and any(mods.iterdir())) or any((root / "user/profiles").glob("*.json")):
        raise SystemExit("Use an isolated server copy: user/mods and user/profiles must be empty.")

    run(args.dotnet, "build", str(PROBE), "-c", "Release", "-v", "minimal")
    installed = mods / MOD_FOLDER.name
    probe = mods / "ServerLocale50Probe"
    log_path = ROOT / "artifacts/verify-server50.log"
    log_path.parent.mkdir(parents=True, exist_ok=True)
    process = None
    try:
        with zipfile.ZipFile(args.package) as package:
            for name in package.namelist():
                if not PurePosixPath(name).is_relative_to(MOD_FOLDER):
                    continue
                target = installed / PurePosixPath(name).relative_to(MOD_FOLDER)
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(package.read(name))
        probe.mkdir(parents=True)
        shutil.copy2(ROOT / "artifacts/bin/ServerLocale50Probe/Release" / PROBE_DLL, probe)

        command = [str(root / args.server)]
        if args.server.endswith(".dll"):
            command.insert(0, args.dotnet)
        with log_path.open("w", encoding="utf-8") as log:
            # The Windows server needs its own console and exits when its output is redirected.
            options = (
                {"creationflags": subprocess.CREATE_NEW_CONSOLE} if os.name == "nt"
                else {"stdout": log, "stderr": subprocess.STDOUT}
            )
            process = subprocess.Popen(command, cwd=root, **options)
            deadline = time.monotonic() + args.timeout
            while not (probe / "report.json").exists():
                if process.poll() is not None:
                    raise SystemExit(f"Server exited early ({process.returncode}); see {log_path}")
                if time.monotonic() > deadline:
                    raise SystemExit(f"Server did not finish loading; see {log_path}")
                time.sleep(1)
        report = json.loads((probe / "report.json").read_text(encoding="utf-8"))
        expected = with_later_changes(packaged_texts(installed / "locale"))
        result = check_report(report, expected)
        http = json.loads((root / "SPT_Data/configs/http.json").read_text(encoding="utf-8"))
        check_responses(f"{http['ip']}:{http['port']}", expected, deadline)
    finally:
        if process is not None and process.poll() is None:
            process.terminate()
            try:
                process.wait(20)
            except subprocess.TimeoutExpired:
                process.kill()
        shutil.rmtree(installed, ignore_errors=True)
        shutil.rmtree(probe, ignore_errors=True)

    print(json.dumps(result, ensure_ascii=False, indent=2))
    print("SPT50 SERVER VERIFICATION PASS")


if __name__ == "__main__":
    main()
