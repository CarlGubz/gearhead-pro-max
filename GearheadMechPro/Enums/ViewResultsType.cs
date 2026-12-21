// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;
using CaeGlobals;

namespace GearheadMechPro
{
    [PmxType(10302)]
    public enum ViewResultsTypeEnum
    {
        Undeformed,
        Deformed,
        ColorContours,
        VectorPlot,
        TensorPlot
    }
}
