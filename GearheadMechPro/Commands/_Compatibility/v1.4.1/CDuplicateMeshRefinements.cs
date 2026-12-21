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
    [PmxType(10272)]
    class CDuplicateMeshRefinements : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _meshRefinementNames;


        // Constructor                                                                                                              
        public CDuplicateMeshRefinements(string[] meshRefinementNames)
            : base("Duplicate mesh refinements")
        {
            _meshRefinementNames = meshRefinementNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.DuplicateMeshSetupItems(_meshRefinementNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.Duplicate(writer, "pmx.model.mesh.setup_items", _meshRefinementNames);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_meshRefinementNames);
        }
    }
}
