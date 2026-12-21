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
    [PmxType(10212)]
    class CAddParameter : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private EquationParameter _parameter;


        // Constructor                                                                                                              
        public CAddParameter(EquationParameter parameter)
            : base("Add parameter")
        {
            _parameter = parameter.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddParameter(_parameter.DeepClone());
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonParameterEmitter.Add(writer, _parameter);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _parameter.ToString();
        }
    }
}
