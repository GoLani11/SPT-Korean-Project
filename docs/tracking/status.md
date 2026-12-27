# Status

## Release 3.0.1 — 2026-12-27

In the Korean-only edition the map selection of SPT 5.0 showed `…` instead of map names. The cause was our own bold typeface. The game measures the text of many buttons and tabs with a hidden bold copy and gives the visible text exactly that width. The regular Korean font adds 3% of the font size between letters; `KoreanBoldFontFix` did not copy this value, so the hidden copy, and with it the box, was too narrow. In the bilingual edition the wider bold Latin letters made up for it. The bold typeface now has the same spacing. The purchase button of 2.4.6 had this cause too, so `ButtonEllipsisFix` was removed; its old line in the configuration file has no effect.

A scan of all 4,902 texts in the game files found 25 labels of this kind, all covered by the correction, and two other places where Korean did not fit. `ItemShortNameFix` now also shrinks names below the quick slots, such as 알루미늄 부목. The slot for a grenade launcher in the weapon window is now called 유탄발사기 instead of 총열 하부 유탄발사기 (`MOD_LAUNCHER`, commit `19528acb3ad282792b9d175a4cce5333249b99c7` of `spt-korean-translate`, branch `spt-5.0`).

A test plugin, not part of the package, checked the running game with an isolated server and copies of the profiles. With the old spacing all 13 map names and 14 flea market labels were cut off; with the new one none, and the nine checked bilingual map names fit as well. No text was cut off on the raid screens up to the start of the raid, the character screen with all its tabs, traders, flea market, presets, handbook, settings, hideout and an item window; the list of the messenger shortens its message previews on purpose. The first attempt at the quick slots failed in this check, because the compiler had copied the method we patched into another one. No raid was started, so the quick slots in a raid, which use the same class, were not seen.

The isolated check with the official Windows x64 server of 5.0.0 matched all packaged values in both languages. All 21 Python tests and the contract project pass, and the builds report zero warnings. No SPT 4.1 server was at hand; the loader assembly it reads has the same code as in 3.0.0 except for the version number. The ZIP has the SHA-256 `dd061108bf1c6ea7f381f5e871cdd718f2fcee429f5b56d9a1ae64b3403096e8`.

The author approved the publication on 2026-12-27: GitHub release `v.3.0.1` from `main`, with `SPT-KR-3.0.1.zip` as its only file.

## Release 3.0.0 — 2026-12-27

One ZIP, `SPT-KR-3.0.0.zip`, now serves SPT 3.8.3 to 5.0.0 and is installed the same way on every version. It holds the files of the published 2.1.1 ZIP unchanged and the parts for 5.0, whose texts are those of 2.4.8. The server mod was split, because SPT 4.1 reads the same mod folder and reports a critical error for an assembly built for 5.0: a loader built against SPT 4.1.0 does nothing on 4.1 and loads the 5.0 assembly from the subfolder `spt5` on 5.0. See decision 0010. The server console shows only the line of a successful start; the counts and the note on the bilingual edition are gone.

The isolated check with the official Windows x64 server of 5.0.0 matched all 51,919 packaged values in both languages, with the exceptions described for 2.4.7, and found exactly one line of this mod in the log. The official 4.1.2 server loaded the mod without a warning or error and kept its languages; with 2.4.8 it reported a critical error. The plugin filters of BepInEx 5.4.23.5 and BepInEx 6 each accept only their own plugin. The contract project and all Python tests pass, and the builds report zero warnings. No game client older than 5.0 was available, so the ZIP was not started in those games; their files are byte-identical to 2.1.1.

The author approved the publication on 2026-12-27: GitHub release `v.3.0.0` from `main`, with `SPT-KR-3.0.0.zip` as its only file. The last game session before it used 2.4.8. The client plugin for 5.0 differs from that version only in its version number; 3.0.0 itself had not been started in the game yet.

The file of the release was replaced on the same day, and the tag moved with it. The Forge rejected the first ZIP (SHA-256 `d7f150aa241e32fde48c259ae14b63dfcab23a28f6ff6511eb608e2ff4ae4b19`), because the server mod declared `com.golani.korean` and not the GUID registered there, `com.golani.koreanpatchfix`. In the new ZIP (SHA-256 `f54b2104e685c6a2ede3c1b462839b2f777b0faffd3a4d4b56c110544846646b`) only the loader assembly differs, and only in its GUID; people who installed the first one do not need the new one. The package script now compares the GUIDs. Both server checks and all 21 Python tests pass with the new ZIP.

## SPT 5.0 localization 2.4.8 — 2026-12-27

The names in the hideout customization menu follow one pattern. Walls, floors and ceilings now all end in 벽, 바닥 or 천장 (`벽돌` → `벽돌 벽`, `리놀륨` → `리놀륨 바닥`; only the wallpaper ends in 벽지). Posters, which mixed English titles, Korean titles and quotation marks, are all a Korean title followed by 포스터, as in 4.x. The tabs and headers use the same words as the items: 표적지 instead of 표적, 피규어 instead of 기념품. Decorations that had one name in the menu and another as a reward, although the Russian original uses the same one, now match. Three wrong names were corrected: Parquet, Geshen and a ceiling that showed `!!!TEMP!!!`. In all, 228 global texts and two shop texts changed; no code changed. The rules are in the translation guides of `spt-korean-translate`, branch `spt-5.0`, commit `2670775e61fd9343978c1eb59a279795e1c518ac`.

The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages, with the exceptions described for 2.4.7, and the answers to the game's requests. The contract project and all 17 Python tests pass, and the builds report zero warnings. The new names were confirmed in the game on 2026-12-27. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.7 — 2026-12-26

Texts that another mod changes are kept in Korean. The server mod ran after most mods and overwrote their changes to names, descriptions and quests, while every other language kept them; a test mod on an isolated server showed this. It now runs before other mods (`OnLoadOrder.Preload - 1`), and the server check covers it. The same check showed that the server itself replaces the text on resetting a profile for the story tasks: SPT names its launcher, while our Korean still named the website of the official game. The Korean text now names the launcher.

The Korean font now has the line height of the Latin fonts, 1.10 instead of 1.48 times the font size. `KoreanLineHeightFix` sets it in the font and replaces `HiddenLineFix`, which had to adjust every single text the game laid out, including those of other mods. All 11,172 Hangul syllables stay inside the Latin line. The other fixes lost the overhangs and negative line spacing they needed for the taller line. Calculated with the glyph widths of the game's fonts, all short names still fit, and two-line names are larger than before. Lines of long Korean texts are about a quarter closer together.

Each client fix can be turned off in `BepInEx/config/com.GoLani.koreanpatchfix.cfg`, runs after the patches of other mods on the same method and, for names of up to four letters, no longer changes the text. A patch on `SubcategoryView.SetExpandedStatus` that never took effect was removed. See decision 0009.

The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages, except four that the server or the test mod changes, which it checked separately, and the answers to the game's requests. The contract project and all 17 Python tests pass, and the builds report zero warnings. The new line height was confirmed in the game on 2026-12-27. No published SPT 5.0 mod was tested together with this one. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.6 — 2026-12-26

The purchase button of the flea market still showed `…` with 2.4.5, so the height of the line was not its cause. The game shows `…` alone when a label is too narrow; a line that is too tall disappears completely. The width of a button label comes from a second, hidden label, and it is too small for Korean. Why it is too small was found in 3.0.1. Of the 236 buttons of this kind in the scanned game files, 231 let the text pass the edge of the label and look right. The other five cut it off: purchase and remove an offer, add an offer, change and send. `ButtonEllipsisFix` makes them behave like the rest while a Korean language is active. No text changed.

The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages and the answers to the game's requests. The contract project and all 17 Python tests pass, and the builds report zero warnings. The button was confirmed in the game. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.5 — 2026-12-26

The voice commands and gestures of the Y menu had no text. The cause is the same as for the prestige titles and the item tiles: TextMeshPro drops a line that is taller than its box, and a Korean line is 1.48 times as high as the font size instead of 1.1 times. A voice command gets 15 pixels and needs 17.8. The new `HiddenLineFix` corrects the height check itself instead of single screens. It applies to the ellipsis and truncate overflow modes while a Korean language is active. The game files contain 131 text boxes of fixed height that show English but hid Korean, and more whose height is set by a layout. `GesturePhraseFix` shrinks the one voice command that is wider than its label, `응급처치 키트가 필요해!`. No text changed.

The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages and the answers to the game's requests. The contract project and all 17 Python tests pass, and the builds report zero warnings. The voice command menu was confirmed in the game. This version was also meant to fix the purchase button of the flea market, but did not; see 2.4.6. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.4 — 2026-12-26

Item tiles show Korean short names again. The name box of a tile is 16 pixels high and one line of Korean needs 16.3, so the game dropped the whole line; Latin names such as `MPX` need 12.4 and stayed visible. The new `ItemShortNameFix` of the client plugin gives the name room for two lines, shrinks long names from 11 to at least 7 points and breaks lines only between words. Titles of container windows had the same problem and are fixed too. Other languages keep the layout of the game. No text changed.

Calculated with the glyph widths of the game's fonts, all 3,956 short names of placeable items fit: 3,667 stay on one line at full size, 115 on one slightly smaller line and 174 use two lines. The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages and the answers to the game's requests. The contract project and all 17 Python tests pass, and the builds report zero warnings. The short names were confirmed in the game. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.3 — 2026-12-26

The client plugin fixes two problems found in the log of a game session with 2.4.0. After a language change, bold fonts had no Korean fallback any more: the plugin had replaced the game's Korean font in their lists, and the game never adds a missing one again. The plugin now puts it back before the game reorders the lists. The game also froze for 1.8 seconds at start and 2.1 seconds on each language change, mostly because it logged 5,914 to 9,532 warnings about empty texts; warnings are now paused during this step.

`global.kr-en.json` contains only the 6,226 texts that differ from the Korean edition, and the server reads the Korean texts once instead of twice. In a benchmark of the loading code this reduced the memory kept from 25.4 to 16.2 MB. No text changed; the texts come from `spt-korean-translate` branch `spt-5.0`, commit `7589cb38b0bfcc0f43725590eb949a1267477a46`.

The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages and the answers to the game's requests. The contract project and all 17 Python tests pass, and the builds report zero warnings. Both font fixes were confirmed in the game: the font update took 226 ms at start and 24 to 52 ms on a language change, and bold Korean kept its typeface. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.2 — 2026-12-24

Item short names use the Korean of 4.x again. 863 names whose English did not change had become English in 5.0 (`루블` → `RUB`), and 117 new items with the same English name, mostly color variants, now match them. No other text changed. The texts come from `spt-korean-translate` branch `spt-5.0`, commit `7589cb38b0bfcc0f43725590eb949a1267477a46`.

The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages and the answers to the game's requests. The contract project and all 16 Python tests pass, and the builds report zero warnings. The short names have not been checked on rendered game screens. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.1 — 2026-12-24

Both editions follow the 4.x rules again. The Korean edition of 2.2.0–2.4.0 contained no English at all; it now shows quest names and objectives, item-description headers and raid exits with English, identical to the bilingual edition. New and renamed 5.0 exits, transit targets, taxi stops and prestige names received the English that the 4.x bilingual edition uses. Quest texts are the same in both editions, so the package has no `quests.kr-en.json` and the server shares one quest table.

The isolated check with the official Windows x64 server matched all 51,919 packaged values in both languages and the answers to the game's requests. The contract project and all 16 Python tests pass, and the builds report zero warnings. The game's quest and exit text boxes wrap or overflow and do not hide a second line according to their serialized settings; this has not been confirmed on rendered screens. The texts come from `spt-korean-translate` branch `spt-5.0`, commit `6a3e0be5df23c8e58e8bde46ab9971345633adb4`. No GitHub release, tag or upload was created.

## SPT 5.0 localization 2.4.0 — 2026-12-24

`한국어 (한영 병기)` is now a second language in the game settings instead of a server-wide `config.json` switch. The package also contains the first SPT 5.0 client plugin, `src/ClientModFixPlugin50`. It gives bold Korean one consistent weight, shows the titles of prestige reward cards and makes room for two-line bilingual item names.

The isolated check with the official Windows x64 server compared all 51,919 packaged values in both languages, a text added by another mod, and the answers to the game's language, global locale and menu requests. It found no mismatch. The contract project and all 16 Python tests pass, and the builds report zero warnings. The texts come from `spt-korean-translate` branch `spt-5.0`, commit `be8a22f197446901efb2841df07bcdadbc279aa9`.

The prestige cards and bold text were confirmed in the game with the Korean edition. The bilingual edition has not been checked on rendered game screens. No GitHub release, tag or upload was created. The 2.1.1 client release is unchanged. See [the 5.0 localization](../server-locale-5.0.md).

## 2.1.1 — 2026-09-15

The client now translates unchanged Korean backend entries and automatically preserves modified/new mod text, including across partial updates and bilingual switches. No compatibility toggle or mod-specific list is exposed. Payload integrity checks and UI fixes remain enabled.

BetterKeys Updated 1.3.0 (source `957a17d69cbb8754efaa0ed010cc7c447570ba37`) was loaded by a separate SPT 3.9.8 server with no player profiles. It changed 206 descriptions. The original unconditional overlay would replace all 206; the new Harmony native-flow checks preserve them in both language modes, including cached reloads and later fragments. This is actual server-output validation, not a rendered-game test.

The translation checkout is `9be1db381e73d75eb2c9536afa15008a17a8f560`; this change does not edit its generated payloads. The new package is prepared under `artifacts/release-2.1.1`. Existing gameplay installations and the 2.1.0 handoff are not overwritten. Release publication remains a separate author action. See [2.1.1 release notes](../releases/2.1.1-release-notes.md).

The final Windows .NET Framework and five Unity Mono runs each pass 1,166,289 locale assertions and 28 short-name checks. Coverage includes every supported profile, preservation/removal of overrides, raw-fragment mirroring, a competing Harmony prefix suppressing updates, and both BetterKeys reload behaviors. All nine Python packaging tests pass. Build projects report zero warnings/errors.

## Previous handoff — 2026-09-12

2.1.0 is prepared as one common plugin-only ZIP with both language modes. The previous prototype is now the release implementation. No GitHub release/tag or asset upload was performed during preparation; publication remains the author's action.

The client logs version 2.1.0 and translation initialization results in BepInEx. Server locale modules and optional status modules are excluded. Existing UI fixes and native language switching remain included.

The release payloads use translation commit `c5fa8fa41eeeff40684632bc2747cdfc80a07e2c`.
This refresh corrects mistranslations and aligns item names, colors, part terms,
Hideout descriptions and quest objective wording. The base dataset changes 736
values; older datasets retain their version-specific overrides and quest facts.
The existing IceBreaker name and Boreas description remain included, and the
4.1.5 profile continues to use the verified 4.1.3 dataset.

The active `D:\SPT-Korean-Release\2.1.0` handoff and six available SPT installation
roots were refreshed in place without a new backup at the user's request. The installed
plugin and locale bundle now report 2.1.0, and the retired test status companions were
removed from those roots.

## Verification

- All 24 packaged locale files match the pinned translation sources byte for byte. All eight English payloads and every locale's key set/order remain unchanged from the previous handoff. The 16 Korean/Korean-English payloads contain the changes listed below.
- All nine translation profiles pass full-payload/native-flow contracts, including both reload behaviors and a simulated compatible 4.1.6 upgrade.
- Windows .NET Framework and five installed Unity Mono runtimes each pass 1,164,129 locale assertions and 28 short-name lifecycle checks using real Harmony.
- Installed client metadata probes pass for 3.8.3, 3.9.8, 3.10.5, 3.11.4 and 4.1.5.
- The final ZIP is reopened for exact file-path/hash validation, extracted, and tested again on Windows .NET Framework.
- Binary assembly version, plugin registration, version constant, manifest version and DLL hash are checked together.
- Translation validation passes all 268 pytest tests and rebuilds all eight supported versions without changing the pinned outputs. All nine Python packaging tests pass. The release plugin and two contract projects build with zero warnings/errors using the local SPT 3.8.3 client references.
- All 30 package files match the release archive on each installed root, and each installed English source matches its selected profile. Windows native-flow verification passes against all six installed bundles. SPT 3.8.3, 3.9.8, 3.10.5, 3.11.4 and 4.1.5 also pass 1,164,129 assertions and 28 short-name checks on their own Unity Mono runtimes.

Changed values in each language mode, compared with the September 11 handoff:

| SPT profile | Translation dataset | Changed values per Korean payload |
| --- | --- | ---: |
| 3.8.3 | 3.8.3 | 447 |
| 3.9.8 | 3.9.8 | 510 |
| 3.10.5 | 3.10.5 | 605 |
| 3.11.4 | 3.11.4 | 669 |
| 4.0.13 | 4.0.13 | 716 |
| 4.1.0 | 4.1.0 | 736 |
| 4.1.2 | 4.1.2 | 736 |
| 4.1.3 | 4.1.3 | 736 |
| 4.1.5 | 4.1.3 (shared) | 736 |

## Limits

Local 4.0.13 lacks game assemblies/runtime; its installed payload passes hash, English-source and Windows fixture checks only. SPT 4.1.0, 4.1.2 and 4.1.3 installation roots are unavailable, so their profiles retain payload and fixture coverage only. Automated Unity Mono tests do not render game screens. This refresh has not been visually tested in the game.

The matching local server database is required. Server-rendered text and every other-mod combination are not guaranteed. Future stable 4.1.x patches must pass runtime compatibility checks; the simulated upgrade does not certify an actual future installation.

See [release notes](../releases/2.1.0-release-notes.md), [installation guide](../releases/2.1.0-install.md) and [architecture](../architecture.md).
