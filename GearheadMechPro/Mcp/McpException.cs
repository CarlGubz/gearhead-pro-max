// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;

namespace GearheadMechPro.Mcp
{
    // Something the agent has to be told about rather than a failure of the endpoint itself: a tool
    // argument that is missing, a session it named that is not this one, Python that raised. Every
    // message here is written to be read by an agent that has to decide what to do next.
    public class McpException : Exception
    {
        // Constructors                                                                                                             
        public McpException(string message)
            : base(message)
        {
        }
    }
}
