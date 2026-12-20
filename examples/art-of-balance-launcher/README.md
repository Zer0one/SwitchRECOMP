# Art of Balance Windows Launcher

This optional Windows Forms example adapts [edremix's launcher 1.2.8](https://github.com/edremix/Art-of-Balance-Switch-PC-Port-by-edremix/releases/tag/v1.2.8) to a prepared Art of Balance 1.1 game folder for SwitchRecomp. It edits the local INI and starts the runtime in place. It does not import or recompile a game.

## Build

Use Windows PowerShell with the .NET Framework 4.x C# compiler. To build with a custom icon, supply your own `ArtOfBalance.ico` next to the script and run `.\Build-RecompLauncher.ps1`. To build without an icon, run the following from this directory.

~~~powershell
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /target:winexe /optimize+ /reference:System.Windows.Forms.dll /reference:System.Drawing.dll '/out:Art of Balance Launcher.exe' .\AobRecompLauncher.cs
~~~

## Use

Place the launcher beside `Art of Balance.exe`, `Art of Balance.ini`, `Art of Balance_code.dll` and the `Art of Balance_data` directory. These files and the icon are not included. Close the game before editing settings. **Save** writes the INI, **Save & Play** also starts the game and **Cancel** discards changes.

Under **Display & Graphics**, **FPS Counter (F2)** controls the runtime overlay. **Frame Limit** controls pacing independently. See [Windows rendering and input](../../WINDOWS_RENDERING.md) for runtime details.

SwitchRecomp by MZ Labs. Original launcher by edremix. See [LICENSE.txt](../../LICENSE.txt) and [NOTICE.txt](../../NOTICE.txt).
