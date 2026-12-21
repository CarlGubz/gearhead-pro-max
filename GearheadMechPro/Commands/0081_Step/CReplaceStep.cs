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
    [PmxType(10179)]
    class CReplaceStep : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldStepName;
        [PmxKey(1)] private Step _newStep;

        // Constructor                                                                                                              
        public CReplaceStep(string oldStepName, Step newStep)
            : base("Edit step")
        {
            _oldStepName = oldStepName;
            _newStep = newStep.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceStep(_oldStepName, _newStep.DeepClone());
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonStepEmitter.Replace(writer, _oldStepName, _newStep);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldStepName + ", " + _newStep.ToString();
        }
    }
}
