// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CaeGlobals;

namespace CaeResults
{
    [PmxType(5032)]
    enum FrdFeDescriptorId
    {
        SolidLinearHexahedron = 1,
        SolidLinearWedge = 2,
        SolidLinearTetrahedron = 3,
        SolidParabolicHexahedron = 4,
        SolidParabolicWedge = 5,
        SolidParabolicTetrahedron = 6,
        ShellLinearTriangle = 7,
        ShellParabolicTriangle = 8,
        ShellLinearQuadrilateral = 9,
        ShellParabolicQuadrilateral = 10,
        //
        BeamLinear = 11
    }


}