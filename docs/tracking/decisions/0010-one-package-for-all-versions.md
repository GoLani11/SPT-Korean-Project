# 0010: One Package for All SPT Versions

## Status

Accepted. Replaces the separate ZIP for SPT 5.0 of 0007.

## Context

Release 2.1.1 serves SPT 3.8.3 to 4.1.5 with one ZIP. SPT 5.0 needs a server mod and another client plugin. The user wants one download again. The client plugins do not disturb each other, because BepInEx 5 and 6 skip each other's plugins. The server mod does: SPT 4.1 reads the same mod folder and reports a critical error for an assembly built for 5.0. The game clients that are needed to rebuild the 2.1.1 plugin are no longer available on the build computer.

## Decision

Ship one ZIP that is installed the same way on every version. Take the files for 3.8.3–4.1.5 unchanged from the published 2.1.1 ZIP, pinned by its SHA-256. Put a small loader assembly, built against SPT 4.1.0, in front of the 5.0 server mod. It does nothing on 4.1 and loads the 5.0 assembly from a subfolder on 5.0.

## Consequences

The older plugin still reports version 2.1.1 in the game log. The loader may only use what SPT 4.1.0 and 5.0 have in common. A new SPT version that changes the mod interface needs another check with real servers of both versions. Installations of SPT 4.0 and older get an unused `SPT_Runtime` folder.
