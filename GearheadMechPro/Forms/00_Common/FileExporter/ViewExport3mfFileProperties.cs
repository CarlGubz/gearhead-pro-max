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
using GearheadMechPro.Forms;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Design;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace GearheadMechPro
{
    [PmxType(10307)]
    public class ViewExport3mfFileProperties : ViewExportFileProperties
    {
        // Variables                                                                                                                


        // Properties                                                                                                               
        [Category("Data")]
        [OrderedDisplayName(1, 10, "Edge thickness")]
        [Description("Enter the edge thickness ratio.")]
        [Id(2, 1)]
        public double EdgeThicknessRatio
        {
            get { return (_properties as Export3mfFileProperties).EdgeThicknessRatio; }
            set { (_properties as Export3mfFileProperties).EdgeThicknessRatio = value; }
        }


        // Constructors                                                                                                             
        public ViewExport3mfFileProperties(Export3mfFileProperties properties)
            : base(properties)
        {
        }


        // Methods                                                                                                                  


    }
}

