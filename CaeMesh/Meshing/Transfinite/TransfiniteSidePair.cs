// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;

namespace CaeMesh
{
    /// <summary>
    /// Two sides of a structured face that must carry the same number of elements, each a chain of edges, or the first
    /// Offset more than the second.
    /// </summary>
    public class TransfiniteSidePair
    {
        // Variables                                                                                                                
        public int FaceId;
        public int[] SideA;
        public int[] SideB;
        public int Offset;


        // Constructors                                                                                                             
        public TransfiniteSidePair(int faceId, int[] sideA, int[] sideB, int offset = 0)
        {
            FaceId = faceId;
            SideA = sideA;
            SideB = sideB;
            Offset = offset;
        }
    }
}
