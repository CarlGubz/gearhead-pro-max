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

namespace CaeGlobals
{
    public enum vtkSelectBy
    {
        // General
        Off,
        Default,        
        // Mesh based
        Id,
        Node,
        Element,
        Edge,
        Surface,
        EdgeAngle,
        SurfaceAngle,
        Part,
        // Geometry based
        Geometry,
        GeometryVertex,
        GeometryEdge,
        GeometrySurface,
        GeometryEdgeAngle,
        GeometrySurfaceAngle,
        GeometryPart,
        //
        Widget
    }
    // Has extension: IsGeometryBased
}
