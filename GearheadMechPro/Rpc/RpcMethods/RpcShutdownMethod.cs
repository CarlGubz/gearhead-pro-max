// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using CaeGlobals;
using System;

namespace GearheadMechPro.Rpc
{
    // Stops the server. It closes the door an agent came through and nothing else - the application
    // stays open, because the user is sitting in front of it.
    public static class RpcShutdownMethod
    {
        // Variables                                                                                                                
        // The arguments the method takes; any other is refused before anything is done
        public static readonly string[] Parameters = { };


        // Static methods                                                                                                           
        public static string Execute(RpcRequest request, RpcServer server)
        {
            server.RequestStop();
            //
            JsonWriter writer = new JsonWriter();
            writer.BeginObject();
            writer.WriteValue("stopping", true);
            writer.EndObject();
            return writer.ToString();
        }
    }
}
