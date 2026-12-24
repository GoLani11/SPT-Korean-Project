# SPT 5.0 server locale mod

`src/ServerLocaleMod50` is the Korean localization for the official SPT 5.0.0 release
(EFT 1.3.5.1.48982, server commit `6f2bddd035449453e587eee8ab6ac26eded39c92`). It is separate from the
2.1.1 client plugin, which covers 3.8.3–4.1.5 only.

## Why a server mod

SPT 5.0 runs an IL2CPP client, so the net48 plugin and its native hooks cannot load. The same release
also moved most story text out of the global locale. The server owns every source below and sends the
patched values to the client, so one server mod covers all of them without client hooks.

| Payload | Server table | Keys |
| --- | --- | ---: |
| `global.kr.json` | `LocaleTable.Global["kr"]` | 34,852 |
| `quests.kr.json` | `TemplateTable.Quests[*].Localization["kr"]` | 10,086 |
| `dialogue.kr.json` | `TemplateTable.Dialogue.Elements[*].LocalizationDictionary["kr"]` | 4,895 |
| `shop.kr.json` | `ShopTable.Content.Locale["kr"]` | 2,062 |
| `menu.kr.json` | `LocaleTable.Menu["kr"]["menu"]` | 24 |

`global.kr-en.json` and `quests.kr-en.json` hold the Korean–English edition. The other three sources have
no bilingual text and are shared by both editions.

## Editions

`config.json` in the mod folder selects the edition when the server starts:

```json
{ "bilingual": false }
```

`true` serves the bilingual files under the same `kr` locale and shows the language as
`한국어 (한영 병기)`. The 4.x release registered a second `kr-en` language instead, but that relied on the
client plugin to supply Korean fonts for the new language. Reusing `kr` keeps the font the game already
assigns to Korean. The choice therefore applies to the whole server. A missing file means Korean only; a
broken file logs a warning and also uses Korean only. Installing an update resets the file.

## Behavior

- Runs at `OnLoadOrder.PostLoad + 1` and changes server memory only. `SPT_Data` files stay untouched,
  so removing the mod folder restores the official Korean.
- All payloads of the selected edition are read before anything is patched. If one is missing or empty, the mod logs the
  error, leaves the official Korean in place and lets the server start.
- Quest, dialogue and shop texts are written only to blocks that already own the key. Quests and
  dialogues added by other mods keep their own text.
- The global locale uses a lazy-load transformer. Mods that register theirs later still win.
- The game must be set to `한국어 (Korean)`. English and other languages are not modified.
- The mod GUID stays `com.golani.korean` and the supported range is `~5.0.0`.

Not included in 5.0 yet: the client UI adjustments from `ClientModFixPlugin`. Unlike 4.x, the Korean
edition has no English quest names or item-name headers; those appear only in the bilingual edition.

## Build and package

Requires the .NET 10 SDK, Python and the sibling `spt-korean-translate` checkout with
`output/spt-5.0.0` and `input/spt-5.0.0`. SPT references come from the public `SPTushonka.*` 5.0.0
NuGet packages; no game installation is needed.

```text
python tools/package_server_mod50.py
```

The command checks payload keys, key order and blanks against the pinned English inputs, requires the
bilingual files to keep every Korean text, runs `tests/ServerLocale50Contract`, builds the mod and writes a deterministic
`artifacts/release-2.3.0-spt5/SPT-KR-2.3.0-SPT5.0.zip` with `SHA256SUMS.txt` and `verification.json`.
The archive contains only `SPT_Runtime/user/mods/SPT-Korean`.

## Server verification

```text
python tools/verify_server_mod50.py --server-root <isolated server copy> --server SPT.Server.exe
python tools/verify_server_mod50.py --server-root <isolated server copy> --server SPT.Server.exe --bilingual
```

The tool refuses a server that already has mods or profiles. It installs the ZIP and the test-only
`tests/ServerLocale50Probe` mod, starts the server, and compares every packaged text with the values the
server holds after loading. Both mod folders are removed afterwards.

The server's global locale is case-insensitive. Two pairs of source keys differ only by case
(`BossBoar`, `bossScourgeEventLab`), so 34,852 payload keys become 34,850 entries.

Verified on 2026-12-24 with the server built from the 5.0.0 tag for linux-arm64 and `SPT_Data` from the
official archive: all 51,919 values matched in both editions. The prebuilt x64 server and rendered game screens
were not tested; check fonts, line wrapping and text overflow in the game before publishing.
