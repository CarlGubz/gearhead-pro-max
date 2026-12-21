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
    public class PmxStorageException : Exception
    {
        // Constructors                                                                                                             
        public PmxStorageException(string message)
            : base(message)
        {
        }
        public PmxStorageException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
