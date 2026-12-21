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
    [PmxType(10209)]
    class CRemoveDefinedFields : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private string[] _definedFieldNames;

        // Constructor                                                                                                              
        public CRemoveDefinedFields(string stepName, string[] definedFieldNames)
            :base("Remove defined field")

        {
            _stepName = stepName;
            _definedFieldNames = definedFieldNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.RemoveDefinedFields(_stepName, _definedFieldNames);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.Remove(writer, PythonStepItemEmitter.GetCollection(_stepName, "defined_fields"), _definedFieldNames);
        }
        public override string GetCommandString()
        {

            return base.GetCommandString() + _stepName + ": " + GetArrayAsString(_definedFieldNames);
        }
    }
}
