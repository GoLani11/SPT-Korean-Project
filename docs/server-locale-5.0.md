# SPT 5.0 localization

This is the Korean localization for the official SPT 5.0.0 release (EFT 1.3.5.1.48982, server commit
`6f2bddd035449453e587eee8ab6ac26eded39c92`). It has two parts in one ZIP and is separate from the 2.1.1
client plugin, which covers 3.8.3–4.1.5 only:

- `src/ServerLocaleMod50` supplies every text.
- `src/ClientModFixPlugin50` adjusts Korean fonts and text boxes in the game.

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

The game's language setting offers both editions, as in 4.x, and each player can switch at any time:

| Language | Locale | Texts |
| --- | --- | --- |
| `한국어 (Korean)` | `kr` | the Korean files |
| `한국어 (한영 병기)` | `kr-en` | Korean with English item and quest names, objectives and exits |

`kr-en` is not an official language, so the mod builds it from the finished Korean tables after every other
mod has loaded (`int.MaxValue - 1`). A text gets its English only while it still equals our Korean. A text
that another mod changed or added is copied as it is. If the bilingual files are missing or broken, the mod
logs an error and offers only `한국어 (Korean)`.

Select another language in the game before removing the mod while `한국어 (한영 병기)` is active. Without the
mod the server has no menu texts for `kr-en`.

## Behavior

- Patches Korean at `OnLoadOrder.PostLoad + 1` and changes server memory only. `SPT_Data` files stay untouched,
  so removing the mod folder restores the official Korean.
- All Korean payloads are read before anything is patched. If one is missing or empty, the mod logs the
  error, leaves the official Korean in place and lets the server start.
- Quest, dialogue and shop texts are written only to blocks that already own the key. Quests and
  dialogues added by other mods keep their own text.
- The global locale uses a lazy-load transformer. Mods that register theirs later still win.
- The game must be set to one of the two Korean languages. English and other languages are not modified.
- The mod GUID stays `com.golani.korean` and the supported range is `~5.0.0`.

Unlike 4.x, the Korean edition has no English quest names or item-name headers; those appear only in the
bilingual edition.

## Client plugin

`BepInEx/plugins/SPT-Korean/GoLani.KoreanModFix50.dll` needs the BepInEx 6 IL2CPP loader that SPT 5.0 ships.
Each fix is enabled separately, and `BepInEx/LogOutput.log` lists the result. Texts work without the plugin.

| Fix | Language | Effect |
| --- | --- | --- |
| `KoreanBoldFontFix` | both | Bold Korean gets its own typeface, so all syllables of a text have the same weight. Assigns the Korean font to `kr-en`. |
| `PrestigeRewardTitleFix` | both | Shows the type and name on prestige reward cards, which the game hides because Korean is taller than the box. |
| `BilingualItemNameFix` | `kr-en` | Fits two-line item names into the flea market offers and item list and the handbook list, and joins them into one line in the inspect, repair and insurance window titles. |

## Build and package

Requires the .NET 10 SDK, Python and the sibling `spt-korean-translate` checkout with
`output/spt-5.0.0` and `input/spt-5.0.0`. The server mod uses the public `SPTushonka.*` 5.0.0 NuGet
packages. The client plugin needs an SPT 5.0 game folder that was started once, because BepInEx creates the
reference assemblies in `BepInEx/interop` on the first start.

```text
python tools/package_server_mod50.py --game-root D:/SPT
```

The command checks payload keys, key order and blanks against the pinned English inputs, requires the
bilingual files to keep every Korean text, runs `tests/ServerLocale50Contract`, builds both parts and writes a
deterministic `artifacts/release-2.4.0-spt5/SPT-KR-2.4.0-SPT5.0.zip` with `SHA256SUMS.txt` and
`verification.json`. The archive contains only `SPT_Runtime/user/mods/SPT-Korean` and
`BepInEx/plugins/SPT-Korean`.

## Server verification

```text
python tools/verify_server_mod50.py --server-root <isolated server copy> --server SPT.Server.exe
```

The tool refuses a server that already has mods or profiles. It installs the server part of the ZIP and the
test-only `tests/ServerLocale50Probe` mod and starts the server. For both languages it compares every packaged
text with the values the server holds after loading, checks that a text added by another mod is present, and
compares the answers to the game's language, global locale and menu requests. Both mod folders are removed
afterwards. Change the port in the copy's `SPT_Data/configs/http.json` if another server is running.

The server's global locale is case-insensitive. Two pairs of source keys differ only by case
(`BossBoar`, `bossScourgeEventLab`), so 34,852 payload keys become 34,850 entries.

Verified on 2026-12-24 with the official Windows x64 server of SPT 5.0.0: all 51,919 values matched in both
languages. The prestige cards and bold text were confirmed in the game with the Korean edition. The bilingual
edition has not been checked on rendered game screens yet.
