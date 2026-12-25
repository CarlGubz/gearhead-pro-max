// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

using CaeGlobals;
using System;
using System.IO;

namespace CaeMesh
{
    /// <summary>
    /// The work of a Gmsh run in a process of its own: GmshCaller.exe runs it, and so does the application when it is
    /// started with <see cref="Argument"/> first, which is how a Gmsh run goes on where Windows or a virus scanner
    /// refuses to start GmshCaller.exe.
    /// </summary>
    public static class GmshCallerCommand
    {
        /// <summary>The first argument that makes the application run Gmsh in place of opening its window.</summary>
        public const string Argument = "--gmsh-caller";

        /// <summary>
        /// Runs the Gmsh command of the arguments - the name of a Gmsh data file and a <see cref="GmshCommandEnum"/> -
        /// writes the output and any error to the standard streams and returns the exit code.
        /// </summary>
        public static int Run(string[] args)
        {
            string error = null;
            if (args.Length == 2)
            {
                string gmshDataFileName = args[0];
                if (File.Exists(gmshDataFileName))
                {
                    GmshData gmshData = Tools.LoadDumpFromFile<GmshData>(gmshDataFileName);
                    //
                    GmshAPI gmshAPI = new GmshAPI(gmshData, Console.WriteLine);
                    //
                    GmshCommandEnum command;
                    if (Enum.TryParse(args[1], out command))
                    {
                        if (command == GmshCommandEnum.Mesh) error = gmshAPI.CreateMesh();
                        else if (command == GmshCommandEnum.Defeature) error = gmshAPI.Defeature();
                        else error = "The Gmsh command " + args[1] + " is not supported.";
                    }
                    else error = "The Gmsh command " + args[1] + " is not supported.";
                }
            }
            else error = "A Gmsh data file name and a Gmsh command parameters must be specified as arguments.";
            //
            Console.Error.WriteLine(error);
            //
            if (error != null) return 1;
            else return 0;
        }
    }
}
