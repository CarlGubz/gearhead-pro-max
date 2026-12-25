# Building and publishing Gearhead Mech Pro

This guide covers every way to build Gearhead Mech Pro and to publish a release that runs on other computers: from
Visual Studio, from VS Code, or from any terminal. All commands are PowerShell commands, run from the repository root
(the folder that holds `GearheadMechPro.sln`) unless a step says otherwise.

## Contents

1. [Summary of the commands](#1-summary-of-the-commands)
2. [What has to be installed](#2-what-has-to-be-installed)
3. [First build after a clone](#3-first-build-after-a-clone)
4. [Debug build](#4-debug-build)
5. [Release build](#5-release-build)
6. [Publishing a release that runs without .NET](#6-publishing-a-release-that-runs-without-net)
7. [Checking a published release](#7-checking-a-published-release)
8. [Working in VS Code](#8-working-in-vs-code)
9. [Working in Visual Studio](#9-working-in-visual-studio)
10. [Building with the dotnet command](#10-building-with-the-dotnet-command)
11. [Build options](#11-build-options)
12. [Cleaning](#12-cleaning)
13. [Troubleshooting](#13-troubleshooting)
14. [Before you hand a release to someone](#14-before-you-hand-a-release-to-someone)

---

## 1. Summary of the commands

Set the MSBuild path once per terminal session:

```powershell
$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
```

| Goal | Command |
|---|---|
| Debug build | `& $msbuild GearheadMechPro.sln -restore -p:Configuration=Debug -p:Platform=x64 -m` |
| Release build (needs .NET 10 installed to run) | `& $msbuild GearheadMechPro.sln -restore -p:Configuration=Release -p:Platform=x64 -m` |
| Self-contained release (runs anywhere) | `& $msbuild GearheadMechPro.sln -restore -p:Configuration=Release -p:Platform=x64 -p:RuntimeIdentifier=win-x64 -p:SelfContained=true` |
| Package the release as a zip | see [6.3](#63-step-3-package-the-folder-and-zip-it) |
| Run the build | `.\GearheadMechPro\bin\x64\<Configuration>\GearheadMechPro.exe` |

> The self-contained build has no `-m`. See [Troubleshooting](#a-file-is-being-used-by-another-process-depsjson).

---

## 2. What has to be installed

Install these whether you work in Visual Studio or VS Code. VS Code is only an editor: the compilers and MSBuild come
from Visual Studio.

| Component | Why it is needed |
|---|---|
| **Visual Studio 2026** (any edition) **or Build Tools for Visual Studio 2026** | MSBuild, the C# compiler and the C++ compiler |
| Workload **.NET desktop development** (in Build Tools: **.NET desktop build tools**) | Builds the WinForms projects; installs the .NET 10 SDK |
| Workload **Desktop development with C++**, with the component **C++ CMake tools for Windows** | Builds `vtkNative`, the native library of the 3D view |
| **.NET 10 SDK** (comes with the first workload) | Targets `net10.0-windows` |
| **Internet access on the first build** | Downloads NuGet packages and the VTK SDK (about 60 MB) |
| **VS Code** with the **C# Dev Kit** extension (optional) | Only if you want to work in VS Code |

If you do not want the full Visual Studio IDE, install **Build Tools for Visual Studio 2026** instead. It holds the same
MSBuild, compilers and CMake without the IDE.

### Checking the installation

```powershell
# MSBuild of Visual Studio (the path below is for the Community edition; use Professional, Enterprise or BuildTools
# in place of Community for those)
Test-Path "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"

# CMake installed with Visual Studio
Test-Path "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"

# .NET SDKs and runtimes: a 10.0 or newer SDK and the Microsoft.WindowsDesktop.App 10.0 runtime are needed
dotnet --list-sdks
dotnet --list-runtimes
```

To find the MSBuild of any installed Visual Studio edition without guessing the path:

```powershell
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * `
    -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
$msbuild
```

---

## 3. First build after a clone

```powershell
git lfs install
git clone https://github.com/CarlGubz/gearhead-pro-max.git
cd gearhead-pro-max
git lfs pull     # the binaries of ThirdParty\base; a clone made with Git LFS installed already has them

$msbuild = "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe"
& $msbuild GearheadMechPro.sln -restore -p:Configuration=Debug -p:Platform=x64 -m
```

The first build:

1. restores the NuGet packages (`-restore`);
2. downloads the VTK SDK into `vtkNative\sdk` and configures `vtkNative` with CMake into `vtkNative\build`;
3. builds every project, moves the assemblies into `lib`, and copies the meshers, licenses and help, and the base
   folders `Models`, `Solver` (CalculiX), `Python` and `Tools` from `ThirdParty\base`;
4. runs `PmxTool schema --check` against `Schema_Snapshot.txt`, which fails the build if a stored type changed.

Later builds skip the downloads and only rebuild what changed.

The build stops with `error GHBASE` if `ThirdParty\base` holds Git LFS pointer files in place of the binaries: run
`git lfs pull` and build again. Then start the application:

```powershell
.\GearheadMechPro\bin\x64\Debug\GearheadMechPro.exe
```

---

## 4. Debug build

```powershell
& $msbuild GearheadMechPro.sln -restore -p:Configuration=Debug -p:Platform=x64 -m
```

* Output: `GearheadMechPro\bin\x64\Debug`
* Assemblies stay IL (no ReadyToRun), so the edit-build loop is fast.
* Needs the .NET 10 Windows Desktop runtime on the computer that runs it.

Building one project and what it depends on, for example only `UserControls`:

```powershell
& $msbuild UserControls\UserControls.csproj -restore -p:Configuration=Debug -p:Platform=x64
```

Build the whole solution, not `GearheadMechPro.csproj` alone, before you run the application: `PmxTool` and `GmshCaller` are
built by the solution and copied by the post-build step of `GearheadMechPro`.

### Output layout

```
GearheadMechPro\bin\x64\<Configuration>\
  GearheadMechPro.exe          window application            <- start this
  GearheadMechPro.com          console host for batch runs
  Register-GearheadFileTypes.ps1
  LICENSE
  lib\                        GearheadMechPro.dll, every other assembly, VTK, Gmsh, HiGHS, PmxTool, GmshCaller
  Meshers\                    Netgen, Mmg, QuadWild
  Help\                       Python API help and the agent skill
```

---

## 5. Release build

```powershell
& $msbuild GearheadMechPro.sln -restore -p:Configuration=Release -p:Platform=x64 -m
```

* Output: `GearheadMechPro\bin\x64\Release`
* The assemblies are compiled ahead of time (ReadyToRun) for a faster start. Turn it off with
  `-p:GearheadMechProReadyToRun=false`.
* This build is **framework-dependent**: it runs only where the **.NET 10 Windows Desktop runtime (x64)** is
  installed. To give it to other people, publish a self-contained release instead (section 6).

---

## 6. Publishing a release that runs without .NET

A **self-contained** release carries its own copy of the .NET 10 runtime in `lib`, so the other computer needs nothing
installed. It is about 330 MB unpacked and about 130 MB as a zip.

Why not the **Publish** command of Visual Studio? The application starts `lib\GearheadMechPro.dll` from the apphost in the
output folder and loads VTK and the meshers by path. A single-file publish cannot keep that layout. A plain
self-contained build of the whole solution can, so a release is a build, then a copy and a zip.

### 6.1 Step 1: clean the Release output

The self-contained build and the framework-dependent build write to the same `GearheadMechPro\bin\x64\Release` folder.
Runtime files left from one kind of build break the other (see
[Troubleshooting](#pmxtool-exits-with-code--2147450730-0x80008096)), so empty the folder first:

```powershell
$release = "GearheadMechPro\bin\x64\Release"
if (Test-Path $release) { Get-ChildItem $release -Force | Remove-Item -Recurse -Force }
```

### 6.2 Step 2: build self-contained

```powershell
& $msbuild GearheadMechPro.sln -restore -p:Configuration=Release -p:Platform=x64 -p:RuntimeIdentifier=win-x64 -p:SelfContained=true
```

* Takes 6 to 10 minutes. The first run downloads the runtime packs from NuGet.
* **Do not add `-m`.** With these properties the libraries are built twice, and two parallel builds write the same
  `.deps.json` at once.
* `RuntimeIdentifier` and `SelfContained` apply to every project, so `PmxTool.exe` and `GmshCaller.exe` in `lib` are
  self-contained too and use the runtime beside them.
* The build must end with `Build succeeded` and `0 Error(s)`.

### 6.3 Step 3: package the folder and zip it

```powershell
$release = "GearheadMechPro\bin\x64\Release"
$publish = "$release\publish"
$folder  = "$publish\win-x64"
$zip     = "$publish\GearheadMechPro-win-x64.zip"

# Start from an empty publish folder
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

# Copy the build output, leaving out the publish folder itself
$exclude = Join-Path (Resolve-Path $release).Path "publish"
robocopy $release $folder /E /XD $exclude /NJH /NJS /NDL /NFL /NP | Out-Null

# The runtime's WinForms translations and createdump.exe belong beside the runtime, in lib
foreach ($culture in "cs", "ko", "pl", "pt-BR", "zh-Hans", "zh-Hant") {
    if (Test-Path "$folder\$culture") {
        robocopy "$folder\$culture" "$folder\lib\$culture" /E /MOVE /NJH /NJS /NDL /NFL /NP | Out-Null
    }
}
if (Test-Path "$folder\createdump.exe") { Move-Item "$folder\createdump.exe" "$folder\lib\createdump.exe" -Force }

# Zip the contents of the folder
Compress-Archive -Path "$folder\*" -DestinationPath $zip -Force
Get-Item $zip | Select-Object Name, @{ n = "MB"; e = { [math]::Round($_.Length / 1MB, 1) } }
```

The result:

* `GearheadMechPro\bin\x64\Release\publish\win-x64\`: the release folder
* `GearheadMechPro\bin\x64\Release\publish\GearheadMechPro-win-x64.zip`: the same folder as a zip

> robocopy returns exit code 1 when it copied files. That is success: only codes 8 and higher are errors.

The base folders `Models`, `Solver` (CalculiX), `Python` and `Tools` are already in the release: the build copies them
from `ThirdParty\base` (see [ThirdParty/base/README.md](ThirdParty/base/README.md)), with their license texts.

### 6.4 Using the release on another computer

1. Copy `GearheadMechPro-win-x64.zip` to the computer and unzip it into any folder, for example
   `C:\Programs\GearheadMechPro`. Keep the folder structure: `GearheadMechPro.exe` needs `lib` beside it.
2. Start `GearheadMechPro.exe`.
3. Optional: run `Register-GearheadFileTypes.ps1` to open `.ghp` (and `.ghpm`) files with the application.
4. Set the CalculiX executable in **Tools → Settings → Solver** to `Solver\ccx_dynamic.exe` in the release folder.

The computer needs Windows 10 or 11 (x64) with OpenGL 3.2 or newer. It does not need .NET.

---

## 7. Checking a published release

### The application starts

```powershell
$folder = "GearheadMechPro\bin\x64\Release\publish\win-x64"
& "$folder\GearheadMechPro.com" --help
$LASTEXITCODE    # 0
```

### It uses its own runtime, not an installed .NET

The .NET host writes its decisions to a trace file when `COREHOST_TRACE` is set:

```powershell
Remove-Item "$env:TEMP\gearhead-trace.txt" -ErrorAction SilentlyContinue   # the host appends to the file
$env:COREHOST_TRACE = "1"
$env:COREHOST_TRACEFILE = "$env:TEMP\gearhead-trace.txt"
& "$folder\GearheadMechPro.com" --help *> $null
Remove-Item Env:COREHOST_TRACE, Env:COREHOST_TRACEFILE

Select-String "$env:TEMP\gearhead-trace.txt" -Pattern "self-contained|CoreCLR path =" | ForEach-Object { $_.Line.Trim() }
```

A self-contained release prints `Executing as a self-contained app` and a `CoreCLR path` inside the release's `lib`
folder. If it shows `C:\Program Files\dotnet\shared\...`, the build was framework-dependent: repeat section 6.

### Every program in lib is self-contained

```powershell
foreach ($name in "GearheadMechPro", "PmxTool", "GmshCaller") {
    $config = Get-Content "$folder\lib\$name.runtimeconfig.json" -Raw | ConvertFrom-Json
    "{0,-11} {1}" -f $name, $(if ($config.runtimeOptions.includedFrameworks) { "self-contained" } else { "NEEDS .NET INSTALLED" })
}
```

The best test is still a computer, or a clean virtual machine, without .NET 10.

---

## 8. Working in VS Code

The build is the same MSBuild command, so everything in sections 4 to 7 works in the VS Code terminal
(**Terminal → New Terminal**, PowerShell).

### Extensions

* **C# Dev Kit** (`ms-dotnettools.csdevkit`): IntelliSense, the Solution Explorer and the debugger. Open the
  repository folder; it finds `GearheadMechPro.sln`.
* Optional: **CMake Tools** if you edit `vtkNative`.

The WinForms designer exists only in Visual Studio. Edit forms in code in VS Code, or open Visual Studio for designer
work.

### Tasks for the build

To run the builds from **Terminal → Run Task**, create `.vscode\tasks.json`:

```json
{
  "version": "2.0.0",
  "tasks": [
    {
      "label": "Build (Debug)",
      "type": "process",
      "command": "C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe",
      "args": ["GearheadMechPro.sln", "-restore", "-p:Configuration=Debug", "-p:Platform=x64", "-m", "-v:m"],
      "problemMatcher": "$msCompile",
      "group": { "kind": "build", "isDefault": true }
    },
    {
      "label": "Build (Release)",
      "type": "process",
      "command": "C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe",
      "args": ["GearheadMechPro.sln", "-restore", "-p:Configuration=Release", "-p:Platform=x64", "-m", "-v:m"],
      "problemMatcher": "$msCompile",
      "group": "build"
    },
    {
      "label": "Build (Release, self-contained)",
      "type": "process",
      "command": "C:\\Program Files\\Microsoft Visual Studio\\18\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe",
      "args": ["GearheadMechPro.sln", "-restore", "-p:Configuration=Release", "-p:Platform=x64",
               "-p:RuntimeIdentifier=win-x64", "-p:SelfContained=true", "-v:m"],
      "problemMatcher": "$msCompile",
      "group": "build"
    }
  ]
}
```

**Ctrl+Shift+B** runs the default task, *Build (Debug)*. Errors appear in the **Problems** panel and link to the source.
For a release, empty the Release folder first (section 6.1). After *Build (Release, self-contained)*, run the packaging
commands of section 6.3 in the terminal.

### Running and debugging

To start the Debug build under the debugger with **F5**, create `.vscode\launch.json`:

```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": "Gearhead Mech Pro (Debug)",
      "type": "coreclr",
      "request": "launch",
      "preLaunchTask": "Build (Debug)",
      "program": "${workspaceFolder}\\GearheadMechPro\\bin\\x64\\Debug\\GearheadMechPro.exe",
      "cwd": "${workspaceFolder}\\GearheadMechPro\\bin\\x64\\Debug",
      "console": "internalConsole",
      "justMyCode": true
    }
  ]
}
```

To debug a running instance instead, start `GearheadMechPro.exe` and use **Run → Attach to .NET process** (C# Dev Kit).

---

## 9. Working in Visual Studio

1. Open `GearheadMechPro.sln`.
2. **Build → Configuration Manager**: *Active solution platform* = **x64**; configuration **Debug** or **Release**.
3. **Build → Build Solution** (Ctrl+Shift+B) to build, or **Start** (F5) to build and run.

The output is the same as from the command line: `GearheadMechPro\bin\x64\<Configuration>`.

**Do not use Build → Publish** (the profile `GearheadMechPro\Properties\PublishProfiles\FolderProfile.pubxml`). It asks
for a single-file, self-contained publish, which does not fit the layout of the application. It fails with
*"Publish has encountered an error. We were unable to determine the cause of the error"*, and it leaves runtime files
in `GearheadMechPro\bin\x64\Release` that break the next Release build. To publish, follow section 6 in the Developer
PowerShell (**Tools → Command Line → Developer PowerShell**).

---

## 10. Building with the dotnet command

Use MSBuild from Visual Studio when you can. `dotnet build` and `dotnet publish` work as well, but they need two
properties that Visual Studio otherwise provides:

* `VtkNativeCMake`: the CMake of Visual Studio, which MSBuild finds by itself and `dotnet` does not;
* `SolutionDir`: used by the post-build step; it is set only when a solution is built.

```powershell
$cmake = "C:\Program Files\Microsoft Visual Studio\18\Community\Common7\IDE\CommonExtensions\Microsoft\CMake\CMake\bin\cmake.exe"

dotnet build GearheadMechPro.sln -c Release -p:Platform=x64 "-p:VtkNativeCMake=$cmake"
```

When you build `GearheadMechPro.csproj` instead of the solution, also pass `"-p:SolutionDir=$PWD\"`. The C++ build of
`vtkNative` still needs Visual Studio or Build Tools installed.

---

## 11. Build options

Pass any of these as `-p:Name=Value` to MSBuild or `dotnet`.

| Property | Default | Effect |
|---|---|---|
| `Configuration` | `Debug` | `Debug` or `Release` |
| `Platform` | `x64` | Only `x64` is supported |
| `RuntimeIdentifier` + `SelfContained` | not set | `win-x64` + `true` makes a self-contained build (section 6) |
| `GearheadMechProReadyToRun` | `true` in Release | `false` leaves the assemblies as IL |
| `VtkNativeSkipBuild` | `false` | `true` skips the CMake build of `vtkNative` (uses what is in `vtkNative\build`) |
| `VtkNativeCMake` | CMake of Visual Studio | Path of another `cmake.exe` |
| `VtkNativeVtkDir` | the downloaded VTK SDK | Folder of `vtk-config.cmake` of a local VTK build |
| `VtkNativeSdkUrl` | GitHub release in `vtkControl.csproj` | Where the VTK SDK is downloaded from |

Useful MSBuild switches:

| Switch | Effect |
|---|---|
| `-restore` | Restores NuGet packages before the build; harmless on every build |
| `-m` | Builds projects in parallel (not with `SelfContained=true`) |
| `-v:m` | Minimal output; `-v:n` or `-v:d` for more |
| `-clp:ErrorsOnly` | Prints only the errors |
| `-bl` | Writes `msbuild.binlog`, which the MSBuild Structured Log Viewer opens |
| `-t:Rebuild` | Cleans and builds everything again |

---

## 12. Cleaning

```powershell
# Clean one configuration through MSBuild
& $msbuild GearheadMechPro.sln -t:Clean -p:Configuration=Release -p:Platform=x64

# Remove every bin and obj folder of the C# projects (a full fresh start; the next build restores again)
Get-ChildItem -Directory -Recurse -Include bin, obj |
    Where-Object { $_.FullName -notmatch '\\(vtkNative|ThirdParty)\\' } |
    Remove-Item -Recurse -Force

# Rebuild vtkNative from scratch (CMake configures it again on the next build)
Remove-Item vtkNative\build -Recurse -Force

# Download the VTK SDK again
Remove-Item vtkNative\sdk -Recurse -Force
```

Close Visual Studio and any running Gearhead Mech Pro first: open files cannot be deleted.

---

## 13. Troubleshooting

### "Publish has encountered an error. We were unable to determine the cause of the error"

Visual Studio shows this when the build that runs before a publish fails. Run the build from the command line
(section 5) to see the real error, and publish with section 6 instead of Visual Studio's Publish.

### `'Resources' does not contain a definition for 'Close'` (and dozens like it)

Visual Studio has regenerated `Properties\Resources.Designer.cs` of `UserControls` or `GearheadMechPro` without its
entries. This happens when it runs the generator before the project has finished loading. The `.resx` files and
images are fine. Fix:

1. Open the solution in Visual Studio and wait until loading finishes.
2. In Solution Explorer, right-click `UserControls\Properties\Resources.resx` → **Run Custom Tool**. Do the same for
   `GearheadMechPro\Properties\Resources.resx`.
3. Check that each `Resources.Designer.cs` now has one property per image (about 55 in UserControls, about 101 in
   Gearhead Mech Pro), then build again.

### `PmxTool ... exited with code -2147450730` (0x80008096)

The .NET host of `PmxTool.exe` found runtime files in `lib` that do not match its build: a framework-dependent
`PmxTool` beside the runtime of a self-contained build, usually left by Visual Studio's Publish or by an earlier
self-contained build. Empty `GearheadMechPro\bin\x64\Release` (section 6.1) and build again. Use the self-contained command
if you want a self-contained release.

### The release asks to install .NET 10 on another computer

It was a framework-dependent build (section 5). Publish it self-contained with section 6, and check it with section 7.

### `A file is being used by another process` (.deps.json)

The self-contained build was run with `-m`. Run it again without `-m`.

### `vtkNative cannot be built: CMake was not found`

Install the **C++ CMake tools for Windows** component (Visual Studio Installer → Modify → Desktop development with
C++), or pass `-p:VtkNativeCMake=<path of cmake.exe>`. With `dotnet build` you must always pass it (section 10).

### Copy errors with `*Undefined*` in the path

`$(SolutionDir)` was not set because a single project was built with `dotnet`. Build the solution, or pass
`-p:SolutionDir=<repository root>\`.

### `The assemblies are left as IL: crossgen2 ... was not found`

ReadyToRun could not find crossgen2 or the runtime it compiles against. The build still works; the assemblies are only
not precompiled. Build with `-restore`, which downloads crossgen2, or turn it off with `-p:GearheadMechProReadyToRun=false`.

---

## 14. Before you hand a release to someone

* **CalculiX and the base folders.** Check that the release has `Solver\ccx_dynamic.exe` (about 46 MB, not a
  small Git LFS pointer file), `Python\python312.dll`, `Models` and `Tools`. The build copies them from
  `ThirdParty\base` and stops if the LFS files are missing.
* **License.** Gearhead Mech Pro is GPL v3 (see [LICENSE](LICENSE)). If you distribute a build, make the source code
  with your changes available under the GPL v3, for example by pushing it to the public repository. The third-party
  license texts are already copied into the release by the build.
* **Version.** `GearheadMechPro.com --version` prints the version the release was built with. Name the zip after it,
  for example `GearheadMechPro-3.1.0.0-win-x64.zip`.



## Build Sequence

# 1. Empty the Release folder
$release = "GearheadMechPro\bin\x64\Release"
if (Test-Path $release) { Get-ChildItem $release -Force | Remove-Item -Recurse -Force }

# 2. Build self-contained (6–10 min; do NOT add -m)
& $msbuild GearheadMechPro.sln -restore -p:Configuration=Release -p:Platform=x64 -p:RuntimeIdentifier=win-x64 -p:SelfContained=true

# 3. Copy to a publish folder and zip
$publish = "$release\publish"
$folder  = "$publish\win-x64"
$zip     = "$publish\GearheadMechPro-win-x64.zip"
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
$exclude = Join-Path (Resolve-Path $release).Path "publish"
robocopy $release $folder /E /XD $exclude /NJH /NJS /NDL /NFL /NP | Out-Null
foreach ($culture in "cs", "ko", "pl", "pt-BR", "zh-Hans", "zh-Hant") {
    if (Test-Path "$folder\$culture") {
        robocopy "$folder\$culture" "$folder\lib\$culture" /E /MOVE /NJH /NJS /NDL /NFL /NP | Out-Null
    }
}
if (Test-Path "$folder\createdump.exe") { Move-Item "$folder\createdump.exe" "$folder\lib\createdump.exe" -Force }
Compress-Archive -Path "$folder\*" -DestinationPath $zip -Force
