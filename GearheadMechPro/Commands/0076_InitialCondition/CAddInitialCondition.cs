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
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using GearheadMechPro;
using CaeModel;
using CaeMesh;
using CaeGlobals;
using GearheadMechPro.Python.Journal;


namespace GearheadMechPro.Commands
{
    [PmxType(10169)]
    class CAddInitialCondition : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private InitialCondition _initialCondition;


        // Constructor                                                                                                              
        public CAddInitialCondition(InitialCondition initialCondition)
            : base("Add initial condition")
        {
            _initialCondition = initialCondition.DeepClone();
        }


        // Methods                                                                                                                  
        [OnDeserialized]
        private void ConvertInitialVelocity(StreamingContext context)
        {
            if (_initialCondition is InitialVelocity initialVelocity) _initialCondition = initialVelocity.ToInitialTranslationalVelocity();
        }
        public override bool Execute(Controller receiver)
        {
            receiver.AddInitialCondition(_initialCondition.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonFieldEmitter.InitialCondition(writer, null, _initialCondition);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _initialCondition.ToString();
        }
    }
}
