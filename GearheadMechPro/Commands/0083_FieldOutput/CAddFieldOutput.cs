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
    [PmxType(10186)]
    class CAddFieldOutput : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private FieldOutput _fieldOutput;


        // Constructor                                                                                                              
        public CAddFieldOutput(string stepName, FieldOutput fieldOutput)
            :base("Add field output")
        {
            _stepName = stepName;
            _fieldOutput = fieldOutput.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddFieldOutput(_stepName, _fieldOutput.DeepClone());
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonOutputEmitter.FieldOutput(writer, _stepName, null, _fieldOutput);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _stepName + ": " + _fieldOutput.ToString();
        }
    }
}
