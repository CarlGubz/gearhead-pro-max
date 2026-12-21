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

namespace GearheadMechPro
{
    /// <summary>
    /// What a geometry feature does with an edge that is picked. An edge can stand for the point it
    /// carries or for the direction it runs in, and only the operation knows which readings it accepts.
    /// </summary>
    public enum GeometryFeaturePointPickingEnum
    {
        None,
        PointOnly,
        PointOrEntity
    }
}
