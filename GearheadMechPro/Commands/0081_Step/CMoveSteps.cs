// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej BorovinĹˇek (GPLv3)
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
    [PmxType(10177)]
    class CMoveSteps : PreprocessCommand
    {
        // Variables
        [PmxKey(0)] private string[] _stepNames;
        [PmxKey(1)] private int _targetIndex;


        // Constructor
        public CMoveSteps(string[] stepNames, int targetIndex)
            : base("Move steps")
        {
            if (stepNames == null) throw new ArgumentNullException("stepNames");
            _stepNames = (string[])stepNames.Clone();
            _targetIndex = targetIndex;
        }


        // Methods
        public override bool Execute(Controller receiver)
        {
            receiver.MoveSteps(_stepNames, _targetIndex);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.steps", "move", PythonValueFormatter.List(_stepNames),
                                         PythonValueFormatter.Format(_targetIndex)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_stepNames) +
                   " to position " + (_targetIndex + 1).ToString();
        }
    }
}