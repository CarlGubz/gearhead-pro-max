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
    [PmxType(10263)]
    class CRemoveResultHistoryFields : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _historyResultSetName;
        [PmxKey(1)] private string[] _historyResultFieldNames;
        

        // Constructor                                                                                                              
        public CRemoveResultHistoryFields(string historyResultSetName, string[] historyResultFieldNames)
            :base("Remove result history output fields")
        {
            _historyResultSetName = historyResultSetName;
            _historyResultFieldNames = historyResultFieldNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.RemoveResultHistoryFields(_historyResultSetName, _historyResultFieldNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.results.history_outputs", "remove_fields",
                                         PythonValueFormatter.Text(_historyResultSetName),
                                         PythonValueFormatter.List(_historyResultFieldNames)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {

            return base.GetCommandString() + _historyResultSetName + ", " + GetArrayAsString(_historyResultFieldNames);
        }
    }
}
