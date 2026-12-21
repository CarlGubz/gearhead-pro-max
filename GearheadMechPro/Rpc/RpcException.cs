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
    // A failure a handler wants reported with a particular JSON-RPC code. Anything else that reaches
    // the dispatcher is an internal error, because it was not foreseen.
    public class RpcException : CaeException
    {
        // Variables                                                                                                                
        private readonly int _code;


        // Properties                                                                                                               
        public int Code { get { return _code; } }


        // Constructors                                                                                                             
        public RpcException(int code, string message)
            : base(message)
        {
            _code = code;
        }
        public RpcException(int code, string message, Exception inner)
            : base(message, inner)
        {
            _code = code;
        }
    }
}
