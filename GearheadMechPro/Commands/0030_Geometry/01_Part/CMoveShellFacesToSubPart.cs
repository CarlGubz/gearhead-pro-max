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
    [PmxType(10552)]
    class CMoveShellFacesToSubPart : PreprocessCommand
    {
        // Variables
        [PmxKey(0)] private GeometrySelection _geometrySelection;
        [PmxKey(1)] private string _subPartName;


        // Constructor
        public CMoveShellFacesToSubPart(GeometrySelection geometrySelection, string subPartName)
            : base("Move faces to sub-part")
        {
            _geometrySelection = geometrySelection.DeepClone();
            _subPartName = subPartName;
        }


        // Methods
        public override bool Execute(Controller receiver)
        {
            receiver.MoveShellFacesToSubPart(_geometrySelection.DeepClone(), _subPartName);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            string selection = PythonSelectionEmitter.Emit(writer, _geometrySelection.CreationData);
            writer.Statement(writer.Call("pmx.model.geometry.parts", "move_faces_to_sub_part", selection,
                                         writer.Value(_subPartName)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            string target = string.IsNullOrEmpty(_subPartName) ? "part" : _subPartName;
            return base.GetCommandString() + _geometrySelection.ToString() + " -> " + target;
        }
    }
}
