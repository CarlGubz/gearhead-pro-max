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
    [PmxType(10070)]
    class CAddMeshSetupItem : PreprocessCommand, ICommandWithDialog
    {
        // Variables                                                                                                                
        [PmxKey(0)] private MeshSetupItem _meshSetupItem;


        // Properties                                                                                                               
        public MeshSetupItem MeshSetupItem { get { return _meshSetupItem; } set { _meshSetupItem = value; } }


        // Constructor                                                                                                              
        public CAddMeshSetupItem(MeshSetupItem meshSetupItem)
            : base("Add mesh setup item")
        {
            _meshSetupItem = meshSetupItem.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.AddMeshSetupItem(_meshSetupItem.DeepClone());
            return true;
        }
        // ICommandWithDialog
        public bool ExecuteWithDialog(Controller receiver)
        {
            _meshSetupItem = receiver.EditMeshSetupItemByForm(_meshSetupItem.DeepClone());
            return Execute(receiver);
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonMeshSetupEmitter.Emit(writer, null, _meshSetupItem);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _meshSetupItem.ToString();
        }
    }
}
