// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

namespace CaeMesh
{
    /// <summary>
    /// Why two cells of a compound, each swept one way or left to tetrahedra, do not agree on a surface they share.
    /// </summary>
    public enum SweepCellConflictEnum
    {
        None,
        TargetSplitInside,
        TargetsMeet,
        CapAgainstWall,
        WallSidesDiffer,
        UnsortedSurface
    }
}
