# Gearhead Mech Pro Web

**Gearhead Mech Pro Web** is the browser edition of [Gearhead Mech Pro](README.Desktop.md), the pre- and
post-processor for the free [CalculiX](http://www.calculix.de/) finite element solver. It runs on a Windows server,
on premise or in the cloud. Users work in a web browser: they import CAD, mesh it, define the model, run CalculiX and
look at the results, all without installing anything.

It is not a re-implementation. Every session runs the real Gearhead Mech Pro engine in a worker process of its own:
the same meshers (Netgen, Gmsh, Mmg, QuadWild), the same CalculiX, the same command history, the same Python API and
the same VTK renderer. Models, results and scripts are fully compatible with the desktop application. The desktop
application is still in this repository, unchanged in behaviour, and builds from the same solution.

![The web edition: ribbon, model tree, the 3D view drawn by the session's own VTK renderer, the output window](docs/images/web-geometry.png)

| | |
|---|---|
| **Server** | ASP.NET Core 10 (`GearheadMechPro.Web`), self-hosted (Kestrel), as a Windows service, under IIS or in a Windows container |
| **Engine** | One `GearheadMechPro.com -g No --rpc On` worker per session, reached over its loopback MCP endpoint |
| **Browser** | A dependency-free HTML/JavaScript front (no build step), with the Gearhead light and dark themes |
| **Sign-in** | Local accounts, Windows (Kerberos/NTLM), OpenID Connect (Microsoft Entra ID, Keycloak, Okta…), or none for a workstation |
| **Automation** | REST API with API keys, and the desktop's MCP automation server, proxied per session at `/mcp/{session}` for AI agents |
| **Files** | `.ghp`, `.ghpm`, `.pmx`, `.pmh`, STEP, IGES, BREP, STL, UNV, `.inp`, `.frd`, `.foam`, `.odb`… exactly as on the desktop |

---

## Contents

1. [How it works](#how-it-works)
2. [What is in this repository](#what-is-in-this-repository)
3. [Feature coverage](#feature-coverage)
4. [Quick start (developer workstation)](#quick-start-developer-workstation)
5. [Using the web application](#using-the-web-application)
6. [Configuration reference](#configuration-reference)
7. [Users, sign-in and API keys](#users-sign-in-and-api-keys)
8. [REST API](#rest-api)
9. [MCP endpoint for AI agents](#mcp-endpoint-for-ai-agents)
10. [Packaging a release](#packaging-a-release)
11. [Deploying on premise](#deploying-on-premise)
12. [Deploying in the cloud](#deploying-in-the-cloud)
13. [Rendering on servers without a GPU](#rendering-on-servers-without-a-gpu)
14. [Security model](#security-model)
15. [Operations and troubleshooting](#operations-and-troubleshooting)
16. [Development guide](#development-guide)
17. [Changes to the desktop projects](#changes-to-the-desktop-projects)
18. [License and credits](#license-and-credits)

---

## How it works

```
 Browser (any OS)                      Windows server / VM / container
 ┌───────────────────────┐   HTTPS   ┌──────────────────────────────────────────────────────────────────────┐
 │ wwwroot (HTML + JS)   │◄─────────►│ GearheadMechPro.Web (ASP.NET Core 10)                                │
 │  ribbon, tree,        │  /api/*   │  • sign-in: Local | Windows | OpenID Connect | API keys | None       │
 │  properties, panels   │  /mcp/*   │  • SessionManager: one worker per session, limits, idle reaper      │
 │  3D view (PNG frames) │           │  • WorkspaceStore: per-user files (App_Data/users/<user>/files)     │
 └───────────────────────┘           │  • McpWorkerClient ──► http://127.0.0.1:<port>/mcp  (bearer token)   │
                                     └───────────────┬──────────────────────────────────────────────────────┘
 AI agent (Claude Code, Claude                       │ Windows job object per worker (killed with the host)
 Desktop, any MCP client)                            ▼
   └── /mcp/{session} + API key ──►  ┌─────────────────────────────┐  ┌─────────────────────────────┐
                                     │ GearheadMechPro.com -g No   │  │ GearheadMechPro.com -g No   │  …
                                     │  --rpc On --rpcPort 18700   │  │  --rpc On --rpcPort 18701   │
                                     │  Controller, Python (pmx),  │  │                             │
                                     │  VTK viewport (off screen), │  │                             │
                                     │  Netgen/Gmsh/Mmg, CalculiX  │  │                             │
                                     └─────────────────────────────┘  └─────────────────────────────┘
```

* **One process per session.** `SessionManager` starts the desktop launcher without a window (`-g No`), with its
  automation server on a free loopback port, a fresh random access token, a per-session `settings.json` and the user's
  workspace as its work directory (`-w`). A crash, a runaway mesher or a 40 GB model affects that session only, and
  every Windows job object takes the worker and the processes it starts (meshers, CalculiX) down with the host.
* **The engine is the desktop engine.** The host never links the CAE libraries. It calls the worker's MCP tools:
  `run_python` and `eval_expression` for the Python API, `describe_api`, `get_history`, `run_job`, `get_job`,
  `screenshot`, and `web_app`, a tool added for the web front (see
  [Changes to the desktop projects](#changes-to-the-desktop-projects)). Everything that changes the model is
  recorded in the command history exactly as the desktop dialog would record it, so Undo, Regenerate, the session
  journal and `.ghp` files behave the same.
* **The 3D view is server-rendered.** The worker's VTK viewport is sized to the browser canvas and draws PNG
  frames. Every contour, symbol, legend, annotation, section view and highlight therefore looks as it does on the
  desktop. The browser sends what the mouse did (rotate, pan, zoom about the pointer). Moves that arrive while a
  frame is being drawn are merged into the next request, so the view keeps up with the mouse. A click asks the
  native picker for the point under the pixel, which becomes a `pmx.create.selection_by_pick(...)` call.
* **Generic, complete forms.** The create, edit and tool dialogs are built from `describe_api`, which reads the
  Python API itself: every collection's `add_*` and `replace_*` call, with defaults, allowed values, examples and
  selection pickers. A new API call on the desktop side appears in the web front without web changes.

---

## What is in this repository

This repository is a copy of the Gearhead Mech Pro repository (all projects, history, vendored binaries) with the web
edition added:

| Path | What it is |
|---|---|
| [`GearheadMechPro.Web/`](GearheadMechPro.Web/) | **New.** The ASP.NET Core host and the browser front (`wwwroot/`) |
| [`GearheadMechPro.Web.Tests/`](GearheadMechPro.Web.Tests/) | **New.** xUnit v3 tests of the host (path containment, hashing, Python literals, settings, tool answers) |
| [`deploy/`](deploy/) | **New.** Packaging, Windows service install/uninstall, software OpenGL, production settings example |
| [`Dockerfile`](Dockerfile), [`docker-compose.yml`](docker-compose.yml) | **New.** Windows container image of a packaged release |
| [`docs/images/`](docs/images/) | **New.** Screenshots used by this README |
| [`global.json`](global.json) | **New.** Opts `dotnet test` into Microsoft.Testing.Platform (xUnit v3); does not pin the SDK |
| `GearheadMechPro/Forms/FrmMain.Web.cs`, `Controller.Web.cs`, `Rpc/RpcOutputLog.cs`, `Rpc/RpcMethods/RpcWebMethod.cs` | **New.** The worker side of the web front: the `web_app` automation tool |
| `GearheadMechPro/`, `CaeGlobals/`, `CaeMesh/`, `CaeModel/`, `CaeResults/`, `CaeJob/`, `APIs/`, `vtkControl/`, `vtkNative/`, … | The desktop application and its engine, see [README.Desktop.md](README.Desktop.md) |
| [`README.Desktop.md`](README.Desktop.md), [`BUILD_AND_PUBLISH.md`](BUILD_AND_PUBLISH.md) | The documentation of the desktop application and its build |

Both new projects are in `GearheadMechPro.sln` (x64, Debug and Release), so one build makes the desktop application,
the worker and the web host.

---

## Feature coverage

The web edition offers everything the desktop application offers through its Python API and its automation server,
plus the viewport, the Edit commands and the view toggles the `web_app` tool adds. In practice that is the whole
modelling, meshing, analysis and results workflow:

| Desktop | Web edition |
|---|---|
| **File** - New, Open, Import, Save, Save As (`.ghp`, `.ghpm`, `.pmx`) | File menu and Ctrl+S / Ctrl+O, with a file dialog over the user's workspace (upload, folders) |
| File - Export (CalculiX/Abaqus `.inp`, model, geometry, mesh, 3MF, deformed results, parameters `.pmp`) | File - Export, Analysis - Input File, Results - Export |
| File - Export - Python session journal | File menu, History tab, Script Editor *Load session journal* |
| **Edit** - Undo, Redo, Edit History, Regenerate (All / Pre / Analysis / Post) | Header buttons, Ctrl+Z / Ctrl+Y, History tab, Regenerate dialog |
| **View** - standard views, zoom to fit, rotate/pan/zoom, capture viewport | Viewport toolbar, mouse, double click; Capture downloads a PNG (2× magnification) |
| View - edges (wireframe, element, model, none), nodes, part/node/element/edge/surface IDs and names | Viewport *Display ▾* menu |
| View - Color by (face orientation, mesh type, element quality, parts, materials, sections, thicknesses), Symbols | Viewport *Display ▾* menu |
| View - section view, exploded view, annotations, show/hide/invert parts | *Section* dialog (point, normal, offset slider), View tab, tree context menu |
| **Geometry** - transform, compound/sub-parts, repair, defeature, split solid/face/periodic, offset/delete/fuse faces, shell↔solid, flip normals, STL tools, colors and transparency | Geometry tab, tree context menu |
| **Mesh** - mesh setup items (Netgen, Gmsh tetra/shell/transfinite/sweep, Mmg, QuadWild, local sizes…), create mesh, boundary layer, remesh, thicken shell, element order, split mesh, node and element edits, update nodal coordinates | Mesh tab, with selection picking in the 3D view |
| **Model** - node sets, element sets, surfaces, reference points, coordinate systems, parameters, model properties, CalculiX keywords, tree groups | Model and Edit tabs, tree context menu (*New group…*) |
| **Property / Interaction / Distribution / Amplitude / Initial Condition / Step** - every item type with create, edit, duplicate, rename, delete, activate | Tabs of the same names; edit by double click; regions by pick, by existing set or *Whole model* |
| **Analysis** - create, check, run, monitor, kill, open results | Analysis tab and the Analyses panel (live solver output while it runs) |
| **Results** - field and component, increment, undeformed/deformed/contours/vectors/tensors, deformation scale, undeformed overlay, legend range, min/max labels | The results bar under the viewport |
| Results - animation | *Animate*: mode-shape (harmonic scale) or increments; frames drawn by the session, played in the browser, downloadable |
| Results - history outputs and their chart, result field outputs, transformations of results | Tree, properties, *XY Plot* (chart + table + CSV export), API dialogs |
| **Tools** - Settings, Python script editor, Python console, Automation Server | Tools - Settings (per user, for new sessions), Script Editor and Console tabs, *Automation Server* (the per-session `/mcp` URL) |
| Batch mode, scripts with `--script`, regeneration with `-r` | The REST API and `/mcp`, and the desktop launchers, which are unchanged |

**Desktop-only for now.** A few interactive desktop tools are neither in the Python API nor in `web_app`, and so
are not in the web edition: the interactive *Query* tool (the API's `get_nodal_value`, `get_nodal_coordinates` and
history outputs give the same numbers), the *Advisor* wizard, the *Transformation* dialog for symmetry expansion of
results, AVI export of animations (the web edition downloads the frames), the follower view, dragging of
annotations, and clipboard copy. They are all still in the desktop application, which is unchanged. The way to add one
to the web edition is described in [Development guide](#adding-a-desktop-command-to-the-web-edition).

---

## Quick start (developer workstation)

**Prerequisites:** Windows 10/11 x64, Visual Studio 2026 (or its Build Tools) with *.NET desktop development* and
*Desktop development with C++* (incl. *C++ CMake tools*), the .NET 10 SDK, Git LFS, and OpenGL 3.2 (any GPU driver),
the same as for the desktop application ([BUILD_AND_PUBLISH.md](BUILD_AND_PUBLISH.md) section 2).

```powershell
git lfs install
git clone <this repository> gearhead-mech-pro-web
cd gearhead-mech-pro-web
git lfs pull

# 1. Build everything (desktop app = the worker, web host, tests). The first build downloads the VTK SDK.
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * `
    -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
& $msbuild GearheadMechPro.sln -restore -p:Configuration=Debug -p:Platform=x64 -m

# 2. Run the web host in Development mode (no sign-in, user "developer", sessions never time out)
cd GearheadMechPro.Web
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --no-launch-profile --urls http://localhost:5080
```

Open <http://localhost:5080>, choose **Start a session**, then **File → Import** →
`Models/Bearing_bracket.STEP` (the sample models are copied into every new workspace). In Visual Studio, set
`GearheadMechPro.Web` as the startup project and press F5. The launch profile does the same.

The host finds the worker by itself (`..\GearheadMechPro\bin\x64\Release` or `Debug`). To use another build, set
`Gearhead:Workers:ExecutablePath`.

To try the production sign-in locally, run without `ASPNETCORE_ENVIRONMENT=Development` and add a user (see
[Users, sign-in and API keys](#users-sign-in-and-api-keys)).

**Tests**

```powershell
dotnet test --project GearheadMechPro.Web.Tests\GearheadMechPro.Web.Tests.csproj
```

---

## Using the web application

![Results: von Mises stress of a CalculiX run, with the desktop's legend, status block and max label, and the results bar](docs/images/web-results.png)

### Screen layout

| Area | What it does |
|---|---|
| **Header bar** | **File** menu, Save, Undo, Redo, the light/dark switch (☾/☀), the open document (with `*` for unsaved changes), the **session selector**, **+ Session**, and the user menu (settings, sessions, sign out) |
| **Workspace box** | *Geometry*, *FE Model*, *Results*: the three trees and views of the desktop, kept in step with the session (meshing switches to *FE Model*, opening results to *Results*) |
| **Ribbon** | One tab per desktop menu: Edit, View, Geometry, Mesh, Model, Property, Interaction, Distribution, Amplitude, Initial Condition, Step, Analysis, Results, Tools, Help. The caption under a group (*Material ⌄*) lists all its commands |
| **Model tree** | The tree of the current view with the user's groups. Click: properties. Double click: edit. Right click: Create, Edit, Duplicate, Rename, Delete, Activate/Deactivate, Hide/Show/Color (parts), Run/Check/Kill/Results (analyses), *All commands…* |
| **3D view** | Drawn by the session. Drag to rotate, right-drag or Shift-drag to pan, wheel to zoom about the pointer, double click to zoom to fit. Toolbar: standard views, Fit, Redraw, Select, **Display ▾**, **Section**, Capture |
| **Results bar** | Field, component, increment, plot type, deformation scale and factor, undeformed overlay, legend range (Set / Auto), Min/Max labels, **Animate**, **XY Plot** |
| **Properties** | The values of the selected item (read from the API), an **Edit…** button, and the item's own commands (a job's `run`, a part's `get_bounding_box`, a field's `get_data`…) |
| **Panels** | *Output* (imports, meshers, solver: the desktop's output window), *Python Console*, *Script Editor*, *History*, *Analyses* (with the live solver output), *Files* |
| **Status bar** | Ready/busy state, the last message, unit system, model space, number of commands |

### Dialogs

Every create, edit and tool command opens the **API dialog** for its collection. It lists the calls (*Create*:
`add_*`, *Edit*: `replace_*`, *Other*), and the selected call shows its description, an example and one field per
argument:

* text fields for names, drop-downs for arguments with fixed values (`ThreeD`, `MM_TON_S_C`, `Surface`…) and for
  booleans, and Python expressions for numbers and lists;
* **Pick…** on a `Selection`/`Region` argument: pick in the 3D view (see below);
  **Region…** offers the existing node sets, element sets, surfaces, reference points and parts, and *Whole model*;
* **Point** on a coordinate argument picks a point on the model;
* **Create…** on a material property, friction, damping, step control or split tool argument builds it with
  `pmx.create`.

The dialog shows the exact Python call it will run. **Run** records it in the command history. **Copy to console**
puts it in the Python console instead. In an edit dialog the fields show the item's current values as `keep: …`, and
only what you fill in is changed.

![The API dialog: materials.add with its arguments and the call it will run](docs/images/web-api-dialog.png)

### Selecting in the 3D view

**Pick…** (or **Select** on the toolbar) opens the pick bar under the view. The dialog that asked steps aside until
you finish:

* choose what to select (*nodes, elements, surfaces, edges, parts, geometry…*) and *by* what (*Node, Surface,
  SurfaceAngle, GeometrySurface, Part…*), with an angle for the *…Angle* modes;
* **click** adds what is under the pointer, **Ctrl+click** removes it, and **drag** selects by area (left to right:
  completely inside; right to left: touching);
* the selection is highlighted live in the session's own highlight colors. **Preview** reports the count, the parts
  and the bounding box;
* **Use selection** writes it into the dialog as `pmx.create.selection_by_pick(...)` / `.add_by_pick(...)` /
  `selection_by_area(...)`. These are point and frustum picks, not ID lists, so they survive remeshing, as on the
  desktop.

![A surface picked in the 3D view and highlighted by the session](docs/images/web-pick.png)

### Files and workspaces

Every user has a **workspace**: the work directory of all their sessions. Analyses write their `.inp`, `.frd` and
`.dat` there, and the File dialogs browse it. The *Files* tab uploads (button or drag and drop), downloads, views
text files (`.inp`, `.dat`, `.py`, `.log`…), renames, deletes and makes folders. A file's action button opens,
imports or opens results according to its type. Sample models are copied to `Models/` the first time a user starts a
session.

### Sessions

A session is one model in one worker process. A user may have several (up to
`Gearhead:Limits:MaxSessionsPerUser`) and switch between them with the header selector. A session survives closing
the browser: come back later and it is still there. A session unused for `IdleTimeoutMinutes` is saved to
`autosave/` in the workspace and closed, unless an analysis is running. Administrators see and can close everyone's
sessions (user menu → *Sessions…*).

### Settings

*Tools → Settings* edits the `settings.json` sections of the desktop (*Graphics, Colors, Widgets, Geometry and
meshing, Pre-processing, Post-processing, Annotations, Navigation, General, Solver*) for the user's **new**
sessions. The server always decides the CalculiX executable, the work directory and the automation endpoint.

### Keyboard

| Keys | Action |
|---|---|
| Ctrl+S / Ctrl+O | Save / Open |
| Ctrl+Z / Ctrl+Y | Undo / Redo (outside text fields) |
| Enter / Shift+Enter / ↑ ↓ | Console: run / new line / recall |
| Tab | Script editor: indent |
| Esc | Close the dialog or menu |

![Dark mode](docs/images/web-dark.png)

---

## Configuration reference

Settings come from `appsettings.json`, `appsettings.{Environment}.json`, environment variables
(`Gearhead__Limits__MaxSessions=16`) and the command line (`--Gearhead:Limits:MaxSessions=16`), in increasing
priority. [deploy/appsettings.Production.example.json](deploy/appsettings.Production.example.json) is a complete
example.

### `Gearhead:Workers`

| Key | Default | Meaning |
|---|---|---|
| `ExecutablePath` | *(search)* | The launcher. `GearheadMechPro.com` is preferred: its output is captured into the session's `worker.log`. Empty searches `app\`, `..\app\`, `..\GearheadMechPro\bin\x64\Release` and `Debug` |
| `SettingsTemplatePath` | *(beside the launcher)* | The `settings.json` every session starts from (colors, meshing defaults…). The host writes the automation, solver and window sections over it |
| `PortRangeStart` / `PortRangeEnd` | 18700 / 18999 | Loopback ports for the workers' MCP endpoints |
| `StartupTimeoutSeconds` | 120 | How long a worker may take to open its endpoint |
| `RequestTimeoutSeconds` | 120 | How long the worker waits for a call before answering with a call id, which the browser then collects. Calls are never cut short |
| `ReadOnly` | false | Starts every worker with `--rpc ReadOnly`: nothing may change a model (a viewing server) |
| `MemoryLimitMegabytes` | 0 | Job-object memory limit for a worker and everything it starts (meshers, CalculiX). 0 = none |
| `KillWorkersWithHost` | true | Workers and their child processes end when the host ends, even when it is killed |

### `Gearhead:Storage`

| Key | Default | Meaning |
|---|---|---|
| `DataRoot` | `App_Data` | Workspaces (`users/<user>/files`), user settings and session folders (`sessions/<id>`: settings, temp, `worker.log`). Relative to the content root. Back it up |
| `MaxUploadMegabytes` | 2048 | Largest upload (Kestrel and IIS limits follow; the IIS `web.config` allows 2 GB) |
| `QuotaMegabytes` | 0 | Storage quota per user, enforced on uploads and text saves. 0 = none |
| `ProvisionSampleModels` | true | Copies the sample models into each new workspace |

### `Gearhead:Solver` and `Gearhead:Limits`

| Key | Default | Meaning |
|---|---|---|
| `Solver:CalculixExecutable` | `Solver\ccx_dynamic.exe` | Relative to the launcher's folder |
| `Solver:NumberOfCpus` | 4 | Processors per analysis |
| `Limits:MaxSessions` | 8 | Workers on this server at once |
| `Limits:MaxSessionsPerUser` | 2 | Workers per user |
| `Limits:IdleTimeoutMinutes` | 120 | Closes unused sessions (0 = never). Development sets 0 |
| `Limits:AutosaveOnIdleClose` | true | Saves `autosave/<session>-<time>.ghp` before closing an idle session with unsaved changes |

### Hosting

| Key | Default | Meaning |
|---|---|---|
| `Urls` | `http://localhost:5080` | Kestrel bindings, e.g. `http://0.0.0.0:8080;https://0.0.0.0:443` |
| `Kestrel:Certificates:Default:Path` / `Password` | | The TLS certificate for an `https` binding |
| `ForwardedHeaders:Enabled` / `KnownProxies` / `TrustAll` | false / [] / false | Honour `X-Forwarded-For/Proto/Host` from a reverse proxy or load balancer |
| `Https:Redirect` | false | HSTS and redirect to HTTPS (when Kestrel itself serves HTTPS) |

**Sizing.** Plan for each session about 1 CPU core while idle-interactive, the CPU count of `NumberOfCpus` while
solving, and 1–4 GB of memory for typical models (meshing and CalculiX of large models need much more; set
`MemoryLimitMegabytes`). For example, a 16-core / 64 GB VM serves about 8 concurrent engineers comfortably.

---

## Users, sign-in and API keys

`Authentication:Mode` chooses the sign-in:

| Mode | For | Notes |
|---|---|---|
| `Local` *(default)* | small teams, on premise | Users in `Authentication:Users` with PBKDF2-SHA256 password hashes (210,000 iterations). Sign-in page `/login.html`, sliding cookie |
| `Windows` | Active Directory domains | Kerberos/NTLM (Negotiate). Behind IIS, enable *Windows Authentication* on the site |
| `OpenIdConnect` | Microsoft Entra ID, Keycloak, Okta, Auth0, ADFS | Authorization code flow with PKCE. Redirect URI `https://<host>/signin-oidc` |
| `None` | one person on a workstation | Every request is `AnonymousUser`. Never expose it to a network: anyone who reaches it runs Python on the server |

```powershell
# Password hash for Authentication:Users[].PasswordHash (prompts when the password is left out)
.\GearheadMechPro.Web.exe hash-password

# API key for a script or an AI agent: give the key to the client, put the KeyHash in Authentication:ApiKeys
.\GearheadMechPro.Web.exe new-api-key
```

```json
"Authentication": {
  "Mode": "Local",
  "Administrators": [ "admin" ],
  "Users": [
    { "UserName": "admin", "DisplayName": "Administrator", "PasswordHash": "PBKDF2-SHA256$210000$...$..." },
    { "UserName": "jane",  "DisplayName": "Jane Engineer", "PasswordHash": "PBKDF2-SHA256$210000$...$..." }
  ],
  "ApiKeys": [
    { "Name": "jane-claude", "UserName": "jane", "KeyHash": "ea08121b...c9ca2e0f" }
  ]
}
```

* **Administrators** are user names (or, with OpenID Connect, values of `RoleClaim`). They can see and close every
  session. Nobody can open another user's files.
* **API keys** (`Authorization: Bearer ghk_…` or `X-Api-Key: ghk_…`) act as the user they name, with that user's
  sessions and workspace. Only their SHA-256 is stored.
* **OpenID Connect with Microsoft Entra ID:** register an application (web, redirect URI
  `https://<host>/signin-oidc`), create a client secret, and set `Authority` to
  `https://login.microsoftonline.com/<tenant-id>/v2.0`, plus `ClientId` and `ClientSecret`. Use app roles with
  `RoleClaim: "roles"` to make administrators. The workspace folder of a user is derived from `NameClaim`
  (`preferred_username`).

---

## REST API

All routes need a signed-in user or an API key. Changing requests made with a cookie need the header
`X-Gearhead-Request: 1` (CSRF protection; API-key requests do not). Errors are `{ "error": "…" }` with a meaningful
status: 400 invalid, 403 not yours, 404 unknown, 409 busy or the Python failed, 410 the session's worker ended,
429 too many sessions, 504 the worker did not answer.

| Method and route | Purpose |
|---|---|
| `GET /healthz` | Health (anonymous): worker found, data root writable, session count |
| `GET /api/info`, `GET /api/me` | Server information; who you are |
| `POST /api/account/login`, `POST /api/account/logout` | Local sign-in (`{ userName, password, rememberMe }`) |
| `GET /account/login`, `GET /account/logout` | OpenID Connect sign-in and sign-out |
| `GET/PUT/DELETE /api/settings` | Your settings for new sessions |
| `GET /api/sessions` · `POST /api/sessions` `{ name }` | List · start a session (waits until its worker answers) |
| `GET/PATCH/DELETE /api/sessions/{id}` | Read · rename · close |
| `POST /api/sessions/{id}/tools/{tool}` | Any worker tool with its MCP arguments: `run_python`, `eval_expression`, `describe_api`, `get_status`, `read_model`, `read_topology`, `get_history`, `run_job`, `get_job`, `get_call`, `cancel_call`, `screenshot`, `get_guide`, `web_app` |
| `GET /api/sessions/{id}/tree` | The three model trees, results fields/steps/increments, analyses |
| `POST /api/sessions/{id}/inspect` `{ path, members }` | Values of an API object (properties and `get_value` names) |
| `POST /api/sessions/{id}/render` | Camera move + frame: `{ width, height, camera, orientation, zoom_to_fit, azimuth, elevation, roll, pan_x, pan_y, zoom, zoom_x, zoom_y }` → `image/png` with `X-Viewport-Width/Height` and `X-Camera` headers |
| `POST /api/sessions/{id}/pick` | `{ x, y }` → part, point, direction; `{ x, y, x2, y2 }` → frustum planes |
| `POST /api/sessions/{id}/edit/{undo\|redo\|regenerate}` | Edit menu (`{ regenerate_type: All\|PreProcess\|Analysis\|PostProcess }`) |
| `GET /api/sessions/{id}/state`, `GET /api/sessions/{id}/output?since=n` | Undo/redo texts, idle state; output window lines |
| `POST /api/sessions/{id}/files/{command}` `{ path, discardChanges }` | `open`, `import`, `import_materials`, `save`, `export_calculix`, `export_abaqus`, `export_3mf`, `export_model`, `open_results`, `update_nodal_coordinates` with a workspace path |
| `GET /api/sessions/{id}/capture?magnification=2&transparent=false` | Viewport PNG download |
| `GET /api/sessions/{id}/journal` · `/log` · `/mcp-config` | Python session journal · worker log · MCP client configuration |
| `GET /api/files?path=` · `GET /api/files/usage` | List a workspace folder · used storage and quota |
| `GET /api/files/download?path=` · `GET/PUT /api/files/text` | Download (range requests) · read/write a text file |
| `POST /api/files/upload?path=` (multipart) · `POST /api/files/folder` · `/move` · `/copy` · `DELETE /api/files?path=` | Manage files |

Example: build, solve and read back a model from a script.

```powershell
$h = @{ Authorization = "Bearer ghk_..." }
$s = Invoke-RestMethod https://gearhead.example.com/api/sessions -Method Post -Headers $h -Body '{"name":"batch"}' -ContentType application/json
$py = @'
pmx.new_model('ThreeD', 'MM_TON_S_C', discard_changes=True)
pmx.import_file(pmx.work_directory + r'\Models\Bearing_bracket.STEP')
print(pmx.model.mesh.generate(pmx.model.geometry.parts.get_names()))
'@
Invoke-RestMethod "https://gearhead.example.com/api/sessions/$($s.id)/tools/run_python" -Method Post -Headers $h `
    -Body (@{ source = $py; timeout = 600 } | ConvertTo-Json) -ContentType application/json
```

---

## MCP endpoint for AI agents

Every session exposes the desktop's automation server at **`/mcp/{session-id}`** (MCP streamable HTTP, JSON-RPC over
POST). An agent such as Claude Code drives the very session the user sees in the browser. The tree, the view and the
history update while it works, and the user can undo what it did. The agent skill in
[AgentSkill/gearheadmechpro/SKILL.md](AgentSkill/gearheadmechpro/SKILL.md) applies unchanged.

*Tools → Automation Server* in the web front shows the URL and a ready-made configuration:

```bash
claude mcp add --transport http gearheadmechpro https://gearhead.example.com/mcp/<session-id> \
  --header "Authorization: Bearer ghk_..."
```

The worker's own endpoint listens on `127.0.0.1` only, rejects requests with an `Origin` header, and needs a token
that never leaves the host. The proxy adds the server's sign-in (an API key) and the ownership check, and accepts
only `Content-Type: application/json` (which every MCP client sends). All tools are
available, including `web_app`: `render`, `pick`, `undo`, `redo`, `regenerate`, `state`, `output`, `view_items`,
`click`, `combo`, `section` and `section_off`.

---

## Packaging a release

```powershell
.\deploy\Publish-GearheadWeb.ps1 -Zip
# optional, for servers without a GPU driver (see below):
.\deploy\Install-SoftwareOpenGL.ps1 -WorkerDirectory publish\GearheadMechProWeb\app -Download
```

It builds the self-contained desktop release exactly as [BUILD_AND_PUBLISH.md](BUILD_AND_PUBLISH.md) §6 describes,
publishes the web host self-contained for `win-x64`, and assembles:

```
publish\GearheadMechProWeb\
  GearheadMechPro.Web.exe          the web host (no .NET installation needed)
  wwwroot\  appsettings.json  web.config
  app\                             the worker: GearheadMechPro.com/.exe, lib\, Meshers\, Solver\ (CalculiX),
                                   Python\, Models\, Tools\
  App_Data\                        workspaces (created and filled at run time)
  Install-GearheadWebService.ps1  Uninstall-GearheadWebService.ps1  Install-SoftwareOpenGL.ps1
  appsettings.Production.example.json  LICENSE
publish\GearheadMechProWeb.zip
```

Settings, histories and traces left in the desktop build folder by local runs are not copied: a `settings.json`
there could hold an automation token.

---

## Deploying on premise

**Server:** Windows Server 2019, 2022 or 2025 (or Windows 10/11) x64 with the *Desktop Experience*; OpenGL 3.2 from
a GPU driver, or the software OpenGL below. No .NET installation is needed for a packaged release.

### As a Windows service (recommended)

```powershell
# on the server, in an elevated PowerShell, inside the unzipped release folder
.\Install-GearheadWebService.ps1 -Url http://0.0.0.0:8080
# or with TLS directly in Kestrel
.\Install-GearheadWebService.ps1 -Url https://0.0.0.0:443 -CertificatePath C:\certs\gearhead.pfx -CertificatePassword (Read-Host -AsSecureString)
```

The script creates the service `GearheadMechProWeb` running as its own virtual account
(`NT SERVICE\GearheadMechProWeb`: no password, a user profile for the workers' session files, no rights beyond the
ones it is given). It grants that account read access to the folder and modify access to `App_Data`, reserves the
loopback URLs of the worker port range for it in http.sys (`netsh http add urlacl`), opens the port in Windows
Firewall, sets automatic restart on failure, starts the service and checks `/healthz`. Then configure sign-in in
`appsettings.json` and restart the service. `Uninstall-GearheadWebService.ps1` removes it all except the data.

Services run in session 0, which has no display driver. Install the software OpenGL (below) for a service even on
a machine with a GPU.

### Behind IIS (or any reverse proxy)

* **IIS as reverse proxy (ARR):** keep the Windows service on `http://localhost:8080`, add a site with a URL Rewrite
  rule to it, and set `ForwardedHeaders:Enabled=true` with `KnownProxies=["127.0.0.1"]`. Set the ARR proxy timeout
  to at least 10 minutes (long meshing and Python calls) and raise *Maximum allowed content length* for uploads.
* **IIS hosting the app:** install the *ASP.NET Core Hosting Bundle*, point a site at the release folder (its
  `web.config` uses the out-of-process model and allows 2 GB uploads), and set the application pool to
  *No Managed Code*, **Load User Profile = True** (the workers write to `%LOCALAPPDATA%`),
  **Idle Time-out = 0** and **Start Mode = AlwaysRunning** (a recycled pool ends every session). Give the pool
  identity modify access to `App_Data`, and reserve the worker URLs for it as the service script does.
* **nginx/HAProxy/F5:** proxy everything to the host, keep request bodies up to your upload limit, set read
  timeouts of 10 minutes or more, and forward `X-Forwarded-For/Proto/Host`.

### Several servers

Sessions live in the memory of the host that started them. Behind a load balancer, use session affinity (a sticky
cookie), or route `/api/sessions/{id}/…` and `/mcp/{id}` by id. Put `DataRoot` on a share (SMB/DFS) so a user sees
the same workspace on every server.

---

## Deploying in the cloud

The worker is a Windows desktop engine (WinForms, VTK/OpenGL, Windows binaries of the meshers and the solver), so
the host must be **Windows with the Desktop Experience**:

| Platform | Fit |
|---|---|
| **Azure VM / VM Scale Set**, **AWS EC2**, **Google Compute Engine** (Windows Server) | ✔ Recommended. Install as on premise (Windows service). GPU VM sizes (Azure NV, AWS G4/G5) render faster; others use the software OpenGL |
| **AKS** (Windows node pool), **Amazon EKS** (Windows nodes), **Azure Container Instances** (Windows) | ✔ With the Windows container image below and a persistent volume for `C:\data` |
| Azure App Service, AWS Elastic Beanstalk (Windows) | ✘ Their sandbox forbids the desktop/GDI/OpenGL calls of the worker |
| Linux hosts, Linux containers | ✘ The engine is Windows-only |

Put the public endpoint behind TLS (Application Gateway, ALB, Cloud Load Balancing, or Kestrel with a certificate),
use OpenID Connect for sign-in, keep `DataRoot` on a managed disk, Azure Files or FSx, and back it up.

### Windows container

```powershell
.\deploy\Publish-GearheadWeb.ps1
.\deploy\Install-SoftwareOpenGL.ps1 -WorkerDirectory publish\GearheadMechProWeb\app -Download
docker build -t gearhead-mech-pro-web:latest .          # Docker in Windows-containers mode
$env:GEARHEAD_ADMIN_PASSWORD_HASH = (.\publish\GearheadMechProWeb\GearheadMechPro.Web.exe hash-password)
docker compose up -d
```

The image ([Dockerfile](Dockerfile)) is `mcr.microsoft.com/windows/server:ltsc2022` with the packaged release. The
smaller Server Core and Nano Server images lack the full user32/GDI/OpenGL stack the worker needs. It listens on
8080, keeps its data in the volume `C:\data`, and has a health check on `/healthz`. Choose the base image tag to
match the host's Windows version (`WINDOWS_VERSION` build argument), or use Hyper-V isolation. On AKS, schedule it
on a Windows node pool (`nodeSelector: kubernetes.io/os: windows`), mount an Azure Disk or Azure Files volume at
`C:\data`, and enable session affinity on the ingress.

---

## Rendering on servers without a GPU

The 3D view needs OpenGL 3.2. Without a GPU driver, Windows offers only OpenGL 1.1, and that is the case on most
cloud VMs, in session 0 (services, IIS) and in containers. There the worker cannot draw.
**Mesa3D llvmpipe**, a complete software OpenGL, fixes this for Gearhead Mech Pro only:

```powershell
.\Install-SoftwareOpenGL.ps1 -WorkerDirectory <release>\app -Download          # latest mesa-dist-win release-msvc build
.\Install-SoftwareOpenGL.ps1 -WorkerDirectory <release>\app -MesaDirectory C:\mesa\x64
```

It copies `opengl32.dll` and `libgallium_wgl.dll` (and `libglapi.dll` from older builds) next to
`GearheadMechPro.exe`. Windows loads them from there instead of the system OpenGL. Delete them to go back to the GPU
driver. Mesa is MIT-licensed. Software rendering costs CPU: a frame of a 1 M-element mesh takes noticeably longer than
on a GPU, so prefer GPU VMs for large models and many users.

---

## Security model

The web edition gives each user **a Python interpreter on the server**: the Python console, the API dialogs and the
MCP endpoint all run arbitrary Python in the user's worker, as the account the host runs under. That is the
desktop's capability, moved to a server. Treat the users of one installation as trusted colleagues, and harden it
accordingly:

* **Run the host as a dedicated low-privilege account** (the service script's virtual account), never as
  LocalSystem or an administrator. Give it access only to its folder and `DataRoot`.
* **Separate tenants** that must not see each other's data with separate installations (VMs or containers), not
  separate user accounts on one host: Python in one worker can read files the host account can read.
* **Limit resources** with `MaxSessions`, `MaxSessionsPerUser`, `MemoryLimitMegabytes`, `QuotaMegabytes` and
  `IdleTimeoutMinutes`.
* **Always use TLS** outside a workstation, and `Local` with strong passwords, `Windows` or `OpenIdConnect` sign-in.
  `None` is refused by nothing but a warning in the log, so do not use it on a network.

What the host enforces:

* Every API call checks that the session belongs to the user (or the user is an administrator). Workspace paths are
  resolved inside the user's workspace, refusing `..`, drive letters, alternate streams and invalid names (see the
  tests).
* Worker endpoints listen on loopback, need a 256-bit random token generated per session, and refuse any request
  with an `Origin` header (so a web page cannot reach them).
* Cookies are `HttpOnly`, `SameSite=Lax`, changing `/api` requests need the `X-Gearhead-Request` header, and
  `/mcp` accepts only JSON bodies (CSRF: neither can be sent cross-site without a CORS preflight, which is never granted).
  Responses carry a strict Content-Security-Policy (`script-src 'self'`), `X-Content-Type-Options`,
  `X-Frame-Options` and `Referrer-Policy`. The front never inserts model names as HTML.
* Passwords: PBKDF2-SHA256, 210,000 iterations, 128-bit salt, constant-time comparison, delayed failure answers.
  API keys: 256-bit random, stored as SHA-256.
* Workers are in Windows job objects: they and their child processes end with the host and obey the memory limit.

---

## Operations and troubleshooting

* **Health:** `GET /healthz` returns 200 with `workerExecutable` and `dataRootWritable`, or 503.
* **Logs:** the host logs to the console, or to the Windows Event Log (*Application*) as a service. Each session
  writes the worker's output to `App_Data\sessions\<id>\worker.log` (also under *Tools → Session Log*). The
  *Output* panel shows the session's messages, and the Analyses panel the solver's.
* **Data:** back up `DataRoot`. Session folders are temporary; the workspaces under `users\` are the users' files.

| Symptom | Cause and fix |
|---|---|
| *"The Gearhead Mech Pro launcher was not found"* | Set `Gearhead:Workers:ExecutablePath`, or build/publish the desktop application |
| A session does not start: *"did not open its endpoint"* | See `worker.log`. *"may not be opened … Access is denied"*: reserve the worker URLs for the host account (`netsh http add urlacl url=http://127.0.0.1:<port>/ user=<account>`, done by the service script) or narrow `PortRange*` |
| The 3D view stays empty or the worker ends at start in a service, IIS or a container | No OpenGL 3.2: install the software OpenGL |
| IIS: sessions vanish after a while | The application pool recycled or idled: Idle Time-out 0, AlwaysRunning, no periodic recycle |
| IIS: workers cannot start, `%LOCALAPPDATA%` errors | Load User Profile = True on the application pool |
| *"busy"* answers | The session is meshing, solving or running a long Python call. The view updates when it is free; long calls are collected automatically |
| Uploads fail at 30 MB behind IIS | Request filtering: the release's `web.config` allows 2 GB, but a parent site may override it |
| Imports refuse with *"There is no model to import into"* | Only via the raw API: set the unit system first (`pmx.new_model`). The browser asks for it |

---

## Development guide

### Projects

```
GearheadMechPro.Web/
  Program.cs                    host setup, CLI helpers (hash-password, new-api-key), security headers, pipeline
  Options/GearheadWebOptions.cs  the "Gearhead" configuration section
  Security/                     sign-in modes, API keys, CSRF, claims, user folder names, password/key hashing
  Sessions/                     SessionManager (start, limits, ports, ownership), WebSession, SessionReaper (idle, crash)
  Workers/                      WorkerProcess (launch, readiness, logs, stop), WindowsJobObject, McpWorkerClient,
                                WorkerSettingsWriter, WorkerLocator, PythonLiteral, WebScripts (tree and inspect Python)
  Storage/WorkspaceStore.cs     per-user files with path containment, quota, sample provisioning
  Api/                          minimal API endpoints: sessions, files, account/settings, MCP proxy, error mapping
  wwwroot/                      index.html, login.html, css/app.css, img/logo.svg,
                                js/app.js (application), api.js (REST client), apiform.js (API dialogs),
                                viewport.js (3D view and picking), tree.js, props.js, panels.js, ribbon.js,
                                extras.js (display, section, animation, XY plot), util.js
GearheadMechPro.Web.Tests/      xUnit v3
```

The front has no build step and no third-party packages. Edit a file in `wwwroot` and reload the browser.

### Adding a ribbon command

Add a button in [`ribbon.js`](GearheadMechPro.Web/wwwroot/js/ribbon.js). Most commands are one line, either opening
the API dialog of a path (`api('pmx.model.materials', { method: 'add' })`) or running Python
(`python('pmx.model.mesh.generate(...)', 'Meshed')`). New Python API calls appear in the dialogs by themselves.

### Adding a desktop command to the web edition

A desktop command that has no Python API call is added to the `web_app` tool of the worker:

1. Add a public method to `GearheadMechPro/Forms/FrmMain.Web.cs` (or `Controller.Web.cs`) that does what the menu
   item's handler does, without its dialog. Marshal UI work with `InvokeIfRequired`.
2. Add an action to `GearheadMechPro/Rpc/RpcMethods/RpcWebMethod.cs` (and to `UiThreadActions` if it must run on
   the UI thread), its arguments to `Parameters`, and the schema to the `web_app` entry of `Mcp/McpToolCatalog.cs`.
3. Call it from the browser with `ctx.session.tool('web_app', { action: '…' })`.

Prefer the Python API where possible: a model change made through it is recorded in the command history and
replayed by Regenerate.

### Tests and checks

```powershell
dotnet test --project GearheadMechPro.Web.Tests\GearheadMechPro.Web.Tests.csproj     # 48 tests
& $msbuild GearheadMechPro.sln -restore -p:Configuration=Debug -p:Platform=x64 -m     # everything, incl. the schema check
```

### Verified configurations

These were exercised end to end while building the web edition: Development mode (no sign-in) and `Local` sign-in
with API keys; cross-user isolation (403 on another user's session, files and `/mcp`); a full workflow in the browser
(STEP import, Netgen mesh, material, section, step, BC and gravity load, CalculiX run, results with contours); picking
and highlighting; undo/redo; the Display menu, section view, animation and XY plot; dark mode; the `/mcp` proxy with
every tool; workers ending with a killed host (job objects); and `Publish-GearheadWeb.ps1`, whose output was started
as a release (Production, `Local` sign-in, session, import, rendering, `/mcp`). Not yet exercised on a real deployment: the Windows service script, IIS,
the container image, the software OpenGL, and `Windows`/`OpenIdConnect` sign-in. Check those on a staging server
before production.

---

## Changes to the desktop projects

The desktop application behaves as before. The web edition adds to the worker (`GearheadMechPro` project) only
code that the automation server calls:

| File | Change |
|---|---|
| `Forms/FrmMain.Web.cs` *(new)* | Viewport sizing, camera moves (rotate/pan/zoom about a pixel), off-screen render, native point and area picks, Undo/Redo/Regenerate without dialogs, allowlisted View toggles and lists, section view |
| `Controller.Web.cs` *(new)* | Section view at a plane with the user's section settings |
| `Rpc/RpcMethods/RpcWebMethod.cs` *(new)* | The `web` and `webinfo` methods behind the `web_app` tool |
| `Rpc/RpcOutputLog.cs` *(new)* | Numbered copy of the output window for the browser |
| `Rpc/RpcDispatcher.cs` | Registers `web` (serialized, UI thread where needed) and `webinfo` (answered while busy) |
| `Rpc/RpcRequest.cs` | `GetDouble` and `GetDoubleArray` |
| `Mcp/McpToolCatalog.cs` | The `web_app` tool |
| `Forms/FrmMain.cs` | One line: output lines also go to `RpcOutputLog` |

The file formats (`.ghp`/`.ghpm`/`.pmx`, `settings.json`), the stored schema (`Schema_Snapshot.txt`), the Python API
and the existing automation tools are unchanged.

---

## License and credits

Gearhead Mech Pro Web is part of Gearhead Mech Pro, based on code Copyright © 2016–2026 Matej Borovinšek and
contributors, licensed under the **GNU General Public License v3** ([LICENSE](LICENSE)). Offering the web edition to
users over a network is not "conveying" under the GPL v3. But if you distribute a build or an image, you must make the
corresponding source available under the GPL v3. The third-party components and their licenses are listed in
[README.Desktop.md](README.Desktop.md#license-and-credits) and [Licenses/](Licenses/). The software OpenGL
(Mesa3D, MIT) is downloaded by the operator and not shipped in this repository. CalculiX is © Guido Dhondt and Klaus
Wittig.
