// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;

namespace APIs.Python
{
    public class PythonAPIException : Exception
    {
        // Constructors
        public PythonAPIException(string message)
            : base(message)
        {
        }
    }
}
