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
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.Design;

namespace GearheadMechPro
{
    [PmxType(10305)]
    public class ExportFileProperties
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _fileName;
        [PmxKey(1)] private string _filter;


        // Properties                                                                                                               
        public string FileName { get { return _fileName; } set { _fileName = value; } }
        public string Filter { get { return _filter; } set { _filter = value; } }


        // Constructors                                                                                                             
        public ExportFileProperties(string fileName, string filter)
        {
            _fileName = fileName;
            _filter = filter;
        }


        // Methods                                                                                                                  
        
    }
}

