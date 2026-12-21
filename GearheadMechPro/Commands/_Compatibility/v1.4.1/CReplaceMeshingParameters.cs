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
    [PmxType(10275)]
    class CReplaceMeshingParameters : PreprocessCommand, ICommandWithDialog
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldMeshingParametersName;
        [PmxKey(1)] private MeshingParameters _meshingParameters;


        // Constructor                                                                                                              
        public CReplaceMeshingParameters(string oldMeshingParametersName, MeshingParameters newMeshingParameters)
            : base("Edit meshing parameters")
        {
            _oldMeshingParametersName = oldMeshingParametersName;
            _meshingParameters = newMeshingParameters.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceMeshSetupItem(_oldMeshingParametersName, _meshingParameters.DeepClone());
            return true;
        }
        // ICommandWithDialog
        public bool ExecuteWithDialog(Controller receiver)
        {
            _meshingParameters = (MeshingParameters)receiver.EditMeshSetupItemByForm(_meshingParameters.DeepClone());
            return Execute(receiver);
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonMeshSetupEmitter.Emit(writer, _oldMeshingParametersName, _meshingParameters);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldMeshingParametersName + ", " + _meshingParameters.ToString();
        }
    }
}
