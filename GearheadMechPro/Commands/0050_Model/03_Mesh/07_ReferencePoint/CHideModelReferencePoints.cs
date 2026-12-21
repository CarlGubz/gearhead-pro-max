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
    [PmxType(10115)]
    class CHideModelReferencePoints : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _referencePoints;


        // Constructor                                                                                                              
        public CHideModelReferencePoints(string[] referencePoints)
            : base("Hide model reference points")
        {
            _referencePoints = referencePoints;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.HideModelReferencePoints(_referencePoints);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.reference_points", "hide", PythonValueFormatter.List(_referencePoints)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_referencePoints);
        }
    }
}
