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
using System.ComponentModel;
using CaeGlobals;
using System.IO;
using DynamicTypeDescriptor;
using System.Drawing;

namespace GearheadMechPro
{
    [PmxType(10545)]
    public class UnitSystemSettings : ISettings
    {
        // Variables                                                                                                                
        [PmxKey(0)] private UnitSystemType _modelUnitSystemType;
        [PmxKey(1)] private UnitSystemType _resultsUnitSystemType;


        // Properties                                                                                                               
        public UnitSystemType ModelUnitSystemType
        {
            get { return _modelUnitSystemType; }
            set { _modelUnitSystemType = value; }
        }
        public UnitSystemType ResultsUnitSystemType
        {
            get { return _resultsUnitSystemType; }
            set { _resultsUnitSystemType = value; }
        }


        // Constructors                                                                                                             
        public UnitSystemSettings()
        {
            Reset();
            //
            _modelUnitSystemType = UnitSystemType.Undefined;
            _resultsUnitSystemType = UnitSystemType.Undefined;
        }


        // Methods                                                                                                                  
        public void CheckValues()
        {
        }
        public void Reset()
        {
        }

    }
}
