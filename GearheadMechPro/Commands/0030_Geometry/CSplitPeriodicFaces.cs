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
    [PmxType(10068)]
    class CSplitPeriodicFaces : PreprocessCommand
    {
        // Variables
        [PmxKey(0)] private string[] _partNames;
        [PmxKey(1)] private int _numOfFaces;


        // Constructor
        public CSplitPeriodicFaces(string[] partNames, int numOfFaces)
            : base("Split periodic faces")
        {
            _partNames = partNames.ToArray();
            _numOfFaces = numOfFaces;
        }


        // Methods
        public override bool Execute(Controller receiver)
        {
            receiver.SplitPeriodicFaces(_partNames, _numOfFaces);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.geometry.parts", "split_periodic_faces", writer.Value(_partNames),
                _numOfFaces == 2 ? null : "number_of_faces=" + PythonValueFormatter.Format(_numOfFaces)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + string.Join(", ", _partNames);
        }
    }
}
