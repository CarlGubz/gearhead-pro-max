// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using CaeGlobals;
using CaeMesh;
using CaeResults;
using DynamicTypeDescriptor;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GearheadMechPro
{
    [PmxType(10304)]
    public class Export3mfFileProperties : ExportFileProperties
    {
        // Variables                                                                                                                
        public static readonly string DefaultFileName = "Model.3mf";
        public static readonly string DefaultFilter = "3D Manufacturing Format (*.3mf)|*.3mf";
        [PmxKey(0)] private double _edgeThicknessRatio;


        // Properties                                                                                                               
        public double EdgeThicknessRatio { get { return _edgeThicknessRatio; } set { _edgeThicknessRatio = value; } }


        // Constructors                                                                                                             
        public Export3mfFileProperties()
            :base(DefaultFileName, DefaultFilter)
        {
            _edgeThicknessRatio = 1;
        }


        // Methods                                                                                                                  
        
    }
}
