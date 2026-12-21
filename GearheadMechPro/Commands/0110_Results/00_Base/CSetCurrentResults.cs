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
using CaeJob;
using GearheadMechPro.Forms;
using System.IO;

namespace GearheadMechPro.Commands
{
    [PmxType(10233)]
    class CSetCurrentResults : PostprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _resultsName;


        // Properties                                                                                                               
        public string ResultsName { get { return _resultsName; } }
        public string JobName { get { return Path.GetFileNameWithoutExtension(_resultsName); } }


        // Constructor                                                                                                              
        public CSetCurrentResults(string resultsName)
            : base("Set current results")
        {
            _resultsName = resultsName;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.SetCurrentResults(_resultsName);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Assign("pmx.results.current", PythonValueFormatter.Text(_resultsName));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _resultsName;
        }
    }
}
