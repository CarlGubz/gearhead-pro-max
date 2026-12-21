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
using CaeGlobals;
using GearheadMechPro.Python.Journal;

namespace GearheadMechPro.Commands
{
    [PmxType(10165)]
    class CAddAmplitude : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private Amplitude _amplitude;


        // Constructor                                                                                                              
        public CAddAmplitude(Amplitude amplitude)
            :base("Add amplitude")
        {
            _amplitude = amplitude.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddAmplitude(_amplitude.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonFieldEmitter.Amplitude(writer, null, _amplitude);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _amplitude.ToString();
        }
    }
}
