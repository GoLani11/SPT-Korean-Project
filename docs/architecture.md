# Architecture

## Current release: 3.0.1

`SPT-KR-3.0.1.zip` is one archive for SPT 3.8.3 to 5.0.0. It joins two parts that do not share code. Each part is inactive on the versions of the other one:

| Part | SPT | Why it is inactive elsewhere |
| --- | --- | --- |
| Client plugin 2.1.1, `BepInEx/plugins/GoLani.KoreanModFix.dll` with its locales | 3.8.3–4.1.5 | Built for BepInEx 5. The BepInEx 6 loader of 5.0 skips it. |
| Client plugin, `BepInEx/plugins/SPT-Korean/GoLani.KoreanModFix50.dll` | 5.0 | Built for BepInEx 6. BepInEx 5 skips it. |
| Server mod, `SPT_Runtime/user/mods/SPT-Korean` | 5.0 | 3.x and 4.0 use other mod folders. 4.1 reads this one: the loader assembly does nothing there. |

The first part is taken byte for byte from the published 2.1.1 ZIP, because rebuilding it needs the older game clients. See decision 0010.

## SPT 5.0

The IL2CPP client cannot load the net48 plugin, and quest, dialogue and shop texts are no longer part of the global locale, so a server mod supplies the texts. `src/ServerLocaleLoader` is the assembly the server finds. It is built against SPT 4.1.0, so that 4.1 and 5.0 can both load it, and on 5.0 it loads `src/ServerLocaleMod50` from the subfolder `spt5`. The IL2CPP plugin `src/ClientModFixPlugin50` adjusts fonts and text boxes. See [the 5.0 localization](server-locale-5.0.md).

## SPT 3.8.3–4.1.5: client plugin 2.1.1

`src/ClientLocalePrototype` is the production build of this plugin; its directory name is retained from development. It links the existing UI fixes in `src/ClientModFixPlugin` and adds client locale loading. It emits the net48 `GoLani.KoreanModFix.dll` with the existing plugin GUID and release version 2.1.1.

It was published as `SPT-KR-2.1.1.zip` with a manifest and English/Korean/bilingual payloads under `BepInEx/plugins`. It needs no server mod.

### Locale flow

The sibling `spt-korean-translate` generated outputs are the translation source. Nine explicit profiles select six payload sets; all supported 4.1 profiles share the verified 4.1.3 source, packaged under `locales/4.1.5`. Exact profiles take precedence. Unlisted stable 4.1.2+ patches below 4.2.0 can reuse the 4.1.5 profile only when the EFT build, installed English key/value set, payload integrity and native hooks match.

The client verifies numeric PE version fields, manifest hashes and locale key order before enabling localization. Native hooks register `kr-en`, reuse the Korean backend/menu locale, overlay the selected payload and apply Korean font fallback. Native language switching and settings persistence remain in use. Backend dictionaries are not mutated. The installed Korean database (with English fallback) identifies unchanged entries for translation; changed/new server entries are preserved. Raw fragments are retained per manager and mirrored before translation so partial updates and bilingual switches keep mod overrides. The server database and HTTP endpoints are not modified.

See [runtime details](client-locale-prototype.md) for the five hooks and validation boundaries. Text already rendered into literal server/mod messages may remain untranslated.

## Release flow

`tools/package_release.py` checks the translations, builds the 5.0 parts, adds the files of the published 2.1.1 ZIP after comparing its SHA-256, and writes the deterministic archive with `SHA256SUMS.txt` and `verification.json` to `artifacts/release-3.0.1`. `tools/verify_server_mod50.py` then installs the archive into real servers of SPT 5.0 and 4.1.

`tools/package_client_release.py` rebuilds the 2.1.1 plugin when it has to change. It builds the client and contracts, verifies Windows .NET Framework plus available Unity Mono runtimes, stages both language modes, creates a deterministic archive, validates exact paths and hashes, and reruns the locale contract on extracted ZIP contents. It also writes release notes, upload instructions, SHA-256 and `verification.json` to `artifacts/release-2.1.1`.

The server locale/status projects and `tools/package_release_versions.py` remain historical implementations. They are not dependencies or contents of the current release ZIP. Publication is a separate step that the author approves.
