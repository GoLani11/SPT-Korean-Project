# Contracts

## Stable Identities

The BepInEx identity remains `com.GoLani.koreanpatchfix` / `Korean Patch Fix`, with package version `2.1.1`. The historical server mod GUID is `com.golani.korean`; no server module is included in the unified release.

## Package Names

```text
SPT-KR-2.1.1.zip
```

`tools/package_release.py` produces one plugin-only archive for all nine profiles in `tools/client-locale-prototype.json`. Six translation datasets are included; all supported SPT 4.1 profiles share the identical data in `locales/4.1.5`. The build-only `translationSources` mapping packages the unchanged 4.1.3 source dataset under the 4.1.5 folder name. The manifest records the packaged translation version, EFT version, installed English path and payload hashes for each profile.

For each dataset, the archive copies the translation repository's `input/en.json`, `kr.generated.json` and `kr-en.generated.json` to `locales/<translationVersion>/en.json`, `kr.json` and `kr-en.json`. The `KR` source still preserves reference-formatted quest titles, objectives, exceptional quest headers, item-description English headers, and verified raid-exfil names. Locale values and key order must match the selected translation sources exactly.

The public locale IDs are `kr` for the existing Korean display and `kr-en` for full Korean-English display. The native language list displays `kr` as `한국어 (Korean)` and places `kr-en`, displayed as `한국어 (한영 병기)`, immediately after it. The game owns selection persistence and reload behavior.

The SPT 5.0 package is independent: `SPT-KR-2.4.6-SPT5.0.zip`, produced by `tools/package_server_mod50.py`. It reuses the server mod GUID `com.golani.korean` and the plugin GUID `com.GoLani.koreanpatchfix`. It contains exactly ten files: the mod DLL, six locale payloads and two licenses under `SPT_Runtime/user/mods/SPT-Korean`, and the plugin DLL under `BepInEx/plugins/SPT-Korean`. `global.kr-en.json` contains only the texts that differ from `global.kr.json`. The server offers `kr` and `kr-en` as separate languages. As in 4.x, `kr` keeps English in quest names and objectives, item-description headers and raid exits. See [the 5.0 localization](server-locale-5.0.md).

## Archive Layouts

```text
BepInEx/plugins/
├─ GoLani.KoreanModFix.dll
└─ SPT-Korean/
   ├─ manifest.json
   ├─ locales/<translationVersion>/
   │  ├─ en.json
   │  ├─ kr.json
   │  └─ kr-en.json
   ├─ LICENSE-mod.txt
   ├─ LICENSE-client.txt
   └─ LICENSE-translations.txt
```

The archive contains exactly 23 files for the current profile matrix. Installation instructions are provided in the release description; no README is bundled. It includes no server locale module, server status companion, installer, game executable or personal configuration.

Archive entries must be relative, remain under `BepInEx/plugins`, and contain no `.bat`, `.cmd`, or `.exe` file. Every entry must match the verified staging manifest by SHA-256. The locale manifest also records the client DLL hash and version. The completed ZIP is extracted and its payloads are rechecked by the Windows locale contract.

`tools/package_release_versions.py` retains the historical server-based, version-specific packaging implementation; it is not the 2.1.1 release entry point.
