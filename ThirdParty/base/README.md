# Base folders

The four folders the application expects beside `GearheadMechPro.exe`, vendored so that every build has them. The
post-build event of `GearheadMechPro/GearheadMechPro.csproj` copies them into the output folder of every Debug and
Release build, so a release carries them too.

| Folder | Contents | Used by |
|---|---|---|
| `Models/` | Sample models (`.pmx`, `.inp`, `.STEP`, `.STL`, `.unv`) | File → Open and Import |
| `Solver/` | CalculiX 2.22 (`ccx_dynamic.exe`) with the Intel oneMKL 2022 and OpenMP runtime DLLs | Tools → Settings → Solver |
| `Python/` | Embedded Python 3.12.10 (`python312.dll`, `DLLs`, `Lib`) | Python script editor, `--script`, the Python API (`Globals.PythonDll`) |
| `Tools/` | `BidirectionalMeshConverter.exe`, `abqodb_to_ccxfrd.py` | Tools → Bidirectional Mesh Converter, `.odb` import |

## Source

Unmodified copies of the folders of the same names in the **PrePoMax v3.0.0** release (2 November 2026),
`https://prepomax.fs.um.si/Files/Downloads/PrePoMax%20v3.0.0.zip`, the newest released (non-dev) 3.x version when they
were added.

## Git LFS

The binaries here (`.dll`, `.exe`, `.pyd` and the large model files) are stored with Git LFS; see `.gitattributes`.
After a clone, run `git lfs pull` if they are small text pointer files. The build stops with a message when it finds
a pointer file in place of `Solver\ccx_dynamic.exe` or `Python\python312.dll`.

## Licenses

* CalculiX: GPL-2.0, see [Licenses/calculix](../../Licenses/calculix/NOTICE.md).
* Intel oneMKL and OpenMP runtime: Intel Simplified Software License, see [Licenses/intel](../../Licenses/intel/NOTICE.md).
  They must stay unmodified.
* Python: PSF License, see [Licenses/python](../../Licenses/python/LICENSE.txt); pip in `Python/Lib/site-packages`
  carries its own MIT license in its `dist-info` folder.
* Models and Tools: part of the PrePoMax v3.0.0 release, distributed under its GPL-3.0.

The build copies the license texts beside the binaries: `Solver\CalculiX-GPL-2.0.txt`,
`Solver\Intel-Simplified-Software-License.txt` and `Python\LICENSE.txt`.

## Updating

Replace a folder with the one of a newer PrePoMax release, update the version and source above and in
`Licenses/README.md`, and check the licenses of anything new.
