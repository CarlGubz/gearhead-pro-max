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
    [PmxType(10252)]
    class CRemoveResultCoordinateSystems : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string[] _coordinateSystemNames;


        // Constructor                                                                                                              
        public CRemoveResultCoordinateSystems(string[] coordinateSystemNames)
            : base("Remove result coordinate systems")
        {
            _coordinateSystemNames = coordinateSystemNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.RemoveResultCoordinateSystems(_coordinateSystemNames);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call(PythonResultEmitter.CoordinateSystems, "remove", PythonValueFormatter.List(_coordinateSystemNames)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_coordinateSystemNames);
        }
    }
}
