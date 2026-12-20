# Gearhead Pro Max

**Gearhead Pro Max** is a graphical pre- and post-processor for the free [CalculiX](http://www.calculix.de/) finite
element solver on Windows. It is a rebranded and rethemed build of
[PrePoMax](https://github.com/PrePoMax/PrePoMax) by Matej Borovinšek. **Every PrePoMax feature is still in it**:
CAD import, geometry repair, meshing (Netgen, Gmsh, Mmg, QuadWild), materials, steps, loads, contact, CalculiX
analyses, results, the Python API and the automation (MCP) server.

On top of PrePoMax it adds:

| | |
|---|---|
| **New name** | *Gearhead Pro Max* in the title bar, the splash screen, the dialogs and messages, the file version info, the Python and MCP help texts, and two new launchers, `GearheadProMax.exe` and `GearheadProMax.com`. |
| **New colors** | A gunmetal and signal orange interface: dark menu bar and status bar, light steel tool bars, orange hover and selection, a steel gradient behind the 3D view, new default part colors and highlight colors, a new application icon and splash header. |
| **New file type** | `.ghpm`, the **Gearhead Pro Max model**: the native model file. It uses the same container as PrePoMax `.pmx` files, so the two formats are interchangeable both ways. |

---

## Contents

1. [Quick start](#quick-start)
2. [The .ghpm file type](#the-ghpm-file-type)
3. [The Gearhead color theme](#the-gearhead-color-theme)
4. [Features](#features)
5. [Prerequisites](#prerequisites)
6. [Building in Visual Studio](#building-in-visual-studio)
7. [Building from the command line](#building-from-the-command-line)
8. [vtkNative and the VTK SDK](#vtknative-and-the-vtk-sdk)
9. [Running and setting up CalculiX](#running-and-setting-up-calculix)
10. [Command line and batch mode](#command-line-and-batch-mode)
11. [Python API and automation server](#python-api-and-automation-server)
12. [Registering the file types in Windows](#registering-the-file-types-in-windows)
13. [Repository layout](#repository-layout)
14. [What changed compared with PrePoMax](#what-changed-compared-with-prepomax)
15. [Compatibility notes](#compatibility-notes)
16. [License and credits](#license-and-credits)

---

## Quick start

1. Install **Visual Studio 2026** with the *.NET desktop development* and *Desktop development with C++* workloads.
   The second one must include *C++ CMake tools for Windows*.
2. Open `PrePoMax.sln`. Set the platform to **x64** and press **Start**.
3. Copy the `Models`, `Solver`, `Python`, `Tools` and `Help` folders from a released PrePoMax base folder into
   `PrePoMax\bin\x64\<Configuration>`.
4. Start `GearheadProMax.exe`. Set the CalculiX executable in **Tools → Settings → Solver**.
5. Import a STEP or STL file, mesh it, add a material, a step, boundary conditions and loads, then run it.
   Save with **File → Save**: the model is written as a `.ghpm` file.

---

## The .ghpm file type

| Extension | Name | Opened | Saved | Notes |
|---|---|---|---|---|
| **`.ghpm`** | Gearhead Pro Max model | ✔ | ✔ (default) | The native model file |
| `.pmx` | PrePoMax model | ✔ | ✔ | Same format as `.ghpm`, kept for compatibility with PrePoMax |
| `.pmh` | History (journal) | ✔ | ✔ | Shared with PrePoMax; replays the command history |
| `.pmp` | Parameters | import / export | ✔ | Unchanged |

### What a `.ghpm` file contains

A `.ghpm` file is a **PMX2 container**, chunk for chunk the same as a `.pmx` file (see
[`CaeGlobals/Storage/PmxContainer.cs`](CaeGlobals/Storage/PmxContainer.cs)):

```
offset  size       content
0       4          magic "PMX2"
4       int32      container version
8       32 bytes   name and version of the format, e.g. "PrePoMax v3.0.3" (ASCII, zero padded)
40      int64      offset of the chunk table
48      int32      length of the chunk table
52      uint32     CRC-32 of the chunk table
56      8 bytes    reserved
64      ...        chunks: the document (model, command history, settings of the view), the mesh, the results
                   - each compressed with Zstandard on its own and guarded by its own CRC-32
```

The extension identifies the product. The header and chunks keep the PrePoMax format on purpose. As a result:

* Gearhead Pro Max opens `.ghpm` and `.pmx` files, and saves to either one.
* Renaming a `.ghpm` file to `.pmx` lets PrePoMax of the same version open it, with no conversion.
* A damaged chunk is reported by name, and the other chunks still load, as in PrePoMax.
* Older `.pmx` files, including the formats before the container and the binary formatter files read through
  `PrePoMax.LegacyImport`, open as before.

### How the application uses it

* **File → Open** lists *Gearhead Pro Max model (\*.ghpm)*, *PrePoMax model (\*.pmx)* and *Gearhead Pro Max history
  (\*.pmh)*, plus the result files (`.frd`, `.odb`, `.foam`, and `.dat` when the debugger is attached).
* **File → Save As** offers `.ghpm` first. A model opened from a `.pmx` file is offered as `.pmx`, so a PrePoMax
  file is not silently turned into another type. An imported model (`.step`, `.inp`, …) is offered with its source
  name and the `.ghpm` extension. If a name is typed without a model extension, the extension of the selected
  type is added.
* **File → Save** writes back to the opened file, whether it is `.ghpm` or `.pmx`.
* **Open Recent**, *Open last file*, recovery, *Use model file folder as work directory*, regeneration (`-r`),
  `--save`, `pmx.open` and `pmx.save` in Python, and the MCP server all accept both extensions.

All checks of the form "is this a model file" go through one class,
[`CaeGlobals/Storage/ModelFileFormat.cs`](CaeGlobals/Storage/ModelFileFormat.cs):

```csharp
ModelFileFormat.NativeExtension            // ".ghpm"
ModelFileFormat.LegacyExtension            // ".pmx"
ModelFileFormat.HistoryExtension           // ".pmh"
ModelFileFormat.IsModelFile(fileName)      // .ghpm or .pmx
ModelFileFormat.IsModelOrHistoryExtension(ext)
ModelFileFormat.SaveFilter                 // "Gearhead Pro Max model (*.ghpm)|*.ghpm|PrePoMax model (*.pmx)|*.pmx"
```

To add another model extension, edit this class only.

---

## The Gearhead color theme

The theme lives in [`UserControls/Theme/GearheadTheme.cs`](UserControls/Theme/GearheadTheme.cs). `Program.Main`
calls `GearheadTheme.Install()`, which sets a `ToolStripProfessionalRenderer` with the Gearhead color table for the
UI thread. That renderer paints every menu, tool bar, status bar and context menu. `FrmMain` calls
`GearheadTheme.Apply(this)` to color its strips and splitters.

| Role | Color | Hex |
|---|---|---|
| Frame: menu bar, status bar | Gunmetal | `#1E2833` |
| Frame hover | Gunmetal light | `#303E4D` |
| Text on the frame | Frost | `#F0F3F6` |
| Accent: selection, borders, frame line | Signal orange | `#F28C28` |
| Accent border | Burnt orange | `#D16D12` |
| Hover on light surfaces | Orange tint | `#FDE7CF` |
| Pressed / checked | Orange pressed | `#F9C48C` |
| Tool bars | Steel light → steel | `#EEF1F4` → `#DCE2E8` |
| Drop-downs and panels | Panel | `#F4F6F8` |
| Splitters | Splitter | `#C8D0D8` |
| 3D view background (gradient) | Steel blue → near white | `#C4CFDA` → `#F3F5F7` |
| 3D view background (solid) | Steel white | `#ECEFF2` |

Model colors (**Tools → Settings → Colors**):

* **Default palette**: light steel `#B9C6D2`, brass `#E3C27A`, oxide green `#9DBFA8`, aluminium `#D6D9DC`,
  copper `#E0A47C`, cobalt `#8FAFD6`, sand `#E8DCC2`, signal orange `#F2A65A`, slate `#A7B4C2`, bronze `#C9A27E`.
  All the other palettes (Expevo, Minou, Reading, Alger, Heatmap 0, Pantone 23, Lincoln, Seafarer, Paloma, Ploen,
  Gaby, Custom) are unchanged.
* **Primary highlight** (selection) `#F28C28`, **secondary highlight** `#00A8C6`, **mouse highlight** `#FFCD40`.

The new colors are the defaults. A `settings.json` written before keeps the colors stored in it. To switch to
the new colors, use **Tools → Settings → Reset all**, or reset the *Graphics* and *Colors* pages.

The theme only changes how controls are painted. An item colored on purpose, such as a warning in the status bar,
keeps its own color.

---

## Features

None of the features below were removed or changed. They are the PrePoMax feature set, listed so this README
stands on its own.

**Geometry**
* Import STEP, IGES, BREP, STL, UNV, Netgen `.vol`, Abaqus/CalculiX `.inp`, Mmg `.mesh`, Wavefront `.obj` (debug)
  and parameter files `.pmp`.
* Transform (translate, rotate, mirror, scale), hide, show, color and transparency per part. Compound parts,
  grouped cells, fused bodies and sub-parts.
* Repair, defeature, split solids, faces and periodic faces, offset and delete faces, fuse faces, convert
  shell ↔ solid, flip normals.
* STL tools: find model edges by angle, smooth, crop with a cylinder or a cube.

**Meshing**
* Netgen (tetrahedral), Gmsh (transfinite, sweep, revolve, extrude, quad dominant), Mmg (remeshing) and QuadWild
  (quad meshing), driven by mesh setup items with edge mesh preview.
* Boundary layers, remeshing, shell thickening, element order change, mesh split by surface, node merge and
  renumbering, element quality.

**Model**
* Node sets, element sets, surfaces, reference points, coordinate systems.
* Materials, including hyperelastic, with a material library and `.inp` import and export. Solid, shell, beam
  and composite sections. Material orientations.
* Constraints, contact pairs, surface interactions and automatic contact search. Distributions, amplitudes and
  initial conditions.
* Steps (static, frequency, complex frequency, buckling, dynamic, modal dynamics, steady-state dynamics, heat
  transfer, coupled and uncoupled temperature-displacement, slip wear, boundary displacement) with history and
  field outputs, boundary
  conditions, loads and defined fields, all with preview and propagation.
* Parameters and equations. Editing of CalculiX keywords.

**Analysis and results**
* Run, check, monitor and kill CalculiX analyses.
* Read `.frd`, `.dat`, `.odb` (converted to `.frd`) and OpenFOAM `.foam` results.
* Deformed and undeformed views, color contours, vector plots, section, exploded and follower views,
  annotations, XY plots, result transformations, appended results, and export of field and history outputs.
* Capture of the viewport and export of deformed parts.

**Workflow**
* Full command history with undo/redo, history editing, regeneration (also with remeshing or other files) and
  recovery after a crash.
* Python script editor, Python session journals, a documented Python API (`pmx`), batch runs with JSON reports.
* Automation server and MCP endpoint for AI assistants (see [AgentSkill/prepomax/SKILL.md](AgentSkill/prepomax/SKILL.md)).
* Bidirectional mesh converter, `.odb` → `.frd` converter, Advisor.

---

## Prerequisites

* **Visual Studio 2026 Community** (or higher), from https://www.visualstudio.com/downloads/, with these
  workloads:
  * ".NET desktop development"
  * "Desktop development with C++", including its component "C++ CMake tools for Windows" (the CMake that builds
    `vtkNative`)
* The **.NET 10 SDK**, which Visual Studio 2026 installs with ".NET desktop development". Running the build needs
  the **.NET 10 Windows Desktop runtime (x64)**.
* Windows 10 or 11, x64, with OpenGL 3.2 or newer.

---

## Building in Visual Studio

1. Download or clone this repository and extract it, for example to `C:\Dev\GearheadProMax`.
2. Open the solution **`PrePoMax.sln`**. The solution and project names stay those of PrePoMax; see
   [Compatibility notes](#compatibility-notes).
3. Main menu **Build → Configuration Manager**: select **x64** as the *Active solution platform*.
4. Press **Start**. The first build downloads the VTK SDK (see below), builds `vtkNative`, builds every project
   and starts the application.

The output folder is `PrePoMax\bin\x64\<Configuration>`:

```
GearheadProMax.exe        Gearhead Pro Max (window application)          ← start this
GearheadProMax.com        Gearhead Pro Max (console host for batch runs)
PrePoMax.exe / .com       the same hosts under the PrePoMax names, for existing scripts
Register-GearheadFileTypes.ps1
lib\                      PrePoMax.dll and every other assembly, VTK, Gmsh, HiGHS
Meshers\                  Netgen, Mmg, QuadWild
Help\                     Python API help and the agent skill
LICENSE
```

`GearheadProMax.exe` and `GearheadProMax.com` are copies of the two apphosts made by the post-build step. Each
starts `lib\PrePoMax.dll` exactly as `PrePoMax.exe` and `PrePoMax.com` do, and carries the Gearhead icon.

---

## Building from the command line

The projects are SDK-style projects targeting .NET 10 (`net10.0-windows`), with their NuGet packages as
`PackageReference` items. Visual Studio restores the packages by itself. On the command line, `-restore` does it:
once after a clone or a package change, and harmlessly on every build. Use the MSBuild of Visual Studio, not
`dotnet build`:

```
"C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" PrePoMax.sln -restore -p:Configuration=Debug -p:Platform=x64 -m
```

Every build and publish command, including a self-contained release that runs without .NET installed and working
in VS Code, is in [BUILD_AND_PUBLISH.md](BUILD_AND_PUBLISH.md).

Use `-p:Configuration=Release` for a release build. A Release build also compiles the assemblies ahead of time
(ReadyToRun; turn it off with `-p:PrePoMaxReadyToRun=false`). Settings shared by all projects are in
[Directory.Build.props](Directory.Build.props).

After every build, `PmxTool schema --check` compares the stored schema with
[Schema_Snapshot.txt](Schema_Snapshot.txt). Gearhead Pro Max adds no stored type or field, so the snapshot is
unchanged and `.ghpm`/`.pmx` files stay compatible.

Compiling produces a working meshing setup on its own. The Netgen, Mmg, Gmsh, HiGHS and QuadWild binaries are
vendored in [ThirdParty/](ThirdParty/). The build copies them into `Meshers\…` and `lib`, together with the
license texts from [Licenses/](Licenses/).

---

## vtkNative and the VTK SDK

The 3D view is `vtkNative`, a C++ library on VTK 9.7.1 (folder [vtkNative/](vtkNative/)). `vtkControl` reaches it
through a C API, and building `vtkControl` builds it with CMake.

* VTK comes as a prebuilt SDK (VTK 9.7.1, shared, x64, Release, patched). The first build downloads it, about
  60 MB, from the GitHub release named by `VtkNativeSdkUrl` in `vtkControl/vtkControl.csproj`. It is unpacked into
  `vtkNative\sdk`, which git ignores.
* The build writes `vtkNative.dll` and the VTK DLLs to `vtkNative\build\runtime`. The post-build step of the main
  project copies them, with the VTK license texts, into `lib`.
* `VtkNativeCMake` is the path of `cmake.exe` (default: the one installed with Visual Studio). `VtkNativeVtkDir`
  points at a local VTK build instead of the SDK. Both can be set as environment variables.

### Building VTK and publishing a new SDK

This is only needed to change the VTK version or its patches.

1. Download the VTK 9.7.1 sources from https://vtk.org/download/ and apply
   [vtkNative/patches/vtk-9.7.1-ssao-background.patch](vtkNative/patches/vtk-9.7.1-ssao-background.patch).
2. Configure and build VTK shared, x64, Release, with the module groups StandAlone, Rendering and Imaging and
   without FFMPEG:
   ```
   cmake -S <vtk source> -B <vtk build> -A x64 -DBUILD_SHARED_LIBS=ON -DVTK_GROUP_ENABLE_Rendering=YES -DVTK_GROUP_ENABLE_StandAlone=YES -DVTK_GROUP_ENABLE_Imaging=YES -DVTK_MODULE_ENABLE_VTK_IOFFMPEG=NO
   cmake --build <vtk build> --config Release
   ```
3. Pack it with `vtkNative\Package-VtkSdk.ps1 -VtkBuildDir <vtk build> -OutputDir <folder> -SdkName <name>`.
   Upload the zip as the asset of a new GitHub release. Set `VtkNativeSdkName` and `VtkNativeSdkUrl` in
   `vtkControl/vtkControl.csproj` to the new name and release.

---

## Running and setting up CalculiX

Copy the rest of the base folder (`Models`, `Solver`, `Python`, `Tools`, `Help`) from the latest released
PrePoMax base folder (https://prepomax.fs.um.si/) into the output folder. Then, in
**Tools → Settings → Solver**, set:

* the **work directory**, or *Use model file folder as work directory* = Yes, and
* the **CalculiX executable** (for example `Solver\ccx_dynamic.exe`).

The application must have write access to its own folder, where it keeps `settings.json` and the recovery files.
Do not run it from `C:\Program Files`.

---

## Command line and batch mode

Both launchers take the PrePoMax switches. Use the `.com` host from a shell: it waits for the run to finish and
returns the exit code.

```bat
:: open a model
GearheadProMax.exe -f bracket.ghpm

:: run a script without a window and save the result as a Gearhead model
GearheadProMax.com -f bracket.step -u MM_TON_S_C --script build.py --save bracket.ghpm -g No -x Yes -w C:\work --report run.json

:: regenerate a model with new parameters and overwrite it
GearheadProMax.com -r bracket.ghpm -p "t=2.5; F=1200" -o Yes -w C:\work
```

`GearheadProMax.com --help` lists every switch. A single argument that is an existing file opens it, which is how
a double click on a `.ghpm` file starts the application.

---

## Python API and automation server

* **View → Python Script Editor** runs scripts against the open model. The root object is `pmx`. Its class keeps
  the name `PrePoMaxAPI`, so existing scripts run unchanged.
  ```python
  pmx.import_file("bracket.step")
  # ... mesh, materials, steps ...
  pmx.save("bracket.ghpm")      # or "bracket.pmx"
  pmx.open("other.pmx")
  ```
* **File → Export → Python session journal** writes what you did by hand as a script.
* **Tools → Automation Server** starts a local JSON-RPC/MCP endpoint that an AI assistant can drive. The agent
  skill is in [AgentSkill/prepomax/SKILL.md](AgentSkill/prepomax/SKILL.md). The API is described in
  [Python_API_Overview.md](Python_API_Overview.md), and the tests are in `APIs/Python/Test_Scripts`.

---

## Registering the file types in Windows

The build copies `Register-GearheadFileTypes.ps1` (from [Tools/](Tools/)) next to `GearheadProMax.exe`. It writes
only to `HKEY_CURRENT_USER\Software\Classes`, so it needs no administrator rights.

```powershell
# .ghpm opens in Gearhead Pro Max; .pmx and .pmh get it in "Open with"
powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1

# also make Gearhead Pro Max the default program for .pmx files
powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1 -IncludePmx

# undo everything the script registered
powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1 -Unregister
```

It registers these ProgIDs: `GearheadProMax.Model` (`.ghpm`), `GearheadProMax.PrePoMaxModel` (`.pmx`) and
`GearheadProMax.History` (`.pmh`). All three use the Gearhead icon from `GearheadProMax.exe` and open with
`"GearheadProMax.exe" "%1"`.

---

## Repository layout

| Folder | Contents |
|---|---|
| `PrePoMax/` | The application: main form, dialogs, commands, controller, settings, Python engine, RPC/MCP server |
| `UserControls/` | Shared WinForms controls; **`Theme/GearheadTheme.cs`** is the Gearhead color theme |
| `CaeGlobals/` | Shared tools, storage (PMX2 container, journal); **`Storage/ModelFileFormat.cs`** is the file types |
| `CaeMesh/`, `CaeModel/`, `CaeResults/`, `CaeJob/` | Geometry and meshing, FE model and CalculiX input, results, analysis jobs |
| `APIs/` | Python API and its tests |
| `vtkControl/`, `vtkNative/` | 3D view (C# wrapper and the native VTK library) |
| `GmshCommon/`, `GmshCaller/` | Gmsh meshing |
| `STL/`, `3MF/` | STL and 3MF readers and writers |
| `PmxTool/` | Storage schema check and file dump tool (works on `.ghpm` and `.pmx`) |
| `PrePoMax.LegacyImport/` | Reader of files written by old versions with the binary formatter |
| `AgentSkill/` | Skill for AI assistants using the MCP endpoint |
| `Tools/` | `Register-GearheadFileTypes.ps1` |
| `ThirdParty/`, `Licenses/` | Vendored mesher binaries and their licenses |

---

## What changed compared with PrePoMax

| Area | Files | Change |
|---|---|---|
| Name | `PrePoMax/Globals.cs` | `ProductName` = "Gearhead Pro Max". `ProgramName` (title, splash, outputs) = "Gearhead Pro Max v3.0.3". New `FileProgramName` = "PrePoMax v3.0.3" is written into file headers. |
| Name | about 45 source files | User-facing strings (dialogs, messages, settings descriptions, Python/MCP help, thread names) say Gearhead Pro Max |
| Name | `PrePoMax/Properties/AssemblyInfo.cs`, `FrmMain.Designer.cs`, `FrmSplash*` | Title, product and description of the executable. Window title, splash title (white on gunmetal) and "Based on PrePoMax" link. |
| Name | `PrePoMax/PrePoMax.csproj` | Post-build makes `GearheadProMax.exe`/`.com` and copies the registration script |
| Colors | `UserControls/Theme/GearheadTheme.cs` (new), `Program.cs`, `FrmMain.cs` | Gunmetal/orange renderer for all strips and themed splitters |
| Colors | `Settings/GraphicsSettings.cs`, `Settings/ColorSettings.cs` | Steel viewport gradient, new default part palette, orange/cyan/amber highlights |
| Colors | `main.ico`, `main_beta.ico`, `frmMain.resx`, `FrmSplash.resx`, `Resources/Splash_0*.png` | New gear-and-mesh icon, recolored splash header |
| File type | `CaeGlobals/Storage/ModelFileFormat.cs` (new) | `.ghpm` definition and every model-extension check |
| File type | `Controller.cs`, `FrmMain.cs`, `SettingsContainer.cs`, `CommandsCollection.cs`, `COpenFile.cs`, `FrmEditCommands.cs`, `DocumentService.cs` | Open, save, save as, filters, recent files, recovery, work folder, regeneration, Python accept `.ghpm` |
| Docs | `README.md`, `Python_API_Overview.md`, `AgentSkill/prepomax/SKILL.md`, help texts | Gearhead Pro Max name and the `.ghpm` type |

**Not changed**, on purpose:

* Namespaces, class names, assembly names (`PrePoMax.dll`), the solution and project files, and the `PmxType`/`PmxKey`
  storage attributes. Stored type names and the schema snapshot depend on them. Renaming them would break every
  existing model file and history.
* Internal identifiers that other programs rely on: `%LOCALAPPDATA%\PrePoMax\sessions` (automation session
  discovery), `%TEMP%\PrePoMax` (screenshots and history exports), the `PrePoMax.Cancel.<pid>` event, the history
  mutex, the clipboard format, the MCP tool names and the `prepomax` agent skill name.
* `PrePoMax.exe` and `PrePoMax.com` are still produced next to the new launchers, so existing batch scripts and the
  Python test runner keep working.

---

## Compatibility notes

* **Files:** `.ghpm` and `.pmx` files are byte-compatible. The header of a saved file names the format as
  `PrePoMax v<version>`, as PrePoMax writes it. PrePoMax reads the file version from that name, so PrePoMax and
  Gearhead Pro Max of the same version open each other's files without a version warning. Opening a file of
  another version shows the usual warning, and saving over an older file keeps a versioned backup
  (`model_v2.4.0.ghpm`), as in PrePoMax.
* **Settings:** `settings.json` keeps its format. Old settings load, and their stored colors win over the new
  defaults until you reset them.
* **Scripts:** Python scripts, session journals, `.pmh` histories and MCP clients written for PrePoMax work
  unchanged.
* **Not built here:** this fork was prepared without a Windows build machine. After pulling it, do one full build
  with the command in [Building from the command line](#building-from-the-command-line) and run
  `APIs/Python/Test_Scripts/Run_Tests.py` before you ship it.

---

## License and credits

Gearhead Pro Max is a modified version of **PrePoMax**, Copyright © 2016–2026 Matej Borovinšek and
contributors (https://github.com/PrePoMax/PrePoMax). It is licensed under the **GNU General Public License v3**.
See [LICENSE](LICENSE). The copyright notices in the source files are kept. If you distribute a build, you must
also make the source code, with these modifications, available under the GPL v3.

It ships third-party binaries that are not built from this repository: Gmsh (GPL-2.0-or-later, with an exception),
Mmg (LGPL-3.0-or-later), HiGHS (MIT), QuadWild-BiMDF (GPL-3.0) and NetGenMesher (LGPL-2.1,
https://github.com/PrePoMax/NetgenMesher). NetGenMesher in turn links Netgen, OpenCASCADE and pthreads-win32 (all
LGPL-2.1). Their license texts live in [Licenses/](Licenses/), and the build copies them next to the binaries they
cover. The 3D view ships VTK 9.7.1 (BSD-3-Clause) and the libraries bundled in it. Their license texts are copied
into `lib\vtk-licenses`.

PrePoMax is supported by its sponsors and technology contributors, who are listed on its splash screen (KIMM,
SmartDO, Capgemini NL). CalculiX is © Guido Dhondt and Klaus Wittig.
