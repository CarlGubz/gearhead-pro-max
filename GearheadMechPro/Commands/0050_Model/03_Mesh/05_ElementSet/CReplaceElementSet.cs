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
    [PmxType(10108)]
    class CReplaceElementSet : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldElementSetName;
        [PmxKey(1)] private FeElementSet _newElementSet;

        // Constructor                                                                                                              
        public CReplaceElementSet(string oldElementSetName, FeElementSet newElementSet)
            : base("Edit element set")
        {
            _oldElementSetName = oldElementSetName;
            _newElementSet = newElementSet.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceElementSet(_oldElementSetName, _newElementSet.DeepClone(), true);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.ReplaceFromSelection(writer, "pmx.model.element_sets", _oldElementSetName, _newElementSet,
                                                        _newElementSet.CreationData);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldElementSetName + ", " + _newElementSet.ToString();
        }
    }
}
