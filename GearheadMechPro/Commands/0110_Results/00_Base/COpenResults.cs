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

namespace GearheadMechPro.Commands
{
    [PmxType(10230)]
    class COpenResults : PostprocessCommand, IFileCommand, ICommandAsynchronous
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _jobName;


        // Properties                                                                                                               
        public string JobName { get { return _jobName; } }


        // Constructor                                                                                                              
        public COpenResults(string jobName)
            : base("Open results")
        {
            _jobName = jobName;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.OpenResults(_jobName);
            return true;
        }

        public bool ExecuteSynchronous(Controller receiver)
        {
            receiver.OpenResults(_jobName, false);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            writer.Statement(writer.Call("pmx.jobs", "open_results",
                                         PythonValueFormatter.Text(_jobName)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _jobName;
        }
    }
}
