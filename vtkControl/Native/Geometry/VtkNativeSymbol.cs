// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

namespace vtkControl.Native
{
    // Mirrors vtkn_symbol of vtkNativeGeometry.h: the symbols of the AddOriented* methods and AddSphereActor
    public enum VtkNativeSymbol
    {
        Sphere = 0,
        DisplacementCone = 1,
        Cone = 2,
        RotationalConstraint = 3,
        Joint = 4,
        Arrow = 5,
        DoubleArrow = 6,
        Spring = 7,
        Thermo = 8,
        Flux = 9
    }
}
