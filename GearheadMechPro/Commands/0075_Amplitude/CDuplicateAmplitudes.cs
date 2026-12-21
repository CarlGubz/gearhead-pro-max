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
    [PmxType(10166)]
    class CDuplicateAmplitudes : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _amplitudeNames;


        // Constructor                                                                                                              
        public CDuplicateAmplitudes(string[] amplitudeNames)
            : base("Duplicate amplitudes")
        {
            _amplitudeNames = amplitudeNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.DuplicateAmplitudes(_amplitudeNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonModelItemEmitter.Duplicate(writer, "pmx.model.amplitudes", _amplitudeNames);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_amplitudeNames);
        }
    }
}
