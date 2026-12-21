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
using CaeGlobals;
using GearheadMechPro.Python.Journal;

namespace GearheadMechPro.Commands
{
    [PmxType(10191)]
    class CAddBC : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private BoundaryCondition _boundaryCondition;


        // Constructor                                                                                                              
        public CAddBC(string stepName, BoundaryCondition boundaryCondition)
            : base("Add BC")
        {
            _stepName = stepName;
            _boundaryCondition = boundaryCondition.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddBoundaryCondition(_stepName, _boundaryCondition.DeepClone());
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonBoundaryConditionEmitter.Add(writer, _stepName, _boundaryCondition);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _stepName + ": " + _boundaryCondition.ToString();
        }
    }
}
