// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

namespace CaeMesh.Sweep
{
    /// <summary>
    /// Gmsh element type ids, as returned by Gmsh.Model.Mesh.GetElementProperties.
    /// </summary>
    public enum GmshElementType
    {
        LinearBeam = 1,
        LinearTriangle = 2,
        LinearQuadrilateral = 3,
        LinearTetra = 4,
        LinearHexa = 5,
        LinearWedge = 6,
        LinearPyramid = 7
    }
}
