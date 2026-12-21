// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;
using System.Runtime.Serialization;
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
    [PmxType(10227)]
    class CPrepareAndRunJob : AnalysisCommand, ICommandAsynchronous
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _jobName;
        [PmxKey(1)] private bool _onlyCheckModel;
        [PmxKey(2)] [OptionalField] private int _timeoutMilliseconds;


        // Properties                                                                                                               
        public string JobName { get { return _jobName; } }


        // Constructor                                                                                                              
        public CPrepareAndRunJob(string jobName, bool onlyCheckModel, int timeoutMilliseconds = 0)
            : base("Run analysis")
        {
            _jobName = jobName;
            _onlyCheckModel = onlyCheckModel;
            _timeoutMilliseconds = timeoutMilliseconds;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            return receiver.PrepareAndRunJob(_jobName, _onlyCheckModel, true, _timeoutMilliseconds);
            //return true;
        }
        public bool ExecuteSynchronous(Controller receiver)
        {
            return receiver.PrepareAndRunJob(_jobName, _onlyCheckModel, false, _timeoutMilliseconds);
            //return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonJobEmitter.Run(writer, _jobName, _onlyCheckModel, _timeoutMilliseconds);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _jobName.ToString();
        }
    }
}
