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
using System.Runtime.Serialization;

namespace CaeGlobals
{
    [PmxType(1028)]
    public class SelectionNodeInvert : SelectionNode
    {
        // Variables                                                                                                                


        // Properties                                                                                                               


        // Constructors                                                                                                             
        public SelectionNodeInvert()
            : base(vtkSelectOperation.Invert)
        {
        }
        public SelectionNodeInvert(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }


    }
}
