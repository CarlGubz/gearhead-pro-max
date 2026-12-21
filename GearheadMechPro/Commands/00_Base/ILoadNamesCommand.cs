// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System;

namespace GearheadMechPro.Commands
{
    // A command that refers to existing loads of a step by their names
    public interface ILoadNamesCommand
    {
        // Properties                                                                                                               
        string StepName { get; }
        string[] LoadNames { get; set; }
    }
}
