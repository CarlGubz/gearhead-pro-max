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

using GearheadMechPro.Python.Journal;
using CaeGlobals;

namespace GearheadMechPro.Commands
{
    [PmxType(10195)]
    class CRemoveBCs : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private string[] _boundaryConditionNames;

        // Constructor                                                                                                              
        public CRemoveBCs(string stepName, string[] boundaryConditionNames)
            :base("Remove BCs")
        {
            _stepName = stepName;
            _boundaryConditionNames = boundaryConditionNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.RemoveBoundaryConditions(_stepName, _boundaryConditionNames);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.Remove(writer, "pmx.model.steps[" + PythonValueFormatter.Text(_stepName) + "].bcs", _boundaryConditionNames);
        }
        public override string GetCommandString()
        {

            return base.GetCommandString() + _stepName + ": " + GetArrayAsString(_boundaryConditionNames);
        }
    }
}
