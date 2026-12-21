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
    [PmxType(10123)]
    class CReplaceModelCoordinateSystem : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldCoordinateSystemName;
        [PmxKey(1)] private CoordinateSystem _newCoordinateSystem;

        // Constructor                                                                                                              
        public CReplaceModelCoordinateSystem(string oldCoordinateSystemName, CoordinateSystem newCoordinateSystem)
            : base("Edit model coordinate system")
        {
            _oldCoordinateSystemName = oldCoordinateSystemName;
            _newCoordinateSystem = newCoordinateSystem.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceModelCoordinateSystem(_oldCoordinateSystemName, _newCoordinateSystem.DeepClone(), true);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonFieldEmitter.CoordinateSystem(writer, _oldCoordinateSystemName, _newCoordinateSystem);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldCoordinateSystemName + ", " + _newCoordinateSystem.ToString();
        }
    }
}
