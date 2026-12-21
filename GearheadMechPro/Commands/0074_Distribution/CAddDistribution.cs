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
using CaeGlobals;
using GearheadMechPro.Python.Journal;

namespace GearheadMechPro.Commands
{
    [PmxType(10161)]
    class CAddDistribution : PreprocessCommand, IFileDependentCommand, ICommandWithDialog
    {
        // Variables                                                                                                                
        [PmxKey(0)] private Distribution _distribution;


        // Properties                                                                                                               
        public string FileName
        {
            get { return _distribution is DistributionFromFile dff ? dff.FileName : null; }
            set { if (_distribution is DistributionFromFile dff) dff.FileName = value; }
        }


        // Constructor                                                                                                              
        public CAddDistribution(Distribution distribution)
            :base("Add distribution")
        {
            _distribution = distribution.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddDistribution(_distribution.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonFieldEmitter.Distribution(writer, null, _distribution);
        }
        // ICommandWithDialog
        public bool ExecuteWithDialog(Controller receiver)
        {
            if (FileName != null)
            {
                string fileName = receiver.GetFileNameToImport("Replace file: " + FileName, "Text files|*.txt|All files|*.*");
                if (fileName != null) FileName = fileName;
            }
            return Execute(receiver);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _distribution.ToString();
        }
    }
}
