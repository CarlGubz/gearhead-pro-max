# Gearhead Mech Pro

**Gearhead Mech Pro** is a graphical pre- and post-processor for the free [CalculiX](http://www.calculix.de/) finite
element solver on Windows: CAD import, geometry repair, meshing (Netgen, Gmsh, Mmg, QuadWild), materials, steps,
loads, contact, CalculiX analyses, results, the Python API and the automation (MCP) server.

**In plain words:** you give it the 3D drawing of a part, tell it what the part is made of, how it is held and what
pushes on it, and it shows you in color how the part bends and where it is stressed the most, before anything is built.

Current version: **1.1.0** (December 2026). New here? Start with [How it works, in pictures](#how-it-works-in-pictures).

| | |
|---|---|
| **Name** | *Gearhead Mech Pro* (formerly *Gearhead Pro Max*) everywhere: the title bar, the sign-in window, the About screen, the dialogs and messages, the file version info, the Python and MCP help texts, the launchers `GearheadMechPro.exe` and `GearheadMechPro.com`, and the solution, projects, namespaces and assemblies. See [Renamed identifiers](#renamed-identifiers). |
| **Ribbon and colors** | A ribbon in place of the menu bar - header bar, workspace box, tabs and groups of large buttons - light by default, with a dark mode one click away, and a teal accent. A steel gradient behind the 3D view, new default part colors and highlight colors, a new application icon and splash header. |
| **Sign in** | One modern modal, with *Sign in* and *Create account* tabs, replaces the startup splash. The application loads behind it, and *Keep me signed in* makes later starts as quick as the splash was. The signed-in account is shown in the ribbon header, with **Sign Out**. Accounts live in **Supabase**, and sign-in falls back to this computer when Supabase cannot be reached. See [Signing in](#signing-in). |
| **File type** | `.ghp`, the **Gearhead Mech Pro model**: the native model file. `.ghpm` files (Gearhead Pro Max models) and `.pmx` files (PrePoMax models) use the same container, so all three are interchangeable both ways. |

---

## Contents

* [How it works, in pictures](#how-it-works-in-pictures)
* [What is new](#what-is-new)

1. [Quick start](#quick-start)
2. [Signing in](#signing-in)
3. [The .ghp file type](#the-ghp-file-type)
4. [The Gearhead color theme](#the-gearhead-color-theme)
5. [Features](#features)
6. [Prerequisites](#prerequisites)
7. [Building in Visual Studio](#building-in-visual-studio)
8. [Building from the command line](#building-from-the-command-line)
9. [vtkNative and the VTK SDK](#vtknative-and-the-vtk-sdk)
10. [Running and setting up CalculiX](#running-and-setting-up-calculix)
11. [Command line and batch mode](#command-line-and-batch-mode)
12. [Python API and automation server](#python-api-and-automation-server)
13. [Registering the file types in Windows](#registering-the-file-types-in-windows)
14. [Repository layout](#repository-layout)
15. [Renamed identifiers](#renamed-identifiers)
16. [Compatibility notes](#compatibility-notes)
17. [Testing](#testing)
18. [License and credits](#license-and-credits)

---

## How it works, in pictures

This part needs no technical background.

### From a drawing to an answer

The three boxes are the three **workspaces** of the application. You move through them from left to right.

```mermaid
flowchart LR
    subgraph G["Workspace 1: Geometry"]
        direction TB
        A["<b>1. Bring in the part</b><br/>open a 3D drawing (CAD file)"] --> B["<b>2. Tidy it up</b><br/>repair gaps, remove tiny details"]
    end
    subgraph M["Workspace 2: FE Model"]
        direction TB
        C["<b>3. Cut it into small pieces</b><br/>this is called the mesh"] --> D["<b>4. Describe real life</b><br/>material, how it is held,<br/>what pushes on it"] --> E["<b>5. Press Run</b><br/>the solver does the math"]
    end
    subgraph R["Workspace 3: Results"]
        direction TB
        F["<b>6. Look at the answer</b><br/>colors show how far it moves<br/>and where it is stressed most"] --> H["<b>Not good enough?</b><br/>change the part<br/>and run it again"]
    end
    G --> M --> R
    classDef step fill:#D6EEF2,stroke:#2C8F98,color:#1C2229
    classDef ask fill:#FFF1D6,stroke:#C98A1B,color:#1C2229
    classDef good fill:#DDF2E0,stroke:#3E8E4E,color:#1C2229
    classDef stop fill:#FBE0DD,stroke:#B9483B,color:#1C2229
    class A,B,C,D,E step
    class F good
    class H ask
```

| Word you will see | What it means |
|---|---|
| **Geometry** | The shape of the part, from a CAD program |
| **Mesh** | The same shape cut into thousands of small, simple pieces the computer can calculate |
| **Boundary condition (BC)** | How the part is held, for example "bolted down here" |
| **Load** | What acts on the part, for example a force, a pressure or gravity |
| **Step** | One situation to calculate, for example "the hook is loaded" |
| **Solver (CalculiX)** | The program that does the math. It comes with Gearhead Mech Pro |
| **Results** | The answer: movement, stress, temperature and more, as colors, charts and numbers |

### The main window

```
┌───────────────────────────────────────────────────────────────────────────────────┐
│ logo  File  Save Undo Redo  ☾ dark/light │ document name        (JE) Jane Engineer│  header bar
├──────────────┬────────────────────────────────────────────────────────────────────┤
│ WORKSPACE ▾  │ Edit  View  Geometry  Mesh  Model  Property ...  Results  Tools    │  ribbon: every command
│ Geometry     │ [large buttons of the selected tab]                                │
├──────────────┴────────────────────────────────────────────────────────────────────┤
│ result controls ...                                      Color by ▾    Symbols ▾  │  tool bars
├──────────────┬────────────────────────────────────────────────────────────────┬───┤
│ Model tree   │                                                                │ v │
│ everything   │                  3D view of your part                          │ i │  floating view bar:
│ in the model │                                                                │ e │  zoom, front, top, ...
│              │                                                                │ w │
│              ├────────────────────────────────────────────────────────────────┴───┤
│              │ Output: messages from the mesher and the solver                    │
├──────────────┴────────────────────────────────────────────────────────────────────┤
│ Status, progress and unit system                                                  │  status bar
└───────────────────────────────────────────────────────────────────────────────────┘
```

### Signing in

```mermaid
flowchart TD
    S(["Start Gearhead Mech Pro"]) --> K{"Kept signed in<br/>last time?"}
    K -- "Yes" --> W["<b>Welcome back</b><br/>nothing to type"]
    K -- "No" --> F["<b>Sign in</b><br/>or create an account"]
    F --> N{"Online account<br/>service reached?"}
    N -- "Yes, and it accepts" --> O(["Your workspace opens"])
    N -- "Yes, but it refuses" --> X["A message tells you why,<br/>for example a wrong password"]
    N -- "No internet, or<br/>not set up yet" --> L{"Matches the copy<br/>on this computer?"}
    L -- "Yes, or a new account" --> O
    L -- "No" --> X
    X --> F
    W --> O
    classDef step fill:#D6EEF2,stroke:#2C8F98,color:#1C2229
    classDef ask fill:#FFF1D6,stroke:#C98A1B,color:#1C2229
    classDef good fill:#DDF2E0,stroke:#3E8E4E,color:#1C2229
    classDef stop fill:#FBE0DD,stroke:#B9483B,color:#1C2229
    class F,W step
    class K,N,L ask
    class S,O good
    class X stop
```

Closing the sign-in window without signing in closes the application. The details are in [Signing in](#signing-in).

### What goes in and what comes out

```mermaid
flowchart LR
    I1["<b>3D drawings</b><br/>STEP, IGES, BREP, STL"] --> APP
    I2["<b>Ready-made meshes</b><br/>INP, UNV, VOL"] --> APP
    I3["<b>Saved models</b><br/>.ghp, .ghpm, .pmx"] --> APP
    I4["<b>Finished results</b><br/>FRD, ODB, OpenFOAM"] --> APP
    APP(["Gearhead Mech Pro"])
    APP --> O1["<b>Your saved model</b><br/>.ghp"]
    APP --> O2["<b>Pictures, charts and tables</b><br/>for a report"]
    APP --> O3["<b>Exports</b><br/>geometry, mesh, solver input"]
    classDef step fill:#D6EEF2,stroke:#2C8F98,color:#1C2229
    classDef ask fill:#FFF1D6,stroke:#C98A1B,color:#1C2229
    classDef good fill:#DDF2E0,stroke:#3E8E4E,color:#1C2229
    classDef stop fill:#FBE0DD,stroke:#B9483B,color:#1C2229
    class I1,I2,I3,I4 step
    class APP ask
    class O1,O2,O3 good
```

---

## What is new

Changes made between December 20 and December 22, 2026.

| Date | What changed | What it means for you |
|---|---|---|
| **Dec 22** | **Sign-in window** with *Sign in* and *Create account* tabs, *Keep me signed in* and **Sign Out** | Each person opens the application with their own account. See [Signing in](#signing-in). |
| **Dec 22** | **Online accounts (Supabase)**, with a copy on the computer | Ready to use once the project address and key are filled in. Until then, accounts stay on the computer. |
| **Dec 22** | New **workspace card** | Choosing Geometry, FE Model or Results now shows what each one is for. |
| **Dec 22** | New **About window** (Help → About) | Version, sponsors, contributors and license in the same look as the sign-in window. |
| **Dec 22** | **One-command release**: [`build-release.ps1`](build-release.ps1) | Builds the application and packs it as a zip. See [Making a release](#making-a-release). |
| **Dec 22** (3.1.4) | *Color by* and *Symbols* moved to the row of the result controls | They get a row of their own when the window is narrow. |
| **Dec 22** (3.1.3) | The CalculiX solver that ships with the application is **found by itself**; the header bar is light in the light mode | Nothing to set up before the first analysis. |
| **Dec 22** (3.1.1) | Meshing with Gmsh goes on when Windows or a virus scanner blocks `GmshCaller.exe`; the view buttons **float** over the 3D view | Fewer "Access is denied" stops on downloaded releases. |
| **Dec 21** | **Import fixed** on new installations; log files locked by OneDrive or Dropbox no longer stop a run | A default work folder is used until you choose one. |
| **Dec 21** | CalculiX, Python, sample models and tools are **included in every build** | A build runs as it is, with no extra downloads. |
| **Dec 21** (3.1.0) | Renamed to **Gearhead Mech Pro**; new ribbon with light and dark modes; new `.ghp` file type | Older `.ghpm` and `.pmx` files still open. See [Renamed identifiers](#renamed-identifiers). |

---

## Quick start

1. Install **Visual Studio 2026** with the *.NET desktop development* and *Desktop development with C++* workloads.
   The second one must include *C++ CMake tools for Windows*.
2. Open `GearheadMechPro.sln`. Set the platform to **x64** and press **Start**.
3. The build copies the `Models`, `Solver` (CalculiX), `Python` and `Tools` folders from
   [ThirdParty/base/](ThirdParty/base/README.md) into `GearheadMechPro\bin\x64\<Configuration>`. They are Git LFS
   files: clone with Git LFS installed, or run `git lfs pull`.
4. Start `GearheadMechPro.exe`. At the first start the sign-in window opens on **Create account**: enter your name,
   email and a password (at least 8 characters, letters and numbers). See [Signing in](#signing-in).
5. Nothing has to be set up for the first analysis: the CalculiX in the `Solver` folder and a default work folder are
   used until you choose others in **Tools → Settings → Solver**.
6. Import a STEP or STL file, mesh it, add a material, a step, boundary conditions and loads, then run it.
   Save with **File → Save**: the model is written as a `.ghp` file.

---

## Signing in

Gearhead Mech Pro opens with a **sign-in window** in place of the old startup splash. It is one modal with two tabs:

| Tab | Fields | Notes |
|---|---|---|
| **Sign in** | Email, Password, *Keep me signed in* | The email of the account used last is filled in. A wrong email and a wrong password give the same message. |
| **Create account** | Full name, Email, Password (with a strength meter), Confirm password, *Keep me signed in* | The email must be unique (case is ignored). The password needs at least 8 characters, with letters and numbers. |

The window has two parts. On the left, a charcoal and teal brand panel shows the product, the splash artwork, what the
application does, the version, and the **progress of the start**. On the right is the white form panel. The password
fields have a show/hide toggle. **Enter** moves to the next field and submits from the last one. **Tab** moves through
the fields. The window can be dragged by its background.

### How the start works

1. The window appears as soon as the application starts, as the splash did, and the main window loads behind it.
   You can type while it loads.
2. The main window stays **disabled** until an account signs in. If you sign in before loading is done, the window
   shows *Preparing your workspace…* and closes once the application is ready.
3. With **Keep me signed in** (checked by default), the next start shows *Welcome back, &lt;name&gt;* and continues by
   itself once the application is ready, just like the old splash. *Use a different account* goes back to the
   sign-in tab.
4. Closing the window (**×** or Alt+F4) without signing in **exits** the application.

After the start, the opening flow is unchanged: the crash recovery question, the file from the command line or
*Open last file*, and the first-run working-directory check all come after sign-in.

### Account and Sign Out

The signed-in account is shown at the **right of the ribbon header**: the initials on a teal disc, then the name.
Clicking it opens a drop-down with the name, the email, the kind of account and **Sign Out**. **File → Sign Out** (just
above Exit) does the same.

Sign Out asks for a confirmation first. It then stops keeping the account signed in and **locks the application** with the sign-in window. The open model
stays open. Sign in again with any account to continue, or close the window to exit. Exit still asks about unsaved
changes.

### Where accounts are kept: Supabase, with a local fallback

User accounts live in **[Supabase](https://supabase.com) Auth**. A copy of each account is kept on the computer, so
sign-in still works when Supabase cannot be reached.

> **Placeholder.** The Supabase project is not set up yet. While the URL and key are placeholders, Supabase counts as
> unreachable, so every account is a local one and the application works exactly as before.

#### Setting up the Supabase project

1. Create a project at supabase.com. In **Authentication → Providers**, keep **Email** enabled. Choose whether
   **Confirm email** is on: if it is, a new account must open the link in its email before its first sign-in.
2. In **Project Settings → API**, copy the **Project URL** and the **anon / publishable key**. Never use the
   `service_role` key: it bypasses every security rule and must not ship in a desktop application.
3. Give the two values to the application in one of these ways (the first one found wins):
   * the environment variables `GEARHEAD_SUPABASE_URL` and `GEARHEAD_SUPABASE_ANON_KEY`;
   * a `supabase.json` file beside `GearheadMechPro.exe`:
     ```json
     { "url": "https://abcd1234.supabase.co", "anonKey": "eyJ...", "timeoutSeconds": 8 }
     ```
   * the constants `PlaceholderUrl` and `PlaceholderAnonKey` in
     [`SupabaseConfig.cs`](GearheadMechPro/Accounts/SupabaseConfig.cs), compiled into the build.

The client calls the Supabase Auth REST API directly (no extra NuGet package). Sign-in is
`POST /auth/v1/token?grant_type=password`, sign-up is `POST /auth/v1/signup` (the full name goes into
`user_metadata.full_name`), and Sign Out is `POST /auth/v1/logout`. Every request sends the anon key in the `apikey`
header and must use `https`.

#### When it falls back to local

The fallback happens only when Supabase **cannot be reached**: it is not configured, there is no network, the request
times out (`timeoutSeconds`, 8 by default), Supabase answers with a 5xx error, or the URL is wrong (404). When
Supabase **answers**, its answer counts, even if it is "no":

| Supabase | Sign in | Create account |
|---|---|---|
| Accepts | Signed in. The account and this password are saved on the computer for offline use. | Created and signed in, and saved on the computer. |
| Wants the email confirmed | Refused: *Confirm your email address first.* | Created. The window switches to *Sign in* and asks you to confirm the email. |
| Refuses (wrong password, email taken, too many attempts) | Refused. The local copy is **not** tried, so an old password can't get round a password changed or an account removed on Supabase. One exception: an account created offline (below). | Refused (for example *An account with this email already exists*). |
| **Cannot be reached** | **Signed in from the local copy**, with the last password Supabase accepted. | **Created on this computer only** (a local account). |

An account created while offline is **local only**. At its first sign-in while Supabase is reachable, it signs in with
its local password and is created on Supabase with the same name, email and password. From then on it is an online
account. If Supabase wants the email confirmed, the account stays local until it is.

The ribbon account drop-down shows which kind of sign-in it was: *Online account*, *Online account – signed in
offline*, or *Local account – this computer only*. The bottom line of the sign-in window says whether online
accounts are configured.

#### The local copy

The local copy is kept for the current Windows user in `%LOCALAPPDATA%\GearheadMechPro\accounts.json`, outside the
application folder, so a copied or zipped application folder never carries it along. Each account there has a
`remoteId`: the Supabase user id, or `null` for an account that exists only on this computer.

* Passwords are never stored. Only a salted **PBKDF2-HMAC-SHA256** hash is kept (600,000 iterations, 16-byte random
  salt, compared in constant time). For an online account it is the hash of the last password Supabase accepted.
* Supabase session tokens (access and refresh) are kept **in memory only** and are never written to disk.
* After **5 failed offline attempts** for an email, offline sign-in for that email is blocked for 30 seconds.
  Supabase applies its own rate limits online.
* *Keep me signed in* stores only the id of the account. A remembered start signs in from the local copy without
  calling Supabase.
* The file is written to a temporary file first and then moved into place. A damaged file is renamed
  `accounts.json.damaged-<time>` and the local accounts start fresh. Online accounts come back at their next online
  sign-in. (Known issue: the sign-in window should say that this happened, but does not yet. See [Testing](#testing).)

#### Not done yet (placeholder)

* Keeping the Supabase session between starts (the refresh token encrypted with Windows DPAPI) and refreshing it
  (`grant_type=refresh_token`). Until then, a remembered start is an offline sign-in.
* Password reset (`POST /auth/v1/recover`) and a *Forgot password?* link. There is no reset for local-only accounts:
  without a server it would let anyone take over an account.
* A `profiles` table with Row Level Security, for data beyond the name.
* Pushing a password changed while offline to Supabase. The password on Supabase always wins.

The sign-in controls who can open the application on a computer. It does not protect the model files themselves, so
it is not a replacement for Windows accounts or file permissions.

### Runs without a person

Nobody is there to sign in during unattended runs, so the sign-in window is never shown for them:

* **Without a window** (`-g No`): scripts, batch runs and hidden sessions of the automation server. Nothing changes.
* **Batch runs with a window** (regeneration with `-r` or `--r0`…`--r3`, or `--script`): they keep the old **splash**.

### The About window

**Help → About** opens a window in the same look as the sign-in window: the product and its version on the left, and on
the right the sponsors (KIMM, SmartDO) and technology contributors (Capgemini NL) as cards that open their web sites,
the copyright and license notice, and a link to the project home page. **Esc** or **Close** closes it. The old splash
screen is only used for batch runs with a window.

### Code

| File | Contents |
|---|---|
| [`GearheadMechPro/Accounts/AccountService.cs`](GearheadMechPro/Accounts/AccountService.cs) | Sign in, sign up and sign out: Supabase first, local when Supabase cannot be reached (the table above) |
| [`GearheadMechPro/Accounts/SupabaseAuthClient.cs`](GearheadMechPro/Accounts/SupabaseAuthClient.cs) | `IRemoteAuthProvider` and its Supabase Auth REST client; turns Supabase's answers into *success*, *confirm email*, *rejected* or *unreachable* |
| [`GearheadMechPro/Accounts/SupabaseConfig.cs`](GearheadMechPro/Accounts/SupabaseConfig.cs) | The project URL, anon key and timeout: placeholders, `supabase.json` or environment variables |
| [`GearheadMechPro/Accounts/LocalAccountStore.cs`](GearheadMechPro/Accounts/LocalAccountStore.cs) | The local copy: storage, validation, hashing, lockout, *Keep me signed in*; `AccountSession.Current` is the signed-in account |
| [`GearheadMechPro/Forms/00_Account/FrmSignIn.cs`](GearheadMechPro/Forms/00_Account/FrmSignIn.cs) | The sign-in window: its views, the startup thread and the hand-over to the main form (`Completion`, `NotifyApplicationReady`) |
| [`GearheadMechPro/Forms/00_Account/AuthControls.cs`](GearheadMechPro/Forms/00_Account/AuthControls.cs) | Its painted controls: text field, button, segmented tabs, check box, avatar, strength meter, brand panel |
| [`GearheadMechPro/Forms/FrmAbout.cs`](GearheadMechPro/Forms/FrmAbout.cs) | The About window |
| [`GearheadMechPro/Forms/FrmMain.cs`](GearheadMechPro/Forms/FrmMain.cs) | `CompleteStartupSignInAsync` (holds the start until sign-in), `SignOut` |
| [`UserControls/Theme/GearheadRibbon.cs`](UserControls/Theme/GearheadRibbon.cs) | The account chip and its drop-down in the header (`GetAccountName`, `SignOutRequested`) |

---

## The .ghp file type

| Extension | Name | Opened | Saved | Notes |
|---|---|---|---|---|
| **`.ghp`** | Gearhead Mech Pro model | ✔ | ✔ (default) | The native model file |
| `.ghpm` | Gearhead Pro Max model | ✔ | ✔ | The native file of the application under its former name; same format as `.ghp` |
| `.pmx` | PrePoMax model | ✔ | ✔ | Same format as `.ghp`, kept for compatibility |
| `.pmh` | History (journal) | ✔ | ✔ | Replays the command history |
| `.pmp` | Parameters | import / export | ✔ | Unchanged |

### What a `.ghp` file contains

A `.ghp` file is a **PMX2 container**, chunk for chunk the same as a `.ghpm` or a `.pmx` file (see
[`CaeGlobals/Storage/PmxContainer.cs`](CaeGlobals/Storage/PmxContainer.cs)):

```
offset  size       content
0       4          magic "PMX2"
4       int32      container version
8       32 bytes   name and version of the format, "PrePoMax v3.0.3" (ASCII, zero padded; see below)
40      int64      offset of the chunk table
48      int32      length of the chunk table
52      uint32     CRC-32 of the chunk table
56      8 bytes    reserved
64      ...        chunks: the document (model, command history, settings of the view), the mesh, the results
                   - each compressed with Zstandard on its own and guarded by its own CRC-32
```

The extension identifies the product. The header keeps the name the format was introduced under
(`Globals.FileFormatProgramName`): the version of a file is read as the second word of that name, and keeping it
keeps the files interchangeable with other programs that read the format. As a result:

* Gearhead Mech Pro opens `.ghp`, `.ghpm` and `.pmx` files, and saves to any of them.
* Renaming a file between `.ghp`, `.ghpm` and `.pmx` needs no conversion: Gearhead Pro Max opens a `.ghp` file renamed
  to `.ghpm`, and PrePoMax opens one renamed to `.pmx`, as long as the file version is one they know.
* A damaged chunk is reported by name, and the other chunks still load.
* Older `.pmx` files, including the formats before the container and the binary formatter files read through
  `GearheadMechPro.LegacyImport`, open as before.

### Moving from .ghpm to .ghp

Nothing has to be converted. `.ghpm` files saved by Gearhead Pro Max open as they are. **File → Save** writes an
opened `.ghpm` file back in place, still as `.ghpm`. **File → Save As** offers the same name with the `.ghp`
extension, so a model moves to the native type the first time it is saved under a new name. *Gearhead Pro Max model
(\*.ghpm)* stays in the list of types, for a file that must still open in an older Gearhead Pro Max build.

### How the application uses it

* **File → Open** lists *Gearhead Mech Pro model (\*.ghp)*, *Gearhead Pro Max model (\*.ghpm)*, *PrePoMax model
  (\*.pmx)* and *Gearhead Mech Pro history (\*.pmh)*, plus the result files (`.frd`, `.odb`, `.foam`, and `.dat` when
  the debugger is attached). *All files* covers all of them.
* **File → Save As** offers `.ghp` first, then `.ghpm` and `.pmx`. A model opened from a `.ghp` or a `.pmx` file is
  offered under its own name and type, so a `.pmx` file is not silently turned into another type. A model opened
  from a `.ghpm` file, an imported model (`.step`, `.inp`, …) or a history file is offered with its source name and
  the `.ghp` extension. If a name is typed without a model extension, the extension of the selected type is added.
* **File → Save** writes back to the opened file, whether it is `.ghp`, `.ghpm` or `.pmx`.
* **Open Recent**, *Open last file*, recovery, *Use model file folder as work directory*, regeneration (`-r`),
  `--save`, `pmx.open` and `pmx.save` in Python, and the MCP server all accept the three model extensions.

All checks of the form "is this a model file" go through one class,
[`CaeGlobals/Storage/ModelFileFormat.cs`](CaeGlobals/Storage/ModelFileFormat.cs):

```csharp
ModelFileFormat.NativeExtension            // ".ghp"
ModelFileFormat.FormerNativeExtension      // ".ghpm"
ModelFileFormat.LegacyExtension            // ".pmx"
ModelFileFormat.HistoryExtension           // ".pmh"
ModelFileFormat.IsModelFile(fileName)      // .ghp, .ghpm or .pmx
ModelFileFormat.IsModelOrHistoryExtension(ext)
ModelFileFormat.SaveFilter                 // "Gearhead Mech Pro model (*.ghp)|*.ghp|Gearhead Pro Max model (*.ghpm)|*.ghpm|PrePoMax model (*.pmx)|*.pmx"
ModelFileFormat.GetSaveFilterIndex(name)   // the save dialog type of a file name: 1 .ghp, 2 .ghpm, 3 .pmx
ModelFileFormat.GetSaveExtension(index)    // the extension of a save dialog type
```

To add another model extension, edit this class only.

---

## The Gearhead color theme

The theme lives in [`UserControls/Theme/`](UserControls/Theme/): `GearheadTheme.cs` (colors and strip renderers),
`ThemeImages.cs` (icons for the dark frame) and `GearheadRibbon.cs` (the ribbon).

### The ribbon

The main window has a ribbon in place of the menu bar:

* **Header bar**: logo and product name, **File** (the whole File menu), Save, Undo, Redo and a tab with the name of
  the open document. On the right is the signed-in account (initials and name), whose drop-down has **Sign Out**.
* **Workspace box**: *Geometry*, *FE Model* or *Results*, the same views as the tabs of the model tree. Choosing one
  switches the view and selects the matching ribbon tab. The box opens a **workspace card** with one row per workspace:
  a colored accent bar (teal, blue, magenta), an icon tile, the name with a *Current* badge, a short description and
  the ribbon tabs it uses. A note at the bottom says that every workspace works on the same model. Click a row, or use
  **↑ ↓** and **Enter**; **Esc** closes it. The card follows the light and dark modes. It is drawn by
  [`WorkspaceMenu.cs`](UserControls/Theme/WorkspaceMenu.cs), and each workspace's text and color are set in
  `FrmMain.InitializeRibbon`.
* **Tabs**: one for each menu (Edit, View, Geometry, Mesh, Model, Property, Interaction, Distribution, Amplitude,
  Initial Condition, Step, Analysis, Results, Tools, Help). A sub menu is a group of its own, captioned with its
  name, that shows up to four large buttons (Create, Edit, Duplicate and Delete first). The caption under a group
  (for example *Material ⌄*) opens every command of the group. When a tab does not fit the window, its widest groups
  become single buttons that open the group.

Every ribbon button mirrors a menu item: it runs the item's own command, and it is enabled, checked and shown as the
item is. The menu bar is still in the form, hidden, so every keyboard shortcut works as before.

### The tool bars

* **View bar**: zoom, standard views, edges, section view, visibility and capture. It floats as a column over the right
  side of the 3D view. Buttons that do not fit the height go on in a second column.
* **Result controls**: the deformation boxes and the result buttons, in a row under the ribbon.
* **Color by** and **Symbols**: at the right of the result controls, or in a row below them when the window is too narrow
  for all of them.

The window follows the display scaling of Windows. At 125 % and more it has fewer pixels to lay itself out in: the boxes
of the tool bars that hold names get shorter first, then the tool bars take another row, so the step and animation
buttons stay visible. A ribbon too narrow for its tabs lists the last ones behind a chevron, and the color legend gets a
smaller font in a 3D view too low for it.

### Light and dark modes

The moon button in the header bar (after Redo) switches to the **dark mode**; in the dark mode a sun switches back to
the **light mode**, the default. The choice is kept in `ui-theme.txt` beside `settings.json`, so the stored settings
keep their format. The mode covers the header bar, the ribbon, its drop-downs, the tool bars and the status bar.

| Role | Light | Dark |
|---|---|---|
| Header bar | `#F5F5F6`, text `#2E2E30` | `#211E1C`, text `#EDE9E6` |
| Behind the panels | `#EAE9E8` | `#37322E` |
| Panels: workspace box, ribbon, tool bars, drop-downs | `#F6F7F9` | `#2E2A27` |
| Panel borders / lines inside | `#DCDADB` / `#E7E7E7` | `#49443F` / `#3C3733` |
| Hover / pressed | `#E8EDEF` / `#D6E1E5` | `#403B37` / `#4E4843` |
| Selected tab, checked button, hovered menu item | `#CDEAF0`, text `#1F5E68` | `#014F5B`, text `#E8F6F8` |
| Accent line, border of the checked state | `#2C8F98` | `#079AB0` |
| Text / captions / disabled | `#3C3C3E` / `#8E8E90` / `#A6A6A8` | `#E4E1DF` / `#9F9A95` / `#6E6964` |
| Status bar | `#F6F7F9` | `#211E1C` |

Light strips in dialogs use the teal tints `#D6EEF2` (hover) and `#A9DCE5` (pressed). The 3D view keeps its steel
gradient `#C4CFDA` → `#F3F5F7` (solid `#ECEFF2`).

The application icons are 16 pixel images drawn for a light background. They are scaled to 24 pixels in the ribbon,
and in the dark mode their gray and black strokes are lightened; a command without an icon gets a drawn glyph, and Create,
Edit, Duplicate and Delete get a badge on the icon of their item.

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

The full feature set:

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
* Sign in and account creation at start, with Supabase accounts and an offline fallback, *Keep me signed in*, and
  Sign Out (see [Signing in](#signing-in)).
* Full command history with undo/redo, history editing, regeneration (also with remeshing or other files) and
  recovery after a crash.
* Python script editor, Python session journals, a documented Python API (`pmx`), batch runs with JSON reports.
* Automation server and MCP endpoint for AI assistants (see [AgentSkill/gearheadmechpro/SKILL.md](AgentSkill/gearheadmechpro/SKILL.md)).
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

1. Install [Git LFS](https://git-lfs.com/) (`git lfs install`), then clone this repository, for example to
   `C:\Dev\GearheadMechPro`. A ZIP download from GitHub does not contain the Git LFS binaries of `ThirdParty\base`.
2. Open the solution **`GearheadMechPro.sln`**.
3. Main menu **Build → Configuration Manager**: select **x64** as the *Active solution platform*.
4. Press **Start**. The first build downloads the VTK SDK (see below), builds `vtkNative`, builds every project
   and starts the application.

The output folder is `GearheadMechPro\bin\x64\<Configuration>`:

```
GearheadMechPro.exe        Gearhead Mech Pro (window application)          ← start this
GearheadMechPro.com        Gearhead Mech Pro (console host for batch runs)
Register-GearheadFileTypes.ps1
lib\                      GearheadMechPro.dll and every other assembly, VTK, Gmsh, HiGHS
Meshers\                  Netgen, Mmg, QuadWild
Models\                   Sample models                       ┐
Solver\                   CalculiX 2.22, Intel oneMKL runtime  │ copied from ThirdParty\base
Python\                   Embedded Python 3.12                 │
Tools\                    Mesh converter, .odb converter       ┘
Help\                     Python API help and the agent skill
LICENSE
```

`GearheadMechPro.exe` and `GearheadMechPro.com` are the two apphosts of the main project. Each starts
`lib\GearheadMechPro.dll` and carries the Gearhead icon.

---

## Building from the command line

The projects are SDK-style projects targeting .NET 10 (`net10.0-windows`), with their NuGet packages as
`PackageReference` items. Visual Studio restores the packages by itself. On the command line, `-restore` does it:
once after a clone or a package change, and harmlessly on every build. Use the MSBuild of Visual Studio, not
`dotnet build`:

```
"C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" GearheadMechPro.sln -restore -p:Configuration=Debug -p:Platform=x64 -m
```

Every build and publish command, including working in VS Code, is in [BUILD_AND_PUBLISH.md](BUILD_AND_PUBLISH.md).

Use `-p:Configuration=Release` for a release build. A Release build also compiles the assemblies ahead of time
(ReadyToRun; turn it off with `-p:GearheadMechProReadyToRun=false`). Settings shared by all projects are in
[Directory.Build.props](Directory.Build.props).

After every build, `PmxTool schema --check` compares the stored schema with
[Schema_Snapshot.txt](Schema_Snapshot.txt). Stored types are identified by number, not by name, so the
`.ghp`/`.ghpm`/`.pmx` format does not depend on the namespace names.

Compiling produces a working meshing setup on its own. The Netgen, Mmg, Gmsh, HiGHS and QuadWild binaries are
vendored in [ThirdParty/](ThirdParty/). The build copies them into `Meshers\…` and `lib`, together with the
license texts from [Licenses/](Licenses/).

### Making a release

One script builds a **self-contained** release, which runs on a computer without .NET, and packs it as a zip:

```powershell
.\build-release.ps1

# when MSBuild is not found by itself
.\build-release.ps1 -MSBuild "C:\path\to\MSBuild.exe"
```

```mermaid
flowchart TD
    A(["Run build-release.ps1"]) --> B{"Is a program from the<br/>Release folder open?"}
    B -- "Yes" --> Y["It stops and lists them:<br/>close them, run it again"]
    B -- "No" --> C["<b>1. Clean</b><br/>empty the Release folder"]
    C --> D["<b>2. Build</b><br/>6 to 10 minutes"]
    D --> E["<b>3. Package</b><br/>copy to a publish folder and zip it"]
    E --> F(["GearheadMechPro-win-x64.zip<br/>ready to hand over"])
    classDef step fill:#D6EEF2,stroke:#2C8F98,color:#1C2229
    classDef ask fill:#FFF1D6,stroke:#C98A1B,color:#1C2229
    classDef good fill:#DDF2E0,stroke:#3E8E4E,color:#1C2229
    classDef stop fill:#FBE0DD,stroke:#B9483B,color:#1C2229
    class C,D,E step
    class B ask
    class A,F good
    class Y stop
```

The script **empties `GearheadMechPro\bin\x64\Release`** before it builds, so keep nothing of your own there. The zip is
written to `GearheadMechPro\bin\x64\Release\publish` and is about 270 MB. The manual steps behind the script are in
section 6 of [BUILD_AND_PUBLISH.md](BUILD_AND_PUBLISH.md).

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

Every build copies the base folders into the output folder from [ThirdParty/base/](ThirdParty/base/README.md),
where they are vendored from the PrePoMax v3.0.0 release: `Models` (sample models), `Solver` (CalculiX 2.22 with the
Intel oneMKL runtime), `Python` (an embedded Python 3.12 with `python312.dll`) and `Tools` (the bidirectional mesh
converter and the `.odb` converter). Their binaries are stored with Git LFS, and the build stops with
`error GHBASE` if it finds pointer files in their place: run `git lfs pull`.

Nothing has to be set before the first run. Both of these can be changed in **Tools → Settings → Solver**:

| Setting | Used when you set nothing |
|---|---|
| **Work directory** | `%LOCALAPPDATA%\GearheadMechPro\Work`, created when needed. *Use model file folder as work directory* = Yes uses the folder of the open model instead. |
| **CalculiX executable** | `Solver\ccx_dynamic.exe` beside the application. It is also used when the file you chose no longer exists, for example after moving to a newer release folder. |

Two problems of downloaded releases and synchronized folders no longer stop a run:

* When Windows, Smart App Control or a virus scanner blocks `lib\GmshCaller.exe` ("Access is denied") or removes it, the
  application runs Gmsh itself and says so in the output window.
* When a log file of an earlier run is read-only or locked, for example by OneDrive or Dropbox, a log file with another
  name is used.

The application must have write access to its own folder, where it keeps `settings.json` and the recovery files.
Do not run it from `C:\Program Files`.

---

## Command line and batch mode

Both launchers take the same switches. Use the `.com` host from a shell: it waits for the run to finish and
returns the exit code.

```bat
:: open a model
GearheadMechPro.exe -f bracket.ghp

:: run a script without a window and save the result as a Gearhead model
GearheadMechPro.com -f bracket.step -u MM_TON_S_C --script build.py --save bracket.ghp -g No -x Yes -w C:\work --report run.json

:: regenerate a model with new parameters and overwrite it
GearheadMechPro.com -r bracket.ghp -p "t=2.5; F=1200" -o Yes -w C:\work
```

Unattended runs skip sign-in. A run without a window (`-g No`) shows nothing, as before. A regeneration or script
run with a window shows the splash, as before. See [Runs without a person](#runs-without-a-person).

`GearheadMechPro.com --help` lists every switch. A single argument that is an existing file opens it, which is how
a double click on a `.ghp` or `.ghpm` file starts the application.

---

## Python API and automation server

* **View → Python Script Editor** runs scripts against the open model. The root object is `pmx`, an instance of
  `GearheadMechProAPI`. Scripts use `pmx` only, so scripts written before the rename run unchanged.
  ```python
  pmx.import_file("bracket.step")
  # ... mesh, materials, steps ...
  pmx.save("bracket.ghp")       # or "bracket.ghpm" or "bracket.pmx"
  pmx.open("other.pmx")
  ```
* **File → Export → Python session journal** writes what you did by hand as a script.
* **Tools → Automation Server** starts a local JSON-RPC/MCP endpoint that an AI assistant can drive. The agent
  skill is in [AgentSkill/gearheadmechpro/SKILL.md](AgentSkill/gearheadmechpro/SKILL.md). The API is described in
  [Python_API_Overview.md](Python_API_Overview.md), and the tests are in `APIs/Python/Test_Scripts`.

---

## Registering the file types in Windows

The build copies `Register-GearheadFileTypes.ps1` (from [Tools/](Tools/)) next to `GearheadMechPro.exe`. It writes
only to `HKEY_CURRENT_USER\Software\Classes`, so it needs no administrator rights.

```powershell
# .ghp and .ghpm open in Gearhead Mech Pro; .pmx and .pmh get it in "Open with"
powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1

# also make Gearhead Mech Pro the default program for .pmx files
powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1 -IncludePmx

# undo everything the script (or the former Gearhead Pro Max script) registered
powershell -ExecutionPolicy Bypass -File .\Register-GearheadFileTypes.ps1 -Unregister
```

It registers these ProgIDs: `GearheadMechPro.Model` (`.ghp`), `GearheadMechPro.GhpmModel` (`.ghpm`),
`GearheadMechPro.PmxModel` (`.pmx`) and `GearheadMechPro.History` (`.pmh`). All four use the Gearhead icon from
`GearheadMechPro.exe` and open with `"GearheadMechPro.exe" "%1"`.

If the Gearhead Pro Max script was run on the computer before, running the new script also removes what it
registered (the `GearheadProMax.*` ProgIDs and the `GearheadProMax.exe` application entry), because they point at an
executable that no longer exists. There is no need to unregister with the old script first.

---

## Repository layout

How the parts work together. An arrow means "uses":

```mermaid
flowchart TB
    APP["<b>GearheadMechPro</b><br/>the application: windows,<br/>commands, settings, sign-in"]
    UI["<b>UserControls</b><br/>ribbon, model tree, theme"]
    API["<b>APIs</b><br/>Python scripting"]
    subgraph CORE["Calculation core"]
        direction LR
        MODEL["<b>CaeModel</b><br/>materials, loads, steps"]
        MESH["<b>CaeMesh</b><br/>geometry and mesh"]
        RES["<b>CaeResults</b><br/>results"]
        JOB["<b>CaeJob</b><br/>runs analyses"]
    end
    VIEW["<b>vtkControl + vtkNative</b><br/>the 3D view"]
    GLOB["<b>CaeGlobals</b><br/>shared tools and the file format"]
    EXT["<b>Separate programs</b><br/>CalculiX, Netgen, Gmsh, Mmg, QuadWild"]
    CLOUD["<b>Supabase</b><br/>online accounts"]
    APP --> UI & API & CORE & VIEW
    UI --> CORE
    API --> CORE
    CORE --> GLOB
    VIEW --> GLOB
    APP -. "starts" .-> EXT
    APP -. "signs in" .-> CLOUD
    classDef step fill:#D6EEF2,stroke:#2C8F98,color:#1C2229
    classDef ask fill:#FFF1D6,stroke:#C98A1B,color:#1C2229
    classDef good fill:#DDF2E0,stroke:#3E8E4E,color:#1C2229
    classDef stop fill:#FBE0DD,stroke:#B9483B,color:#1C2229
    class APP ask
    class UI,API,MODEL,MESH,RES,JOB,VIEW,GLOB step
    class EXT,CLOUD good
```

| Folder | Contents |
|---|---|
| `GearheadMechPro/` | The application: main form, dialogs, commands, controller, settings, Python engine, RPC/MCP server; **`Accounts/`** and **`Forms/00_Account/`** are sign-in |
| `UserControls/` | Shared WinForms controls; **`Theme/GearheadTheme.cs`** is the Gearhead color theme |
| `CaeGlobals/` | Shared tools, storage (PMX2 container, journal); **`Storage/ModelFileFormat.cs`** is the file types |
| `CaeMesh/`, `CaeModel/`, `CaeResults/`, `CaeJob/` | Geometry and meshing, FE model and CalculiX input, results, analysis jobs |
| `APIs/` | Python API and its tests |
| `vtkControl/`, `vtkNative/` | 3D view (C# wrapper and the native VTK library) |
| `GmshCommon/`, `GmshCaller/` | Gmsh meshing |
| `STL/`, `3MF/` | STL and 3MF readers and writers |
| `PmxTool/` | Storage schema check and file dump tool (works on `.ghp`, `.ghpm` and `.pmx`) |
| `GearheadMechPro.LegacyImport/` | Reader of files written by old versions with the binary formatter |
| `AgentSkill/` | Skill for AI assistants using the MCP endpoint |
| `Tools/` | `Register-GearheadFileTypes.ps1` |
| `build-release.ps1` | Builds and zips a release, see [Making a release](#making-a-release) |
| `docs/testing/` | The test document, see [Testing](#testing) |
| `ThirdParty/`, `Licenses/` | Vendored mesher binaries, the base folders in `ThirdParty/base/` (Models, Solver, Python, Tools; Git LFS), and their licenses |

---

## Renamed identifiers

The application was first renamed from PrePoMax to *Gearhead Pro Max*, and then to *Gearhead Mech Pro*. Everything
that carried a former product name now carries the Gearhead Mech Pro name. Programs, scripts and agents set up
against the former names must use the new ones:

| What | Gearhead Pro Max | Gearhead Mech Pro |
|---|---|---|
| Solution, main project, legacy import project | `GearheadProMax.sln`, `GearheadProMax/`, `GearheadProMax.LegacyImport/` | `GearheadMechPro.sln`, `GearheadMechPro/GearheadMechPro.csproj`, `GearheadMechPro.LegacyImport/` |
| Namespaces and assemblies | `GearheadProMax.*` | `GearheadMechPro.*`, `lib\GearheadMechPro.dll` |
| Launchers | `GearheadProMax.exe`, `GearheadProMax.com` | `GearheadMechPro.exe`, `GearheadMechPro.com` |
| Python root class | `GearheadProMaxAPI` | `GearheadMechProAPI` (scripts use `pmx` and are unaffected) |
| Automation pipe and cancel event | `GearheadProMax.<pid>`, `GearheadProMax.Cancel.<pid>` | `\\.\pipe\GearheadMechPro.<pid>`, `GearheadMechPro.Cancel.<pid>` |
| Session discovery and temporary folders | `%LOCALAPPDATA%\GearheadProMax\sessions`, `%TEMP%\GearheadProMax` | `%LOCALAPPDATA%\GearheadMechPro\sessions`, `%TEMP%\GearheadMechPro` |
| MCP server name and agent skill | `gearheadpromax` | `gearheadmechpro`, [AgentSkill/gearheadmechpro/SKILL.md](AgentSkill/gearheadmechpro/SKILL.md) |
| MSBuild properties | `GearheadProMaxReadyToRun`, `GearheadProMax*` | `GearheadMechProReadyToRun` and the other `GearheadMechPro*` properties |
| Native model file | `.ghpm` | `.ghp` (`.ghpm` still opens and saves; see [Moving from .ghpm to .ghp](#moving-from-ghpm-to-ghp)) |
| ProgIDs | `GearheadProMax.Model`, `.PmxModel`, `.History` | `GearheadMechPro.Model`, `.GhpmModel`, `.PmxModel`, `.History` (the new script removes the old ones) |

An MCP client registered under the name `gearheadpromax` keeps working, since the name is only its label, but
re-adding it as `gearheadmechpro` matches the server name and the skill. A copied skill should be replaced with the
new `AgentSkill/gearheadmechpro/SKILL.md`.

Kept on purpose:

* The format name in the header of every model file (`Globals.FileFormatProgramName`) and the *PrePoMax model*
  label of `.pmx` files. They describe the file format, not this product. See [The .ghp file type](#the-ghp-file-type).
* The *Gearhead Pro Max model* label of `.ghpm` files: it names the application that introduced the extension.
* Model, history and settings files saved before a rename store a former namespace and assembly name, `PrePoMax` or
  `GearheadProMax`. Every reader resolves those names through
  [`CaeGlobals/Serialization/LegacyProductName.cs`](CaeGlobals/Serialization/LegacyProductName.cs), so they open as
  before.
* The repository address `https://github.com/CarlGubz/gearhead-pro-max` in the file headers and behind
  **Help → Home Page**: it is the address of the repository, which keeps its name.
* The download location of the VTK SDK in `vtkControl/vtkControl.csproj` and the source locations of the vendored
  third-party binaries in [ThirdParty/](ThirdParty/) and [Licenses/](Licenses/).

---

## Compatibility notes

* **Files:** `.ghp`, `.ghpm` and `.pmx` files are byte-compatible. The header names the format and its version.
  Opening a file of another version shows the usual warning, and saving over an older file keeps a versioned
  backup (`model_v2.4.0.ghp`).
* **Settings:** `settings.json` keeps its format. Old settings load, and their stored colors win over the new
  defaults until you reset them.
* **Sign in:** a person starting the application now signs in, or creates an account at the first start. Unattended
  runs (`-g No`, regeneration, `--script`) are not affected. Accounts live in Supabase once it is configured, with a
  per-Windows-user local copy that is not part of the application folder or of `settings.json`.
* **Scripts:** Python scripts and session journals run unchanged. Batch files and MCP clients must call
  `GearheadMechPro.com` and use the names in [Renamed identifiers](#renamed-identifiers). A script that saves to a
  `.ghpm` name keeps writing `.ghpm` files; change the name to `.ghp` to use the native type.

---

## Testing

| What | Where | Who it is for |
|---|---|---|
| **Test document**: unit and functional test cases, results and open findings | [docs/testing/Gearhead_Mech_Pro_Test_Document.xlsx](docs/testing/Gearhead_Mech_Pro_Test_Document.xlsx) | Developers (*Unit Tests* sheet) and testers (*Functional Tests* sheet: step-by-step, no programming needed) |
| **Python API tests**: scripts that drive the real application without a window | [`APIs/Python/Test_Scripts`](APIs/Python/Test_Scripts) | Developers |

The Python tests run against the Debug build, from the repository root:

```powershell
python APIs\Python\Test_Scripts\Run_Tests.py                                       # everything
python APIs\Python\Test_Scripts\Run_Tests.py --filter Test_Workflow Test_Batch_Run  # only some
```

The automation server tests (`Test_Rpc_*`, `Test_Mcp_*`) also need an access token, generated once in **Tools → Settings →
Automation**. The repository has no C# unit test project yet; the *Unit Tests* sheet lists the cases for one.

---

## License and credits

Gearhead Mech Pro is based on code Copyright © 2016–2026 Matej Borovinšek and contributors. It is licensed under
the **GNU General Public License v3**. See [LICENSE](LICENSE). The copyright notices in the source files are kept.
If you distribute a build, you must also make the source code, with these modifications, available under the GPL v3.

It ships third-party binaries that are not built from this repository: CalculiX 2.22 (GPL-2.0) with the Intel
oneMKL and OpenMP runtime (Intel Simplified Software License, redistributed unmodified), Python 3.12 (PSF License),
Gmsh (GPL-2.0-or-later, with an exception),
Mmg (LGPL-3.0-or-later), HiGHS (MIT), QuadWild-BiMDF (GPL-3.0) and NetGenMesher (LGPL-2.1,
https://github.com/PrePoMax/NetgenMesher). NetGenMesher in turn links Netgen, OpenCASCADE and pthreads-win32 (all
LGPL-2.1). Their license texts live in [Licenses/](Licenses/), and the build copies them next to the binaries they
cover. The 3D view ships VTK 9.7.1 (BSD-3-Clause) and the libraries bundled in it. Their license texts are copied
into `lib\vtk-licenses`.

The About window (Help → About) and the splash screen of batch runs with a window keep the acknowledgement of the
sponsors and technology contributors of the code base (KIMM, SmartDO, Capgemini NL). CalculiX is © Guido Dhondt and Klaus Wittig.
