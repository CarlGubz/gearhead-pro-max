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
using CaeResults;

namespace GearheadMechPro.Commands
{
    [PmxType(10259)]
    class CReplaceResultFieldOutput : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldResultFieldOutputName;
        [PmxKey(1)] private ResultFieldOutput _newResultFieldOutput;


        // Constructor                                                                                                              
        public CReplaceResultFieldOutput(string oldResultFieldOutputName, ResultFieldOutput newResultFieldOutput)
            : base("Edit result field output")
        {
            _oldResultFieldOutputName = oldResultFieldOutputName;
            _newResultFieldOutput = newResultFieldOutput.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceResultFieldOutput(_oldResultFieldOutputName, _newResultFieldOutput.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonResultOutputEmitter.FieldOutput(writer, _oldResultFieldOutputName, _newResultFieldOutput);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldResultFieldOutputName + ", " + _newResultFieldOutput.ToString();
        }
    }
}
