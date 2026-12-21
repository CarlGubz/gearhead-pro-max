// Gearhead Pro Max - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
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
using GearheadProMax;
using CaeModel;
using CaeMesh;
using CaeGlobals;
using GearheadProMax.Python.Journal;
using System.Runtime.Serialization;

namespace GearheadProMax.Commands
{
    [PmxType(10182)]
    class CDuplicateHistoryOutputs : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private string[] _historyOutputNames;


        // Constructor                                                                                                              
        public CDuplicateHistoryOutputs(string stepName, string[] historyOutputNames)
            :base("Duplicate history outputs")
        {
            _stepName = stepName;
            _historyOutputNames = historyOutputNames;
        }
       

        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.DuplicateHistoryOutputs(_stepName, _historyOutputNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.Duplicate(writer, PythonStepItemEmitter.GetCollection(_stepName, "history_outputs"), _historyOutputNames);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _stepName + ": " + GetArrayAsString(_historyOutputNames);
        }
    }
}
