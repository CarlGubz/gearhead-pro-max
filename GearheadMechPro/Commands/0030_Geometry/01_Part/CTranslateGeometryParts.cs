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
    [PmxType(10053)]
    class CTranslateGeometryParts : PreprocessCommand
    {
        // Variables
        [PmxKey(0)] private string[] _partNames;
        [PmxKey(1)] private double[] _translateVector;
        [PmxKey(2)] private int _numberOfCopies;


        // Constructor
        public CTranslateGeometryParts(string[] partNames, double[] translateVector, int numberOfCopies)
            : base("Translate geometry parts")
        {
            _partNames = partNames;
            _translateVector = translateVector;
            _numberOfCopies = numberOfCopies;
        }


        // Methods
        public override bool Execute(Controller receiver)
        {
            receiver.TranslateGeometryParts(_partNames, _translateVector, _numberOfCopies);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.model.geometry.parts", "translate", PythonValueFormatter.List(_partNames),
                                         PythonValueFormatter.List(_translateVector),
                                         "number_of_copies=" + PythonValueFormatter.Format(Math.Max(_numberOfCopies, 0))));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + GetArrayAsString(_partNames);
        }
    }
}
