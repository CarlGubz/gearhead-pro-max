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
    [PmxType(10149)]
    class CDuplicateSurfaceInteractions : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _surfaceInteractionNames;


        // Constructor                                                                                                              
        public CDuplicateSurfaceInteractions(string[] surfaceInteractionNames)
            : base("Duplicate surface interactions")
        {
            _surfaceInteractionNames = surfaceInteractionNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.DuplicateSurfaceInteractions(_surfaceInteractionNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.Duplicate(writer, "pmx.model.surface_interactions", _surfaceInteractionNames);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_surfaceInteractionNames);
        }
    }
}
