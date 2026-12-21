// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;
using MessagePack;

namespace CaeGlobals
{
    public interface IPmxFormatter
    {
        // Methods                                                                                                                  
        void WriteObject(ref MessagePackWriter writer, object value, PmxWriteContext context);
        object ReadObject(ref MessagePackReader reader, PmxReadContext context);
    }
}
