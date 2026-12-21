// Gearhead Pro Max - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Pro Max fork

using System;
using System.IO;

namespace CaeGlobals
{
    // The model file types of Gearhead Pro Max.
    //
    //   .ghpm  Gearhead Pro Max model - the native model file. It is the same PMX2 container (see PmxContainer) as a
    //          .pmx file, chunk for chunk, so the two are fully interchangeable: Gearhead Pro Max opens and saves both,
    //          and a .ghpm file renamed to .pmx opens in PrePoMax of the same version.
    //   .pmx   PrePoMax model - the same format, opened and saved for compatibility.
    //   .pmh   command history (journal) - the same format as before.
    //
    // Every check of the form "is this a model file" goes through this class, so a new model extension is added here
    // only.
    public static class ModelFileFormat
    {
        // Variables
        public const string ProductName = "Gearhead Pro Max";
        public const string NativeExtension = ".ghpm";
        public const string LegacyExtension = ".pmx";
        public const string HistoryExtension = ".pmh";
        //
        public const string NativeDescription = "Gearhead Pro Max model";
        public const string LegacyDescription = "PrePoMax model";
        public const string HistoryDescription = "Gearhead Pro Max history";
        // The ProgID the native extension is registered under in Windows
        public const string NativeProgId = "GearheadProMax.Model";
        public const string LegacyProgId = "GearheadProMax.PmxModel";


        // Methods
        private static string Normalize(string extension)
        {
            if (string.IsNullOrEmpty(extension)) return "";
            extension = extension.Trim().ToLowerInvariant();
            if (!extension.StartsWith(".")) extension = "." + extension;
            return extension;
        }
        private static string GetExtension(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "";
            return Normalize(Path.GetExtension(fileName));
        }
        // .ghpm or .pmx
        public static bool IsModelExtension(string extension)
        {
            extension = Normalize(extension);
            return extension == NativeExtension || extension == LegacyExtension;
        }
        public static bool IsModelFile(string fileName)
        {
            return IsModelExtension(GetExtension(fileName));
        }
        // .ghpm, .pmx or .pmh
        public static bool IsModelOrHistoryExtension(string extension)
        {
            extension = Normalize(extension);
            return IsModelExtension(extension) || extension == HistoryExtension;
        }
        public static bool IsNativeFile(string fileName)
        {
            return GetExtension(fileName) == NativeExtension;
        }
        public static bool IsLegacyFile(string fileName)
        {
            return GetExtension(fileName) == LegacyExtension;
        }
        // A model file name with the native extension, unless it already names a model file type
        public static string EnsureModelExtension(string fileName)
        {
            if (string.IsNullOrEmpty(fileName) || IsModelFile(fileName)) return fileName;
            return fileName + NativeExtension;
        }
        // Dialog filters
        public static string NativeFilter { get { return NativeDescription + " (*" + NativeExtension + ")|*" + NativeExtension; } }
        public static string LegacyFilter { get { return LegacyDescription + " (*" + LegacyExtension + ")|*" + LegacyExtension; } }
        public static string HistoryFilter { get { return HistoryDescription + " (*" + HistoryExtension + ")|*" + HistoryExtension; } }
        public static string AllModelsFilter
        {
            get
            {
                return "All model files (*" + NativeExtension + ";*" + LegacyExtension + ")|*" + NativeExtension + ";*" +
                       LegacyExtension;
            }
        }
        // The save dialog: the native type first, so it is the default; the Gearhead Pro Max type second
        public static string SaveFilter { get { return NativeFilter + "|" + LegacyFilter; } }
        // The patterns of all model and history files, separated by ';' as an open dialog wants them
        public static string ModelAndHistoryPatterns
        {
            get { return "*" + NativeExtension + ";*" + LegacyExtension + ";*" + HistoryExtension; }
        }
    }
}
