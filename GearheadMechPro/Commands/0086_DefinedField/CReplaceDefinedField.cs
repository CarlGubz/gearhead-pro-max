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
    [PmxType(10210)]
    class CReplaceDefinedField : PreprocessCommand, IFileDependentCommand, ICommandWithDialog
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _stepName;
        [PmxKey(1)] private string _oldDefinedFieldName;
        [PmxKey(2)] private DefinedField _newDefinedField;


        // Properties                                                                                                               
        public string FileName
        {
            get
            {
                if (_newDefinedField is DefinedTemperature dt && dt.Type == DefinedTemperatureTypeEnum.FromFile) return dt.FileName;
                else return null;
            }
            set
            {
                if (_newDefinedField is DefinedTemperature dt && dt.Type == DefinedTemperatureTypeEnum.FromFile) dt.FileName = value;
            }
        }


        // Constructor                                                                                                              
        public CReplaceDefinedField(string stepName, string oldDefinedFieldName, DefinedField newDefinedField)
            : base("Edit defined field")
        {
            _stepName = stepName;
            _oldDefinedFieldName = oldDefinedFieldName;
            _newDefinedField = newDefinedField.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceDefinedField(_stepName, _oldDefinedFieldName, _newDefinedField.DeepClone());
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
            PythonOutputEmitter.DefinedField(writer, _stepName, _oldDefinedFieldName, _newDefinedField);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _stepName + ": " + _oldDefinedFieldName + ", " + _newDefinedField.ToString();
        }
    }
}
