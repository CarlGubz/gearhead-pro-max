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
    [PmxType(10296)]
    class CExtractSurface : PreprocessCommand
    {
        // Variables
        [PmxKey(0)] private FaceOffset _surfaceExtraction;


        // Constructor
        public CExtractSurface(FaceOffset surfaceExtraction)
            : base("Extract surface")
        {
            _surfaceExtraction = surfaceExtraction.DeepClone();
        }


        // Methods
        public override bool Execute(Controller receiver)
        {
            receiver.OffsetFace(_surfaceExtraction.DeepClone());
            return true;
        }
        public override void ToPython(PythonJournalWriter writer)
        {
            string selection = PythonSelectionEmitter.Emit(writer, _surfaceExtraction.CreationData);
            writer.Statement(writer.Call("pmx.model.geometry.parts", "offset_face", selection,
                                         PythonValueFormatter.Number(_surfaceExtraction.Offset)));
            writer.CountEmittedCommand();
        }
        public override string GetCommandString()
        {
            int numOfSurfaces = _surfaceExtraction.CreationIds == null ? 0 : _surfaceExtraction.CreationIds.Length;
            return base.GetCommandString() + ": " + numOfSurfaces + " surfaces";
        }
    }
}
