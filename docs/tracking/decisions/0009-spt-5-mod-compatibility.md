# 0009: SPT 5.0 Mod Compatibility and Korean Line Height

## Status

Accepted

## Context

The server mod patched Korean at `PostLoad + 1`. A mod that changed a text of the game earlier lost that change in Korean only, although the 4.x releases keep the texts of other mods. On the client, Korean disappeared in boxes made for Latin text, because the Korean font claims a taller line than its glyphs need. The fixes for this enlarged single boxes and corrected the height check of every text the game laid out.

## Decision

Patch Korean before other mods. Give the Korean font the line metrics of the game's Latin fonts while a Korean language is active, and remove the hook on the text layout. Let each client fix be turned off in the BepInEx configuration and run after other patches of the same method.

## Consequences

Other mods treat our Korean like any other language of the game, and their own screens show Korean without extra work. A name changed by another mod has no English in the bilingual edition. Lines of long Korean texts are closer together than in the official game. New fixes can assume that Korean needs as much height as English.
