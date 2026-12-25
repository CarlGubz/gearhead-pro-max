// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

namespace CaeGlobals;

/// <summary>
/// The one method of the desktop's CaeGlobals.Tools that the shared account sources (GearheadMechPro/Accounts, compiled
/// into this project) call: the folder a supabase.json is looked for in, which here is the folder of the web host.
/// </summary>
internal static class Tools
{
    public static string GetStartupPath() => AppContext.BaseDirectory;
}
