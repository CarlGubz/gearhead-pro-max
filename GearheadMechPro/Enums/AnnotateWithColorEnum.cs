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
    [PmxType(10298)]
    [Flags]
    public enum AnnotateWithColorEnum
    {
        None = 1,
        FaceOrientation = 2,
        Parts = 4,
        Materials = 8,
        Sections = 16,
        SectionThicknesses = 32,
        ReferencePoints = 64,
        Constraints = 128,
        ContactPairs = 256,
        InitialConditions = 512,
        BoundaryConditions = 1024,
        Loads = 2048,
        DefinedFields = 4096,
        MeshTypes = 8192,
        ElementQuality = 16384,
        EdgeConnectivity = 32768
    }
}
