"""Install the packaged mod into an isolated SPT 5.0 server and compare every served Korean text."""
from __future__ import annotations

import argparse
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import subprocess
import time
import zipfile

from package_server_mod50 import (
    ARCHIVE_NAME, BILINGUAL_SOURCES, MOD_FOLDER, MOD_VERSION, ROOT, SOURCES, run
)

PROBE = ROOT / "tests/ServerLocale50Probe"
PROBE_DLL = "ServerLocale50Probe.dll"
LANGUAGE_NAMES = {False: "한국어 (Korean)", True: "한국어 (한영 병기)"}


def compare(
    report: dict, expected: dict[str, dict[str, str]], bilingual: bool = False
) -> dict[str, dict[str, int]]:
    """Every packaged text must be served exactly; other server keys are allowed.

    The server keeps the global locale case-insensitively, so source keys that differ only by case
    share one entry and any of their packaged values is correct.
    """
    result = {}
    for name, texts in expected.items():
        served = report[name]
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
    if report["languages"].get("kr") != LANGUAGE_NAMES[bilingual]:
        raise SystemExit(f"Language name is {report['languages'].get('kr')!r}")
    if any(report["english"].get(key) == value for key, value in expected["menu"].items()):
        raise SystemExit("English locale was modified")
    return result


def edition(source: str, bilingual: bool) -> str:
    return "kr-en" if bilingual and source in BILINGUAL_SOURCES else "kr"


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--server-root", type=Path, required=True, help="isolated copy containing SPT_Data")
    parser.add_argument("--server", required=True, help="server executable or DLL name inside --server-root")
    parser.add_argument("--dotnet", default=shutil.which("dotnet") or "dotnet", help=".NET 10 SDK executable")
    parser.add_argument("--package", type=Path, default=ROOT / f"artifacts/release-{MOD_VERSION}-spt5/{ARCHIVE_NAME}")
    parser.add_argument("--bilingual", action="store_true", help="check the Korean-English edition")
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
                target = installed / PurePosixPath(name).relative_to(MOD_FOLDER)
                target.parent.mkdir(parents=True, exist_ok=True)
                target.write_bytes(package.read(name))
        if args.bilingual:
            (installed / "config.json").write_text('{"bilingual": true}', encoding="utf-8")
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
        expected = {
            name: json.loads(
                (installed / f"locale/{name}.{edition(name, args.bilingual)}.json").read_text(encoding="utf-8")
            )
            for name in SOURCES
        }
        result = compare(report, expected, args.bilingual)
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
