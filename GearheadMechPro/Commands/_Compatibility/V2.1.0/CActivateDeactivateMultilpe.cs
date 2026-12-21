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
    [PmxType(10277)]
    class CActivateDeactivateMultilpe : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private NamedClass[] _items;
        [PmxKey(1)] private bool _activate;
        [PmxKey(2)] private string[] _stepNames;


        // Constructor                                                                                                              
        public CActivateDeactivateMultilpe(NamedClass[] items, bool activate, string[] stepNames)
            : base("Activate/deactivate multiple")
        {
            _items = items.DeepClone();
            _activate = activate;
            _stepNames = stepNames;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ActivateDeactivateMultiple(_items.DeepClone(), _activate, _stepNames);
            return true;
        }

        public override void ToPython(PythonJournalWriter writer)
        {
            Dictionary<string, List<string>> namesByCollection = new Dictionary<string, List<string>>();
            for (int i = 0; i < _items.Length; i++)
            {
                string stepName = _stepNames != null && i < _stepNames.Length ? _stepNames[i] : null;
                string collection = PythonCollectionResolver.GetCollection(_items[i], stepName);
                if (!namesByCollection.ContainsKey(collection)) namesByCollection[collection] = new List<string>();
                namesByCollection[collection].Add(_items[i].Name);
            }
            foreach (var entry in namesByCollection)
            {
                writer.Statement(writer.Call(entry.Key, _activate ? "activate" : "deactivate",
                                             PythonValueFormatter.List(entry.Value)));
            }
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            string[] names = new string[_items.Length];
            for (int i = 0; i < names.Length; i++) names[i] = _items[i].Name;
            return base.GetCommandString() + GetArrayAsString(names);
        }
    }
}
