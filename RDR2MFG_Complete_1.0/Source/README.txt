RDR2MFG Complete 1.0
Windows x64, .NET Framework 4.8. C# sources for the menu and the installer are included.
Build from the Source folder using the 64-bit .NET Framework compiler.
csc /target:library /platform:x64 /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:..\Files\ScriptHookRDRNetAPI.dll /out:..\Files\scripts\RDR2MfgMenu.dll RDR2MfgMenu.cs
Before building Setup, regenerate the file hashes in Data.cs after any changes to Files.
csc /target:winexe /platform:x64 /optimize+ /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /out:..\RDR2MFG_Setup.exe Setup.cs Data.cs Window.cs

The native ASI is unchanged from the local Quality v0.6 release. build06.py documents the exact
previous build step within the original project and requires that specific local v0.5 binary.
The C++ patch shows equivalent logic for the upstream 1.0.0 sources. It is not a standalone project.
No build commands are required for use.
