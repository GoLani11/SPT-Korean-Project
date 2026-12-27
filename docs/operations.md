# Operations

## Building the release

The release needs the .NET 10 SDK, Python, the sibling `spt-korean-translate` checkout, an SPT 5.0 game folder that was started once, and the published 2.1.1 ZIP in `artifacts/older`:

```powershell
gh release download v.2.1.1 -p SPT-KR-2.1.1.zip -D artifacts\older
python .\tools\package_release.py --game-root D:\SPT
```

`make-release-packages.bat` runs the second command. The SDK in `artifacts/dotnet10` is used first if there is one. The result is `artifacts/release-3.0.1`.

Then install the ZIP into isolated copies of real servers. Both copies must have no mods and no profiles, and each needs its own port in `SPT_Data/configs/http.json`:

```powershell
python .\tools\verify_server_mod50.py --server-root <5.0 copy> --server SPT.Server.exe
python .\tools\verify_server_mod50.py --spt 4.1 --server-root <4.1 copy> --server SPT.Server.exe
```

The first command compares all texts and checks that the console shows one line of this mod. The second one checks that a 4.1 server loads the mod without a warning or error and keeps its languages.

## Rebuilding the plugin for SPT 3.8.3–4.1.5

This is only needed when that plugin changes. Use .NET 10 SDK, Python, Windows .NET Framework 4.8 (directly or through WSL interop), the sibling `spt-korean-translate` generated outputs, and SPT 3.8.3 client references. Complete local game installations supply optional additional Unity Mono runtime coverage.

```powershell
python .\tools\package_client_release.py --spt-383-root D:\SPT_3.8.3 --spt-415-root D:\SPT
```

Use `--dotnet`, `--translation-root` and `--installations-root` to override local paths. WSL paths use `/mnt/d/...`.

The command rebuilds the common plugin and contracts, verifies real payloads and native-flow fixtures on Windows and discovered Unity Mono runtimes, creates one ZIP under `artifacts/release-2.1.1`, validates safe paths and hashes, extracts it and reruns the Windows locale contract. It writes `verification.json`, `SHA256SUMS.txt`, release notes and upload instructions. Afterwards change the pinned ZIP in `tools/package_server_mod50.py`.

For the full historical solution, pass the client reference root explicitly:

```text
dotnet build SPT-Korean-Project.sln -c Release -p:ClientReferenceSptRoot=<local SPT 3.8.3 path>
python -m unittest discover -s tests -p "test_*.py"
```

## Runtime and handoff verification

Follow the [installation guide](releases/3.0.1-install.md), including removing previous Korean server modules and duplicate DLLs. Use the normal launcher. Verify adjacent language choices, immediate switching, persisted selection and the adjusted UI. On 3.8.3–4.1.5 check the game BepInEx log for version 2.1.1 and locale initialization; individual UI fixes report enabled/unavailable/failed separately. Features absent on older games may be unavailable normally.

Metadata inspection and managed runtime fixtures do not render fonts or game screens. Record missing installations and visual coverage limits explicitly. Current coverage is listed in [status](tracking/status.md). A simulated future patch is not an actual future-client test.

Before handoff, confirm the ZIP checksum, exact contents, version metadata and source commit. The GitHub release gets the ZIP and the text of `docs/releases/<version>-release-notes.md`. It is published only after the author has approved it. Generated `artifacts`, `bin`, `obj` and release files must not be committed.

## BetterKeys compatibility verification

The optional `--betterkeys-locale <snapshot.json>` argument runs the real SPT 3.9.8 server output through the same Harmony native-flow tests on Windows and every available Unity Mono runtime. The JSON contains `sptVersion`, `mod`, `modVersion`, `sourceCommit`, and the raw `before`/`after` Korean locale dictionaries. The report records the changed-entry count and both cached/reloading behavior. Without this argument, no BetterKeys execution is claimed.

For the 2.1.1 verification, BetterKeys Updated 1.3.0 at commit `957a17d69cbb8754efaa0ed010cc7c447570ba37` was installed into a fresh copy of the SPT 3.9.8 server executable/database, without profiles. Its default configuration was retained. Two test-only `postDBLoad` helpers captured `DatabaseServer.getTables().locales.global.kr` before and after BetterKeys, in an explicit `order.json` order. The isolated server used localhost port 6978, reached ready state, and was stopped after capture. Windows requires a console for this server build; redirecting stdout to a pipe fails before startup.

The local capture is `D:/SPT-Korean-Compatibility-2.1.1/betterkeys-snapshot.json`; helper sources and server logs remain in that isolated test directory. Its 206 changed descriptions exercise preservation in Korean/bilingual mode, language switches, unrelated later fragments, and unchanged-text translation. No third-party code or game locale dump is included in Git or the release ZIP. This does not replace visual verification in the game.
