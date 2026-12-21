# Intel oneMKL and Intel OpenMP runtime

The CalculiX solver in `Solver\` (vendored in `ThirdParty/base/Solver/`) loads these Intel runtime libraries, which
ship beside it unmodified, in binary form only:

| File | Product | Version |
|---|---|---|
| `mkl_core.2.dll`, `mkl_intel_thread.2.dll`, `mkl_rt.2.dll` | Intel® oneAPI Math Kernel Library | 2022.2.1 |
| `mkl_def.2.dll` | Intel® oneAPI Math Kernel Library | 2022.1.1 |
| `libiomp5md.dll` | Intel® OpenMP* Runtime Library | 20210428 |

Copyright 2022, Intel Corporation. Copyright (C) 1997-2021, Intel Corporation. All rights reserved.

They are redistributed under the Intel Simplified Software License (Version October 2022), in
[LICENSE.txt](LICENSE.txt). Intel lists oneMKL under this license on its "Licensing Information for Intel® Software
Development Tools" page; the text is Intel's PDF at https://cdrdv2.intel.com/v1/dl/getContent/749362. The license
permits redistribution without modification, so these files must never be changed, patched or re-signed.
