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
    [PmxType(10183)]
    class CPropagateHistoryOutput : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private string _historyOutputName;


        // Constructor                                                                                                              
        public CPropagateHistoryOutput(string stepName, string historyOutputName)
            : base("Propagate history output")
        {
            _stepName = stepName;
            _historyOutputName = historyOutputName;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.PropagateHistoryOutput(_stepName, _historyOutputName);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call(PythonStepItemEmitter.GetCollection(_stepName, "history_outputs"),
                                         "propagate", PythonValueFormatter.Text(_historyOutputName)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _stepName + ": " + _historyOutputName;
        }
    }
}
