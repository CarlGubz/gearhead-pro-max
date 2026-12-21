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
    [PmxType(10065)]
    class CRegenerateCompoundParts : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _compoundPartNames;


        // Constructor                                                                                                              
        public CRegenerateCompoundParts(string[] compoundPartNames)
            : base("Regenerate compound parts")
        {
            _compoundPartNames = compoundPartNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.RegenerateCompoundParts(_compoundPartNames);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.geometry.parts", "regenerate_compound", PythonValueFormatter.List(_compoundPartNames)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_compoundPartNames);
        }
    }
}
