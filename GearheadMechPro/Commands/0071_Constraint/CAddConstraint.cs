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
    [PmxType(10140)]
    class CAddConstraint : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private Constraint _constraint;
        [PmxKey(1)] private bool _update;


        // Constructor                                                                                                              
        public CAddConstraint(Constraint constraint, bool update)
            : base("Add constraint")
        {
            _constraint = constraint.DeepClone();
            _update = update;
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddConstraint(_constraint.DeepClone(), _update);
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonInteractionEmitter.Constraint(writer, null, _constraint);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _constraint.ToString();
        }
    }
}
