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
    [PmxType(10139)]
    class CReplaceSection : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldSectionName;
        [PmxKey(1)] private Section _newSection;


        // Constructor                                                                                                              
        public CReplaceSection(string oldSectionName, Section newSection)
            : base("Edit section")
        {
            _oldSectionName = oldSectionName;
            _newSection = newSection.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceSection(_oldSectionName, _newSection.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonSectionEmitter.Replace(writer, _oldSectionName, _newSection);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldSectionName + ", " + _newSection.ToString();
        }
    }
}
