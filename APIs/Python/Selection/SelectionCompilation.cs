// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

namespace APIs.Python
{
    internal class SelectionCompilation
    {
        // Properties
        public CaeGlobals.Selection Selection { get; private set; }
        public int[] Ids { get; private set; }


        // Constructors
        public SelectionCompilation(CaeGlobals.Selection selection, int[] ids)
        {
            Selection = selection;
            Ids = ids;
        }
    }
}
