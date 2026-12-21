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
using GearheadMechPro;
using CaeModel;
using CaeMesh;
using CaeGlobals;
using GearheadMechPro.Python.Journal;


namespace GearheadMechPro.Commands
{
    [PmxType(10119)]
    class CAddModelCoordinateSystem : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private CoordinateSystem _coordinateSystem;


        // Constructor                                                                                                              
        public CAddModelCoordinateSystem(CoordinateSystem coordinateSystem)
            : base("Add model coordinate system")
        {
            _coordinateSystem = coordinateSystem.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddModelCoordinateSystem(_coordinateSystem.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonFieldEmitter.CoordinateSystem(writer, null, _coordinateSystem);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _coordinateSystem.ToString();
        }
    }
}
