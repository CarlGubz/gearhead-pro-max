// Gearhead Pro Max - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using CaeGlobals;
using GearheadProMax.Python.Journal;
using CaeMesh;
using CaeModel;
using CaeResults;
using GearheadProMax;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GearheadProMax.Commands
{
    [PmxType(10260)]
    class CAddResultHistoryOutput : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private ResultHistoryOutput _resultHistoryOutput;
        
        
        // Properties                                                                                                               
        public ResultHistoryOutput ResultHistoryOutput
        {
            get { return _resultHistoryOutput; }
            set { _resultHistoryOutput = value; }
        }


        // Constructor                                                                                                              
        public CAddResultHistoryOutput(ResultHistoryOutput resultHistoryOutput)
            :base("Add result history output")
        {
            _resultHistoryOutput = resultHistoryOutput.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddResultHistoryOutput(_resultHistoryOutput.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonResultOutputEmitter.HistoryOutput(writer, null, _resultHistoryOutput);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _resultHistoryOutput.ToString();
        }
    }
}
