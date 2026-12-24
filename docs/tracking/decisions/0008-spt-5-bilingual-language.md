# 0008: SPT 5.0 Bilingual Language and Client Plugin

## Status

Accepted

## Context

Decision 0007 made the bilingual edition a server setting because a new language would need client font support, and it left out UI adjustments until an IL2CPP plugin existed. That plugin is now needed anyway: the game hides Korean titles on prestige reward cards and mixes two weights in bold Korean text.

## Decision

Register `kr-en` as `한국어 (한영 병기)` next to `kr`, as decision 0006 does for 4.x, and remove `config.json`. The server mod builds the new language from the finished Korean tables after all other mods have loaded. `src/ClientModFixPlugin50` assigns the Korean font to it and adjusts text boxes. One ZIP contains both parts.

Both editions keep the text rules of 4.x: `kr` shows English in quest names and objectives, item-description headers and raid exits, and `kr-en` adds the remaining bilingual texts.

## Consequences

Each player selects the edition in the game settings and can switch without restarting the server. Texts from other mods appear in both languages. Building the package now needs an SPT 5.0 game folder with BepInEx interop assemblies; the server mod alone still builds from public NuGet packages. A player who removes the mod must first select another language, because the server has no menu texts for `kr-en` without it.
