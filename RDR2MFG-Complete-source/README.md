# RDR2 MFG Complete 1.0 — source for review

Unofficial Vulkan DLSS Frame Generation extension for Red Dead Redemption 2 story mode. This repository corresponds to the Complete 1.0 package submitted to [Nexus Mods](https://www.nexusmods.com/reddeadredemption2/mods/12497).

## Files supplied for review

- `src/`: exact C# source of the Windows setup application and in-game menu included in Complete 1.0.
- `native/`: exact Python build steps used to produce the two modified native plug-ins from specific upstream releases, plus C++ source equivalents and patches. The C++ files describe the changes but were not used to compile the distributed ASIs.
- `config/`: configuration shipped in the release.
- `licenses/`: original third-party licensing notices.
- `SHA256.json`: SHA-256 of the uploaded archive and its contents.

No game assets, saves, account data, executable binaries, or third-party SDK binaries are distributed in this source repository.

## Build and verification

Follow [BUILD.md](BUILD.md). The native outputs can be reproduced from the pinned input binaries and verified byte for byte. Managed C# builds using the legacy compiler can have different timestamps and assembly identifiers even when built from identical source. The manifest records the original distributed files.

## Runtime behavior

The setup uses a user-selected RDR2 directory, verifies hashes, installs the mod files and preserves replaced files. It can disable the three mod plugins or restore the original state. It checks for a suitable Script Hook and ASI loader and, only if missing, can obtain the pinned release via the author's site or a local archive.

The ASIs are based on RDR2FrameGen and MFG Unlocker. They integrate with Vulkan/Streamline for frame generation in story mode. The menu exposes generation modes X2 through X6 and camera diagnostics. It draws only while open. Generation modes above X2 on RTX 40-series are experimental. Results depend on GPU, graphics settings, game build and drivers.

## Upstream

- [RDR2FrameGen 1.0.0](https://github.com/163leon/RDR2FrameGen/releases/tag/v1.0.0)
- [MFG Unlocker 1.8.1](https://github.com/dashdogy/MFG-Unlocker/releases/tag/v1.8.1)
- [NVIDIA Streamline 2.14.16](https://github.com/NVIDIA-RTX/Streamline/releases/tag/v2.14.16)
- [Community Script Hook RDR2 .NET](https://github.com/slipzdev/ScriptHookRDR2DotNet)
- [Script Hook RDR2 by Alexander Blade](https://www.dev-c.com/rdr2/scripthookrdr2/)

See licenses and upstream notices. No endorsement by Rockstar or NVIDIA is claimed.
