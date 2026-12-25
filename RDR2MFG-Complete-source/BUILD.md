# Rebuilding Complete 1.0 for review

## Native modules

Use Python 3 and the original release files, extracted from the upstream archives. Obtain the exact binaries from RDR2FrameGen 1.0.0 and MFG Unlocker 1.8.1. Do not execute them during this build.

From the repository root, run:

```powershell
python native/reproduce.py --framegen C:\path\to\RDR2FrameGen.asi --unlocker C:\path\to\MFGUnlocker.dll
```

The script verifies the two input hashes and builds into a fresh temporary directory. It only alters copies of the game-mod binaries, not the game itself or any system files. Output is written to build-native. The hashes of both outputs must match SHA256.json. The script runs the three original RDR2FrameGen build steps in order, and reproduces the separate compatibility modification to MFG Unlocker used in v0.3.

## Managed code

Windows x64, .NET Framework 4.8, the .NET Framework 64-bit C# compiler, and the matching ScriptHookRDRNetAPI.dll are required. Obtain the latter from the legacy Community Script Hook RDR2 .NET release (the API version used is 1.0.5.5). Verify its hash against SHA256.json.

From the repository root:

```powershell
$csc = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$api = 'C:\path\to\ScriptHookRDRNetAPI.dll'
New-Item -ItemType Directory -Force build-managed | Out-Null
& $csc /nologo /target:library /platform:x64 /optimize+ /warnaserror+ "/reference:$api" /r:System.Drawing.dll /r:System.Windows.Forms.dll /out:build-managed\RDR2MfgMenu.dll src\RDR2MfgMenu.cs
& $csc /nologo /target:winexe /platform:x64 /optimize+ /warnaserror+ /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /out:build-managed\RDR2MFG_Setup.exe src\Setup.cs src\Data.cs src\Window.cs
```

The compiler is not deterministic. Recompilation is a source review step. The original Data.cs intentionally pins the original payload file hashes. If making a new test distribution using recompiled binaries, regenerate those hash entries for that new payload before building Setup. Do not change the checksum manifest for the originally submitted release.

## Third-party runtime

The submitted distribution includes the unmodified Streamline runtime files and the two unmodified Community Script Hook RDR2 .NET binaries recorded in SHA256.json. Script Hook RDR2 itself is acquired separately from the original author and verified by Setup. The installer copies the game's own DLSS SR library when needed. The source-only repository does not redistribute the third-party binaries.

## Verification limitations

Native output hashes have been checked against the submitted archive. Installer and menu were compiled with the stated C# compiler. Setup's clean-install and rollback paths were tested on disposable directory copies, and the menu's closed-overlay behavior was tested with simulated inputs. No assertion is made that the package is certified malware-free or that different game/driver versions will behave identically.
