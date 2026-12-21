// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;


using GearheadMechPro.Python.Journal;
using CaeGlobals;

namespace GearheadMechPro.Commands
{
    [PmxType(10261)]
    class CDuplicateResultHistoryOutputs : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _resultHistoryOutputNames;


        // Constructor                                                                                                              
        public CDuplicateResultHistoryOutputs(string[] resultHistoryOutputNames)
            : base("Duplicate result history outputs")
        {
            _resultHistoryOutputNames = resultHistoryOutputNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.DuplicateResultHistoryOutputs(_resultHistoryOutputNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.results.history_outputs", "duplicate", PythonValueFormatter.List(_resultHistoryOutputNames)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_resultHistoryOutputNames);
        }
    }
}
