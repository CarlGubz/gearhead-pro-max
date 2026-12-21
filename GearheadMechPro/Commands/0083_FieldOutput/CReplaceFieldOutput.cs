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
    [PmxType(10190)]
    class CReplaceFieldOutput : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private string _oldFieldOutputName;
        [PmxKey(2)] private FieldOutput _newFieldOutput;


        // Constructor                                                                                                              
        public CReplaceFieldOutput(string stepName, string oldFieldOutputName, FieldOutput newFieldOutput)
            : base("Edit field output")
        {
            _stepName = stepName;
            _oldFieldOutputName = oldFieldOutputName;
            _newFieldOutput = newFieldOutput.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceFieldOutput(_stepName, _oldFieldOutputName, _newFieldOutput.DeepClone());
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonOutputEmitter.FieldOutput(writer, _stepName, _oldFieldOutputName, _newFieldOutput);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _stepName + ": " + _oldFieldOutputName + ", " + _newFieldOutput.ToString();
        }
    }
}
