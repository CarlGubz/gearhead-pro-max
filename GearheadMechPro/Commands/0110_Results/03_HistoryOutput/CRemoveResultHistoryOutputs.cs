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
    [PmxType(10264)]
    class CRemoveResultHistoryOutputs : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _resultHistoryOutputNames;


        // Constructor                                                                                                              
        public CRemoveResultHistoryOutputs(string[] resultHistoryOutputNames)
            :base("Remove result history outputs")
        {
            _resultHistoryOutputNames = resultHistoryOutputNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.RemoveResultHistoryOutputs(_resultHistoryOutputNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.results.history_outputs", "remove", PythonValueFormatter.List(_resultHistoryOutputNames)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {

            return base.GetCommandString() + GetArrayAsString(_resultHistoryOutputNames);
        }
    }
}
