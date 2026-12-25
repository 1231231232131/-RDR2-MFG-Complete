Community Script Hook RDR2 .NET
============================

INSTALL:
Copy ScriptHookRDRDotNet.asi, ScriptHookRDRNetAPI.dll, AND ScriptHookRDRDotNet.ini to your RDR2 Install folder.
Install Scripts into RDR2 Installation Folder/scripts/ 

For Developers:
Create .NET Framework project ≥ 4.8
Add Reference to ScriptHookRDRNetAPI.dll
use RDR2 namespace
**See ExampleScript.cs**

You can use Insert in game to reload scripts, key is changeable in .ini, if you want to disable this feature, set the ReloadKey to None
The in game console can be opened by pressing F8, this key is also changeable in .ini

============================

This is an ASI plugin for Red Dead Redemption 2, ported from ScriptHookVDotNet (https://github.com/crosire/scripthookvdotnet/), 
based on the C++ ScriptHook by Alexander Blade, which allows running scripts written in any .NET language in-game.

The issues page should be primarily used for bug reports and enhancement ideas. 
Questions related to RDR2 scripting in general are better off in forums dedicated to this purpose, 
like  NexusMods (https://www.nexusmods.com/reddeadredemption2) or gtaforums.com (https://gtaforums.com/forum/459-modding/).

Requirements

* [C++ ScriptHookRDR2 by Alexander Blade](http://www.dev-c.com/rdr2/scripthookrdr2/)
* [.NET Framework ≥ 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48)
* [Visual C++ Redistributable for Visual Studio 2019 x64](https://support.microsoft.com/en-us/help/2977003/the-latest-supported-visual-c-downloads)

Downloads

Pre-built binaries can be found on the [releases](https://github.com/saltyq/scripthookrdr2dotnet/releases) page.

## Contributing

Github source: https://github.com/Saltyq/ScriptHookRDR2DotNet

You'll need Visual Studio 2017 or higher to open the project file and the [Script Hook RDR2 SDK](http://dev-c.com/rdr2/scripthookrdr2/) extracted into "[/sdk](/sdk)".

Additionally, create an environment variable called `RDR2DN_VERSION` and set it to the version you are attempting to build.

Any contributions to the project are welcomed, it's recommended to use GitHub [pull requests](https://help.github.com/articles/using-pull-requests/).
