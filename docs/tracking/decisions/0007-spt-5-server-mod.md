# 0007: SPT 5.0 Server Mod

## Status

Accepted. The bilingual server setting and the missing client plugin are superseded by 0008.

## Context

Release 2.1.1 localizes the net48 client. SPT 5.0 uses an IL2CPP client that cannot load that plugin, and it stores quest, dialogue and shop texts outside the global locale. A client port would need new hooks for each text source and a local game installation to build.

## Decision

Ship one server mod for SPT 5.0 in its own ZIP. It patches the global, quest, dialogue, shop and menu tables in memory and leaves `SPT_Data` untouched. The 2.1.1 client release stays unchanged for 3.8.3–4.1.5.

## Consequences

The 5.0 build needs only the public NuGet packages and can be checked against a real server without the game. Bilingual display is a server setting that replaces the `kr` texts instead of a second in-game language, because a new language would need client font support. Client UI adjustments are not available on 5.0 until an IL2CPP client plugin is written. Texts supplied by other mods keep their own wording unless they reuse an official key.
