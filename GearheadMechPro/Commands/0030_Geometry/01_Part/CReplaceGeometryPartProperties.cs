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
    [PmxType(10046)]
    class CReplaceGeometryPartProperties : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldPartName;
        [PmxKey(1)] private PartProperties _newPartProperties;


        // Constructor                                                                                                              
        public CReplaceGeometryPartProperties(string oldPartName, PartProperties newPartProperties)
            : base("Replace geometry part properties")
        {
            _oldPartName = oldPartName;
            _newPartProperties = newPartProperties; // it is a structue DeepCopy();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceGeometryPartProperties(_oldPartName, _newPartProperties);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonPartPropertiesEmitter.Emit(writer, "pmx.model.geometry.parts", _oldPartName, _newPartProperties, true);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldPartName + ", " + _newPartProperties.ToString();
        }
    }
}
