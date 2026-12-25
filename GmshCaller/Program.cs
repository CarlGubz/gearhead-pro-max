// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using CaeMesh;

namespace GmshCaller
{
    internal class Program
    {
        // The work is shared with the application, which runs it itself where this executable may not be started
        static int Main(string[] args)
        {
            return GmshCallerCommand.Run(args);
        }
    }
}
