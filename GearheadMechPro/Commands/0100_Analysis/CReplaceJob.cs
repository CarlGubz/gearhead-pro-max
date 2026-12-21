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

namespace GearheadMechPro.Commands
{
    [PmxType(10229)]
    class CReplaceJob : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldJobName;
        [PmxKey(1)] private AnalysisJob _newJob;

        // Constructor                                                                                                              
        public CReplaceJob(string oldJobName, AnalysisJob newJob)
            : base("Edit analysis")
        {
            _oldJobName = oldJobName;
            _newJob = newJob.DeepClone();
            _newJob.ClearFileContents();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceJob(_oldJobName, _newJob.DeepClone());
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonJobEmitter.Replace(writer, _oldJobName, _newJob);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldJobName + ", " + _newJob.ToString();
        }
    }
}
