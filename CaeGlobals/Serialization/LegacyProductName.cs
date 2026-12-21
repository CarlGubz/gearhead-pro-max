// Gearhead Pro Max - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using System.Text.RegularExpressions;

namespace CaeGlobals
{
    // Files written before the application was renamed name its assembly and namespace by the former product name, as
    // in "FormerName.Commands.CClear, FormerName". Every reader that resolves a stored type name passes it through Map,
    // so those files keep opening. The former name is kept here only for that purpose.
    public static class LegacyProductName
    {
        // Variables
        public const string FormerName = "PrePoMax";
        public const string CurrentName = "GearheadProMax";
        // The former name as a whole namespace or assembly name: not part of a longer identifier, and followed by the
        // end, a namespace dot, an assembly separator or the end of a generic argument
        private static readonly Regex _formerName =
            new Regex(@"(?<![A-Za-z0-9_])" + FormerName + @"(?=$|[.,\]\s])", RegexOptions.CultureInvariant);


        // Methods
        // Returns the type or assembly name with the former product name replaced, or the name itself
        public static string Map(string name)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOf(FormerName, System.StringComparison.Ordinal) < 0) return name;
            return _formerName.Replace(name, CurrentName);
        }
    }
}
