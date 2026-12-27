"""Install the packaged server mod into an isolated server.

On SPT 5.0 every text of both languages is compared. On SPT 4.1, which reads the same mod folder, the mod must load
without a message and change nothing.
"""
from __future__ import annotations

import argparse
from collections.abc import Iterator
from contextlib import contextmanager
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import ssl
import subprocess
import time
import urllib.error
import urllib.request
import zipfile

from package_release_versions import resolve_dotnet
from package_server_mod50 import (
    ARCHIVE_NAME, BILINGUAL_SOURCES, MOD_FOLDER, MOD_GUID, MOD_VERSION, ROOT, SOURCES, SPT50_FOLDER, run
)

PROBE = ROOT / "tests/ServerLocale50Probe"
PROBE_DLL = "ServerLocale50Probe.dll"
# The server writes the class of a message into its log, so messages of this mod can be told from others.
LOGGER_NAME = "[GoLani.KoreanLocalization."
START_MESSAGE = "고라니 SPT 한글화 프로젝트가 정상적으로 적용되었습니다. 재밌는 SPT 되세요!"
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


def install(package: Path, root: Path) -> Path:
    """Copy the server part of the release into an isolated server that has no mods and profiles."""
    mods = root / "user/mods"
    if (mods.exists() and any(mods.iterdir())) or any((root / "user/profiles").glob("*.json")):
        raise SystemExit("Use an isolated server copy: user/mods and user/profiles must be empty.")
    shutil.rmtree(root / "user/logs", ignore_errors=True)
    installed = mods / MOD_FOLDER.name
    with zipfile.ZipFile(package) as archive:
        for name in archive.namelist():
            if PurePosixPath(name).is_relative_to(MOD_FOLDER):
                target = installed / PurePosixPath(name).relative_to(MOD_FOLDER)
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(archive.read(name))
    return installed


@contextmanager
def running_server(root: Path, server: str, dotnet: str) -> Iterator[subprocess.Popen]:
    command = [str(root / server)]
    if server.endswith(".dll"):
        command.insert(0, dotnet)
    # The Windows server needs its own console and exits when its output is redirected.
    options = (
        {"creationflags": subprocess.CREATE_NEW_CONSOLE} if os.name == "nt"
        else {"stdout": subprocess.DEVNULL, "stderr": subprocess.STDOUT}
    )
    process = subprocess.Popen(command, cwd=root, **options)
    try:
        yield process
    finally:
        if process.poll() is None:
            process.terminate()
            try:
                process.wait(20)
            except subprocess.TimeoutExpired:
                process.kill()


def server_address(root: Path) -> str:
    http = json.loads((root / "SPT_Data/configs/http.json").read_text(encoding="utf-8"))
    return f"{http['ip']}:{http['port']}"


def read_log(root: Path) -> list[str]:
    """Return the log of the last start. The server writes there what it shows on its console."""
    files = sorted((root / "user/logs/spt").glob("*.log"))
    return [line for file in files for line in file.read_text(encoding="utf-8", errors="replace").splitlines()]


def own_messages(lines: list[str]) -> list[str]:
    return [line.split("] ", 1)[-1] for line in lines if LOGGER_NAME in line]


def verify_spt50(root: Path, server: str, dotnet: str, package: Path, timeout: int) -> dict:
    run(dotnet, "build", str(PROBE), "-c", "Release", "-v", "minimal")
    installed = install(package, root)
    probe = installed.parent / "ServerLocale50Probe"
    try:
        probe.mkdir(parents=True)
        shutil.copy2(ROOT / "artifacts/bin/ServerLocale50Probe/Release" / PROBE_DLL, probe)
        with running_server(root, server, dotnet) as process:
            deadline = time.monotonic() + timeout
            while not (probe / "report.json").exists():
                if process.poll() is not None:
                    raise SystemExit(f"Server exited early ({process.returncode}); see {root / 'user/logs'}")
                if time.monotonic() > deadline:
                    raise SystemExit(f"Server did not finish loading; see {root / 'user/logs'}")
                time.sleep(1)
            report = json.loads((probe / "report.json").read_text(encoding="utf-8"))
            locale = installed / SPT50_FOLDER.relative_to(MOD_FOLDER) / "locale"
            expected = with_later_changes(packaged_texts(locale))
            result = check_report(report, expected)
            check_responses(server_address(root), expected, deadline)
        messages = own_messages(read_log(root))
        if messages != [START_MESSAGE]:
            raise SystemExit(f"A normal start must show one line of this mod: {messages}")
        return result
    finally:
        shutil.rmtree(installed, ignore_errors=True)
        shutil.rmtree(probe, ignore_errors=True)


def verify_spt41(root: Path, server: str, dotnet: str, package: Path, timeout: int) -> dict:
    """On SPT 4.1 the client plugin supplies the texts. The server must load the mod without a word and change nothing."""
    installed = install(package, root)
    try:
        with running_server(root, server, dotnet) as process:
            languages = fetch(server_address(root), "/client/languages", time.monotonic() + timeout)
            if process.poll() is not None:
                raise SystemExit(f"Server exited early ({process.returncode}); see {root / 'user/logs'}")
        lines = read_log(root)
        loaded = [line for line in lines if f"GUID: {MOD_GUID} " in line and MOD_VERSION in line]
        problems = [line for line in lines if re.match(r"\[[^]]*\]\[(Warning|Error|Critical)\]", line)]
        if len(loaded) != 1 or problems or own_messages(lines):
            raise SystemExit(f"Loaded: {loaded}\nProblems: {problems}\nMessages: {own_messages(lines)}")
        if "kr-en" in languages:
            raise SystemExit("The server mod changed the languages of SPT 4.1")
        return {"loaded": loaded[0], "languages": len(languages)}
    finally:
        shutil.rmtree(installed, ignore_errors=True)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--server-root", type=Path, required=True, help="isolated copy containing SPT_Data")
    parser.add_argument("--server", required=True, help="server executable or DLL name inside --server-root")
    parser.add_argument("--spt", choices=("5.0", "4.1"), default="5.0", help="version of the server")
    parser.add_argument("--dotnet", help=".NET 10 SDK executable; the default is artifacts/dotnet10, then the PATH")
    parser.add_argument("--package", type=Path, default=ROOT / f"artifacts/release-{MOD_VERSION}/{ARCHIVE_NAME}")
    parser.add_argument("--timeout", type=int, default=240)
    args = parser.parse_args()

    verify = verify_spt50 if args.spt == "5.0" else verify_spt41
    dotnet = resolve_dotnet(args.dotnet, ROOT)
    result = verify(args.server_root.resolve(), args.server, dotnet, args.package, args.timeout)
    print(json.dumps(result, ensure_ascii=False, indent=2))
    print(f"SPT {args.spt} SERVER VERIFICATION PASS")


if __name__ == "__main__":
    main()
