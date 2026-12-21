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
    [PmxType(10100)]
    class CAddNodeSet : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private FeNodeSet _nodeSet;


        // Constructor                                                                                                              
        public CAddNodeSet(FeNodeSet nodeSet)
            : base("Add node set")
        {
            _nodeSet = nodeSet.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddNodeSet(_nodeSet.DeepClone());
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.AddFromSelection(writer, "pmx.model.node_sets", _nodeSet, _nodeSet.CreationData);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _nodeSet.ToString();
        }
    }
}
