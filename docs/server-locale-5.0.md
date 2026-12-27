# SPT 5.0 localization

This is the Korean localization for the official SPT 5.0.0 release (EFT 1.3.5.1.48982, server commit
`6f2bddd035449453e587eee8ab6ac26eded39c92`). It has two parts. The release ZIP also
contains the 2.1.1 client plugin, which covers 3.8.3–4.1.5 only:

- `src/ServerLocaleLoader` and `src/ServerLocaleMod50` form the server mod, which supplies every text.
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

`global.kr-en.json` holds the 6,226 global texts of the Korean–English edition that differ from
`global.kr.json`. The packaging tool selects them from the complete file of `spt-korean-translate`. All other texts
are the same in both editions and are shared.

## One package for every version

SPT 4.1 and 5.0 read the same folder, `SPT_Runtime/user/mods`, and load every assembly at the top of a mod folder. An
assembly built for 5.0 makes a 4.1 server report a critical error on each start. The mod is therefore split:

| File | Built against | Task |
| --- | --- | --- |
| `GoLani.KoreanLocalization.Server.dll` | SPT 4.1.0 | The mod the server knows. Holds the metadata and the three moments at which texts are changed. |
| `spt5/GoLani.KoreanLocalization.Server50.dll` | SPT 5.0.0 | Changes the texts. The first assembly loads it on 5.0; the server does not search subfolders. |

On 4.1 the first assembly does nothing, because the client plugin supplies the texts there. SPT 3.x and 4.0 use other
mod folders and never see this one. See decision 0010.

## Editions

The game's language setting offers both editions, as in 4.x, and each player can switch at any time:

| Language | Locale | Texts |
| --- | --- | --- |
| `한국어 (Korean)` | `kr` | Korean, with English in the three places below |
| `한국어 (한영 병기)` | `kr-en` | the same, with English next to item, achievement and location names and some UI names |

The editions follow the rules of the 4.x packages. The Korean edition also shows English in these places, with
exactly the same text as the bilingual edition:

| Text | Form | Entries |
| --- | --- | ---: |
| Quest names and objectives | `한국어 (English)`, `한국어` + line break + `(English)` | 3,337 |
| Item descriptions | `[English name]` line above the Korean description | 5,484 |
| Raid exits | `한국어` + line break + `(English)` | 135 |

`spt-korean-translate` applies these rules when it generates the payloads; see its `docs/release-5.0.md`.

`kr-en` is not an official language, so the mod builds it from the finished Korean tables after every other
mod has loaded (`int.MaxValue - 1`). A global text gets its English only while it still equals our Korean. A text
that another mod changed or added is copied as it is. If the bilingual file is missing or broken, the mod
logs an error and offers only `한국어 (Korean)`.

Select another language in the game before removing the mod while `한국어 (한영 병기)` is active. Without the
mod the server has no menu texts for `kr-en`.

## Behavior

- Patches Korean at `OnLoadOrder.Preload - 1`, before other mods, and changes server memory only. `SPT_Data` files
  stay untouched, so removing the mod folder restores the official Korean.
- Changes that another mod makes to a text of the game stay, as in every other language. Up to 2.4.6 this mod ran at
  `PostLoad + 1` and overwrote those of mods that load earlier.
- A normal start shows one line of this mod on the server console. Counts and the bilingual edition are not reported.
  Texts that the server data does not contain add a warning, failures an error.
- All Korean payloads are read before anything is patched. If one is missing or empty, the mod logs the
  error, leaves the official Korean in place and lets the server start.
- Quest, dialogue and shop texts are written only to blocks that already own the key. Quests and
  dialogues added by other mods keep their own text.
- The server itself replaces one text, how to reset a profile for the story tasks, with its own English in every
  language. `ServerTextMod` translates it at `PostLoad + 1`. Up to 2.4.6 the Korean text named the website of the
  official game instead of the SPT launcher.
- The global locale uses a lazy-load transformer. Transformers run in the order they were added, so this one is
  first.
- The game must be set to one of the two Korean languages. English and other languages are not modified.
- The mod GUID is `com.golani.koreanpatchfix`, the one registered on the Forge, and the supported range is
  `>=4.1.0 <5.1.0`.

## Client plugin

`BepInEx/plugins/SPT-Korean/GoLani.KoreanModFix50.dll` needs the BepInEx 6 IL2CPP loader that SPT 5.0 ships.
Each fix is enabled separately, and `BepInEx/LogOutput.log` lists the result. Texts work without the plugin.
`BepInEx/config/com.GoLani.koreanpatchfix.cfg`, written on the first start, turns single fixes off if one gets in the
way of another mod. The fixes run after the patches of other mods on the same method, so they fit the final text.

| Fix | Language | Effect |
| --- | --- | --- |
| `FontUpdateFreezeFix` | all | Shortens the freeze of about two seconds at game start and on every language change. The game logs one warning for each empty text while it fills its font; the fix leaves out warnings, but not errors, during this step and logs its duration. |
| `KoreanBoldFontFix` | both | Bold Korean gets its own typeface, so all syllables of a text have the same weight. It keeps the letter spacing of the regular font, because the game measures many buttons and tabs with a hidden bold copy of the text and cuts off what is wider. Assigns the Korean font to `kr-en`. |
| `KoreanLineHeightFix` | both | Gives a line of Korean the height of a Latin line (1.10 instead of 1.48 times the font size), in the font itself. The game drops lines that are taller than their box, so Korean was missing in boxes made for Latin text. Lines of longer texts move closer together. Other languages get the game's value back. |
| `GesturePhraseFix` | both | Shrinks voice commands that are wider than their label. |
| `PrestigeRewardTitleFix` | both | Shrinks a type or name that is too long for a prestige reward card. |
| `ItemShortNameFix` | both | Fits long short names into item tiles, quick slots and the titles of container windows. A tile name shrinks from 11 to at least 7 and may use two lines; line breaks come only between words. A quick slot has one line, so its name only shrinks. |
| `BilingualItemNameFix` | `kr-en` | Fits two-line item names into the flea market offers and item list and the handbook list, and joins them into one line in the inspect, repair and insurance window titles. |

## Build and package

Requires the .NET 10 SDK, Python and the sibling `spt-korean-translate` checkout with
`output/spt-5.0.0` and `input/spt-5.0.0`. The server mod uses the public `SPTushonka.*` 5.0.0 NuGet
packages. The client plugin needs an SPT 5.0 game folder that was started once, because BepInEx creates the
reference assemblies in `BepInEx/interop` on the first start. The published 2.1.1 ZIP must lie in `artifacts/older`.

```text
python tools/package_release.py --game-root D:/SPT
```

The command checks payload keys, key order and blanks against the pinned English inputs, requires the
bilingual file to keep every Korean text, runs `tests/ServerLocale50Contract`, builds both parts, adds the files of the
2.1.1 ZIP and writes a deterministic `artifacts/release-3.0.1/SPT-KR-3.0.1.zip` with `SHA256SUMS.txt` and
`verification.json`.

## Server verification

```text
python tools/verify_server_mod50.py --server-root <isolated server copy> --server SPT.Server.exe
```

The tool refuses a server that already has mods or profiles. It installs the server part of the ZIP and the
test-only `tests/ServerLocale50Probe` mod and starts the server. For both languages it compares every packaged
text with the values the server holds after loading, checks that texts added or changed by another mod are kept, and
compares the answers to the game's language, global locale and menu requests. The log must contain exactly one line of
this mod. Both mod folders are removed afterwards. `--spt 4.1` checks a 4.1 server instead: it must load the mod without
a warning or error and keep its languages. Change the port in the copy's `SPT_Data/configs/http.json` if another server is running.

The server's global locale is case-insensitive. Two pairs of source keys differ only by case
(`BossBoar`, `bossScourgeEventLab`), so 34,852 payload keys become 34,850 entries.

Verified on 2026-12-26 with the official Windows x64 server of SPT 5.0.0: all 51,919 values matched in both
languages. The prestige cards and bold text were confirmed in the game with the Korean edition of 2.3.0. The English
that 2.4.1 adds to the Korean edition and the bilingual edition have not been checked on rendered game screens.
The font fixes of 2.4.3 were confirmed in the game: the font update took 226 ms at start and 24 to 52 ms on a language
change, and bold Korean kept its typeface. The short names of 2.4.4 were confirmed in the game.
The voice command menu of 2.4.5 and the purchase button of 2.4.6 were confirmed in the game.
The line height of 2.4.7 was confirmed in the game. The hideout names of 2.4.8 were confirmed in the
game on 2026-12-27.

The map names, buttons, tabs and quick slots of 3.0.1 were checked in the running game on 2026-12-27, with an isolated
server and copies of the profiles. No raid was started.

Verified on 2026-12-27 with the one ZIP of 3.0.0: all 51,919 values on the server of SPT 5.0.0, and a silent start on the
official server of SPT 4.1.2. With 2.4.8 the same 4.1.2 server reported a critical error. The real plugin filters of
BepInEx 5.4.23.5 (SPT 4.1.2) and BepInEx 6 (SPT 5.0) each accept their own plugin and skip the other one.
