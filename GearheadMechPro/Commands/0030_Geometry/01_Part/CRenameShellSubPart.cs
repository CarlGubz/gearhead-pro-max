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
    [PmxType(10553)]
    class CRenameShellSubPart : PreprocessCommand
    {
        // Variables
        [PmxKey(0)] private string _partName;
        [PmxKey(1)] private string _oldSubPartName;
        [PmxKey(2)] private string _newSubPartName;


        // Constructor
        public CRenameShellSubPart(string partName, string oldSubPartName, string newSubPartName)
            : base("Rename sub-part")
        {
            _partName = partName;
            _oldSubPartName = oldSubPartName;
            _newSubPartName = newSubPartName;
        }


        // Methods
        public override bool Execute(Controller receiver)
        {
            receiver.RenameShellSubPart(_partName, _oldSubPartName, _newSubPartName);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.geometry.parts", "rename_shell_sub_part",
                                         writer.Value(_partName), writer.Value(_oldSubPartName),
                                         writer.Value(_newSubPartName)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _partName + ": " + _oldSubPartName + " -> " + _newSubPartName;
        }
    }
}
