// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;

namespace CaeGlobals
{
    public static class PmxFormatterCache<T>
    {
        // Variables                                                                                                                
        public static readonly PmxFormatter<T> Formatter = (PmxFormatter<T>)PmxFormatterResolver.Create(typeof(T));
    }
}
