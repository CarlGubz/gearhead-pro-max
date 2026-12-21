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
using Calculix = FileInOut.Output.Calculix;
using System.Runtime.Serialization;


namespace GearheadMechPro.Commands
{
    [PmxType(10039)]
    class CSetCalculixUserKeywords : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private CaeGlobals.OrderedDictionary<int[], Calculix.CalculixUserKeyword> _userKeywords;   //ISerializable


        // Constructor                                                                                                              
        public CSetCalculixUserKeywords(CaeGlobals.OrderedDictionary<int[], Calculix.CalculixUserKeyword> userKeywords)
            : base("Set CalculiX user keywords")
        {
            _userKeywords = userKeywords.DeepClone();
        }
        public CSetCalculixUserKeywords(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
            foreach (SerializationEntry entry in info)
            {
                switch (entry.Name)
                {
                    case "_userKeywords":
                        if (entry.Value is Dictionary<int[], Calculix.CalculixUserKeyword> cukd)
                        {
                            // Compatibility for version v.0.5.1
                            cukd.OnDeserialization(null);
                            _userKeywords = new CaeGlobals.OrderedDictionary<int[], Calculix.CalculixUserKeyword>("User CalculiX keywords", cukd);
                        }
                        else if (entry.Value is CaeGlobals.OrderedDictionary<int[], Calculix.CalculixUserKeyword> cukod)
                            _userKeywords = cukod;
                        else if (entry.Value == null) _userKeywords = null;
                        else throw new NotSupportedException();
                        break;
                }
            }
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.SetCalculixUserKeywords(_userKeywords.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            List<string> pairs = new List<string>();
            foreach (var entry in _userKeywords)
            {
                pairs.Add("(" + PythonValueFormatter.List(entry.Key) + ", " +
                          PythonValueFormatter.Text(entry.Value.Data) + ")");
            }
            writer.Statement(writer.Call("pmx.model.keywords", "replace_user_keywords",
                                         "[" + string.Join(", ", pairs) + "]"));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _userKeywords.Count;
        }
    }
}
