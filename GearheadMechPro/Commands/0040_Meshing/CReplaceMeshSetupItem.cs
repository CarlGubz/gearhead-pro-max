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
    [PmxType(10076)]
    class CReplaceMeshSetupItem : PreprocessCommand, ICommandWithDialog
    {
        // Variables                                                                                                                
        [PmxKey(0)] private string _oldMeshSetupItemName;
        [PmxKey(1)] private MeshSetupItem _meshSetupItem;


        // Properties                                                                                                               
        public MeshSetupItem MeshSetupItem { get { return _meshSetupItem; } set { _meshSetupItem = value; } }


        // Constructor                                                                                                              
        public CReplaceMeshSetupItem(string oldMeshSetupItemName, MeshSetupItem newMeshSetupItem)
            : base("Edit mesh setup item")
        {
            _oldMeshSetupItemName = oldMeshSetupItemName;
            _meshSetupItem = newMeshSetupItem.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.ReplaceMeshSetupItem(_oldMeshSetupItemName, _meshSetupItem.DeepClone());
            return true;
        }
        // ICommandWithDialog
        public bool ExecuteWithDialog(Controller receiver)
        {
            if (_meshSetupItem is MeshSetupItem msi) _meshSetupItem = receiver.EditMeshSetupItemByForm(msi.DeepClone());
            else throw new NotSupportedException("MeshSetupItemTypeException");
            //
            return Execute(receiver);
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            PythonMeshSetupEmitter.Emit(writer, _oldMeshSetupItemName, _meshSetupItem);
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _oldMeshSetupItemName + ", " + _meshSetupItem.ToString();
        }
    }
}
