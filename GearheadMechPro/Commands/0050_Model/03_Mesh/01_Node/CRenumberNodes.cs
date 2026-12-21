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
    [PmxType(10085)]
    class CRenumberNodes : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private int _startNodeId;


        // Constructor                                                                                                              
        public CRenumberNodes(int startNodeId)
            : base("Renumber nodes")
        {
            _startNodeId = startNodeId;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.RenumberNodes(_startNodeId);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.nodes", "renumber", PythonValueFormatter.Format(_startNodeId)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _startNodeId;
        }
    }
}
