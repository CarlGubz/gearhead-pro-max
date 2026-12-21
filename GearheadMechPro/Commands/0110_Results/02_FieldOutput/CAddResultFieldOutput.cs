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
using CaeResults;

using GearheadMechPro.Python.Journal;

namespace GearheadMechPro.Commands
{
    [PmxType(10255)]
    class CAddResultFieldOutput : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private ResultFieldOutput _resultFieldOutput;


        // Constructor                                                                                                              
        public CAddResultFieldOutput(ResultFieldOutput resultFieldOutput)
            :base("Add result field output")
        {
            _resultFieldOutput = resultFieldOutput.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddResultFieldOutput(_resultFieldOutput.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonResultOutputEmitter.FieldOutput(writer, null, _resultFieldOutput);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _resultFieldOutput.ToString();
        }
    }
}
