# Contracts

## Stable Identities

The BepInEx identity remains `com.GoLani.koreanpatchfix` in both client plugins, named `Korean Patch Fix` and `Korean Patch Fix for SPT 5.0`. The plugin for 3.8.3–4.1.5 has version `2.1.1`, the one for 5.0 the version of the release. The server mod uses the same GUID in lower case, `com.golani.koreanpatchfix`. It is the one registered on the Forge, which keeps a release hidden unless the server mod and the client plugin both declare it, regardless of case. The server mods up to 2.0.1 had the GUID `com.golani.korean`, so the server no longer reports a copy of them as a duplicate; the installation guide asks users to remove it.

## Package Names

```text
SPT-KR-3.0.1.zip
```

`tools/package_release.py` produces it. It holds the 23 files of the published `SPT-KR-2.1.1.zip` unchanged (SHA-256 `0d3316cfbb276f04207dd31dc7c30d15f8e67af7b20e8faa2748a17a882dc596`) and eleven files for SPT 5.0.

### Files for SPT 3.8.3–4.1.5

`tools/package_client_release.py` produced the plugin-only 2.1.1 archive for all nine profiles in `tools/client-locale-prototype.json`. Six translation datasets are included; all supported SPT 4.1 profiles share the identical data in `locales/4.1.5`. The build-only `translationSources` mapping packages the unchanged 4.1.3 source dataset under the 4.1.5 folder name. The manifest records the packaged translation version, EFT version, installed English path and payload hashes for each profile.

For each dataset, the archive copies the translation repository's `input/en.json`, `kr.generated.json` and `kr-en.generated.json` to `locales/<translationVersion>/en.json`, `kr.json` and `kr-en.json`. The `KR` source still preserves reference-formatted quest titles, objectives, exceptional quest headers, item-description English headers, and verified raid-exfil names. Locale values and key order must match the selected translation sources exactly.

The public locale IDs are `kr` for the existing Korean display and `kr-en` for full Korean-English display. The native language list displays `kr` as `한국어 (Korean)` and places `kr-en`, displayed as `한국어 (한영 병기)`, immediately after it. The game owns selection persistence and reload behavior.

### Files for SPT 5.0

There are eleven: the loader DLL and two licenses in `SPT_Runtime/user/mods/SPT-Korean`, the 5.0 DLL and six locale payloads in its subfolder `spt5`, and the plugin DLL in `BepInEx/plugins/SPT-Korean`. No other DLL may lie at the top of the mod folder: SPT 4.1 loads every assembly it finds there and reports a critical error for one built for 5.0. The loader references `SPTarkov.Server.Core` 4.1.0 and accepts SPT `>=4.1.0 <5.1.0`.

A normal start on 5.0 shows exactly one line of this mod on the server console; missing or broken files add errors or warnings. On 4.1 the mod shows nothing and changes nothing.

`global.kr-en.json` contains only the texts that differ from `global.kr.json`. The server offers `kr` and `kr-en` as separate languages. As in 4.x, `kr` keeps English in quest names and objectives, item-description headers and raid exits. See [the 5.0 localization](server-locale-5.0.md).

## Archive Layouts

```text
BepInEx/plugins/
├─ GoLani.KoreanModFix.dll
└─ SPT-Korean/
   ├─ GoLani.KoreanModFix50.dll
   ├─ manifest.json
   ├─ locales/<translationVersion>/
   │  ├─ en.json
   │  ├─ kr.json
   │  └─ kr-en.json
   ├─ LICENSE-mod.txt
   ├─ LICENSE-client.txt
   └─ LICENSE-translations.txt
SPT_Runtime/user/mods/SPT-Korean/
├─ GoLani.KoreanLocalization.Server.dll
├─ spt5/
│  ├─ GoLani.KoreanLocalization.Server50.dll
│  └─ locale/{global.kr,global.kr-en,quests.kr,dialogue.kr,shop.kr,menu.kr}.json
├─ LICENSE-mod.txt
└─ LICENSE-translations.txt
```

The archive contains exactly 34 files. Installation instructions are provided in the release description; no README is bundled. It includes no installer, game executable or personal configuration.

Archive entries must be relative and be the older plugin or lie in one of the two `SPT-Korean` folders. Every entry must match its verified source. The locale manifest records the hash and version of the 2.1.1 client DLL.

`tools/package_release_versions.py` retains the historical server-based, version-specific packaging implementation; it is not a release entry point.
