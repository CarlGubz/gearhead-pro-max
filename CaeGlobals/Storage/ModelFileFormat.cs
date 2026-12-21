// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.IO;

namespace CaeGlobals
{
    // The model file types of Gearhead Mech Pro.
    //
    //   .ghp   Gearhead Mech Pro model - the native model file, and the type a new model is saved as.
    //   .ghpm  Gearhead Pro Max model  - the native file of the application under its former name. It is opened and
    //          saved in place as before, so existing files keep working.
    //   .pmx   PrePoMax model          - opened and saved for compatibility with PrePoMax.
    //   .pmh   command history (journal) - the same format as before.
    //
    // All three model types are the same PMX2 container (see PmxContainer), chunk for chunk; only the extension differs.
    // A .ghp file renamed to .ghpm or .pmx opens in Gearhead Pro Max or PrePoMax of the same file version, and the
    // other way round.
    //
    // Every check of the form "is this a model file" goes through this class, so a new model extension is added here
    // only.
    public static class ModelFileFormat
    {
        // Variables
        public const string ProductName = "Gearhead Mech Pro";
        public const string NativeExtension = ".ghp";
        public const string FormerNativeExtension = ".ghpm";
        public const string LegacyExtension = ".pmx";
        public const string HistoryExtension = ".pmh";
        //
        public const string NativeDescription = "Gearhead Mech Pro model";
        public const string FormerNativeDescription = "Gearhead Pro Max model";
        public const string LegacyDescription = "PrePoMax model";
        public const string HistoryDescription = "Gearhead Mech Pro history";
        // The ProgIDs the model extensions are registered under in Windows (see Tools\Register-GearheadFileTypes.ps1)
        public const string NativeProgId = "GearheadMechPro.Model";
        public const string FormerNativeProgId = "GearheadMechPro.GhpmModel";
        public const string LegacyProgId = "GearheadMechPro.PmxModel";
        // The model extensions in the order of the save dialog types: the native type first, so it is the default
        private static readonly string[] _saveExtensions = new string[]
        {
            NativeExtension, FormerNativeExtension, LegacyExtension
        };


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
        // .ghp, .ghpm or .pmx
        public static bool IsModelExtension(string extension)
        {
            extension = Normalize(extension);
            return extension == NativeExtension || extension == FormerNativeExtension || extension == LegacyExtension;
        }
        public static bool IsModelFile(string fileName)
        {
            return IsModelExtension(GetExtension(fileName));
        }
        // .ghp, .ghpm, .pmx or .pmh
        public static bool IsModelOrHistoryExtension(string extension)
        {
            extension = Normalize(extension);
            return IsModelExtension(extension) || extension == HistoryExtension;
        }
        // .ghp
        public static bool IsNativeFile(string fileName)
        {
            return GetExtension(fileName) == NativeExtension;
        }
        // .ghpm
        public static bool IsFormerNativeFile(string fileName)
        {
            return GetExtension(fileName) == FormerNativeExtension;
        }
        // .pmx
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
        // The file name with its extension replaced by the native one
        public static string ChangeToNativeExtension(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return fileName;
            return Path.ChangeExtension(fileName, NativeExtension);
        }
        // The one-based index of the save dialog type of a model file, or 0 for a file of no model type
        public static int GetSaveFilterIndex(string fileName)
        {
            string extension = GetExtension(fileName);
            int index = Array.IndexOf(_saveExtensions, extension);
            return index + 1;
        }
        // The extension of a one-based save dialog type index; the native extension for an index out of range
        public static string GetSaveExtension(int filterIndex)
        {
            if (filterIndex < 1 || filterIndex > _saveExtensions.Length) return NativeExtension;
            return _saveExtensions[filterIndex - 1];
        }
        // Dialog filters
        public static string NativeFilter { get { return GetFilter(NativeDescription, NativeExtension); } }
        public static string FormerNativeFilter { get { return GetFilter(FormerNativeDescription, FormerNativeExtension); } }
        public static string LegacyFilter { get { return GetFilter(LegacyDescription, LegacyExtension); } }
        public static string HistoryFilter { get { return GetFilter(HistoryDescription, HistoryExtension); } }
        public static string AllModelsFilter
        {
            get { return "All model files (" + ModelPatterns + ")|" + ModelPatterns; }
        }
        // The save dialog: one type for each entry of _saveExtensions, in the same order
        public static string SaveFilter { get { return NativeFilter + "|" + FormerNativeFilter + "|" + LegacyFilter; } }
        // The patterns of all model files, separated by ';' as a dialog wants them
        public static string ModelPatterns
        {
            get { return "*" + NativeExtension + ";*" + FormerNativeExtension + ";*" + LegacyExtension; }
        }
        // The patterns of all model and history files, separated by ';' as an open dialog wants them
        public static string ModelAndHistoryPatterns
        {
            get { return ModelPatterns + ";*" + HistoryExtension; }
        }
        //
        private static string GetFilter(string description, string extension)
        {
            return description + " (*" + extension + ")|*" + extension;
        }
    }
}
