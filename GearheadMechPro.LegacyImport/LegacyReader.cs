// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;
using System.IO;

namespace GearheadMechPro.LegacyImport
{
    // The entry to the files Gearhead Mech Pro wrote with the binary formatter before the storage payloads: the model data of a
    // .pmx file, a .pmh history, the settings and the material library. The application hands it to
    // CaeGlobals.ObjectSerializer.LegacyReader, which receives every stream that is not a storage payload.
    public static class LegacyReader
    {
        // Methods                                                                                                                  
        public static object Read(Stream stream)
        {
            return new LegacyObjectReader(RenamedTypeSerializationBinder.Instance).Read(stream);
        }
    }
}
