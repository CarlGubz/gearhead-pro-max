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
    [PmxType(10133)]
    class CDuplicateMaterialOrientations : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _materialOrientationNames;


        // Constructor                                                                                                              
        public CDuplicateMaterialOrientations(string[] materialOrientationNames)
            : base("Duplicate material orientations")
        {
            _materialOrientationNames = materialOrientationNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.DuplicateMaterialOrientations(_materialOrientationNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.Duplicate(writer, "pmx.model.material_orientations", _materialOrientationNames);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_materialOrientationNames);
        }
    }
}
