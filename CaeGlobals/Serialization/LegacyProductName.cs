// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System.Text.RegularExpressions;

namespace CaeGlobals
{
    // Files written before the application was renamed name its assembly and namespace by a former product name, as
    // in "FormerName.Commands.CClear, FormerName". Every reader that resolves a stored type name passes it through Map,
    // so those files keep opening. The former names are kept here only for that purpose.
    public static class LegacyProductName
    {
        // Variables
        // The names the application had before, oldest first: PrePoMax, then Gearhead Pro Max
        public static readonly string[] FormerNames = new string[] { "PrePoMax", "GearheadProMax" };
        public const string CurrentName = "GearheadMechPro";
        // A former name as a whole namespace or assembly name: not part of a longer identifier, and followed by the
        // end, a namespace dot, an assembly separator or the end of a generic argument
        private static readonly Regex _formerName =
            new Regex(@"(?<![A-Za-z0-9_])(?:" + string.Join("|", FormerNames) + @")(?=$|[.,\]\s])",
                      RegexOptions.CultureInvariant);
        // The version, culture and key after the name of the application's assembly, as in "GearheadMechPro, Version=3.0.0.0,
        // Culture=neutral, PublicKeyToken=null"
        private static readonly Regex _assemblyVersion =
            new Regex(@"(?<![A-Za-z0-9_.])(" + CurrentName + @"), Version=[0-9.]+(?:, Culture=[^,\]]+)?" +
                      @"(?:, PublicKeyToken=[^,\]]+)?", RegexOptions.CultureInvariant);


        // Methods
        // Returns the type or assembly name with every former product name replaced, or the name itself. The version of the
        // application's assembly is left out: .NET does not resolve a name that asks for a higher version than the one that
        // runs, and the files of the former versions (up to 3.1.4) ask for a higher one than 1.1.0
        public static string Map(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            if (ContainsFormerName(name)) name = _formerName.Replace(name, CurrentName);
            return _assemblyVersion.Replace(name, "$1");
        }
        private static bool ContainsFormerName(string name)
        {
            foreach (var formerName in FormerNames)
            {
                if (name.IndexOf(formerName, System.StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }
    }
}
