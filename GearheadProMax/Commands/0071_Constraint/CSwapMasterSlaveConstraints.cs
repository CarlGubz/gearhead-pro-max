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


namespace GearheadProMax.Commands
{
    [PmxType(10147)]
    class CSwapMasterSlaveConstraints : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _constraintNames;


        // Constructor                                                                                                              
        public CSwapMasterSlaveConstraints(string[] constraintNames)
            : base("Swap master/slave constraints")
        {
            _constraintNames = constraintNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.SwapMasterSlaveConstraints(_constraintNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.constraints", "swap_master_slave", PythonValueFormatter.List(_constraintNames)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_constraintNames);
        }
    }
}
