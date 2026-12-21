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
    [PmxType(10205)]
    class CAddDefinedField : PreprocessCommand, IFileDependentCommand, ICommandWithDialog
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private DefinedField _definedField;


        // Properties                                                                                                               
        public string FileName
        {
            get
            {
                if (_definedField is DefinedTemperature dt && dt.Type == DefinedTemperatureTypeEnum.FromFile) return dt.FileName;
                else return null;
            }
            set
            {
                if (_definedField is DefinedTemperature dt && dt.Type == DefinedTemperatureTypeEnum.FromFile) dt.FileName = value;
            }
        }


        // Constructor                                                                                                              
        public CAddDefinedField(string stepName, DefinedField definedField)
            :base("Add defined field")
        {
            _stepName = stepName;
            _definedField = definedField.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddDefinedField(_stepName, _definedField.DeepClone());
            return true;
        }
        // ICommandWithDialog
        public bool ExecuteWithDialog(Controller receiver)
        {
            if (FileName != null)
            {
                string fileName = receiver.GetFileNameToImport("Replace file: " + FileName, "Calculix result files|*.frd");
                if (fileName != null) FileName = fileName;
            }
            return Execute(receiver);
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            PythonOutputEmitter.DefinedField(writer, _stepName, null, _definedField);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _stepName + ": " + _definedField.ToString();
        }
    }
}
