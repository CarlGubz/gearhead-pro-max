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
    [PmxType(10286)]
    class CDeleteStlPartFacesCommand : PreprocessCommand
    {
        // Variables                                                                                                                
        [PmxKey(0)] private GeometrySelection _geometrySelection;


        // Constructor                                                                                                              
        public CDeleteStlPartFacesCommand(GeometrySelection geometrySelection)
            : base("Delete stl part faces")
        {
            _geometrySelection = geometrySelection.DeepClone();
        }


        // Methods                                                                                                                  
        public override bool Execute(Controller receiver)
        {
            receiver.DeleteStlPartFaces(_geometrySelection.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            string selection = PythonSelectionEmitter.Emit(writer, _geometrySelection.CreationData);
            writer.Statement(writer.Call("pmx.model.geometry.parts", "delete_stl_faces", selection));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            return base.GetCommandString() + _geometrySelection.ToString();
        }
    }
}
