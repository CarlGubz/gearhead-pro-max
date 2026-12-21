// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Text.Json;
using System.Text.Json.Nodes;

namespace GearheadMechPro.Web.Workers;

/// <summary>
/// Writes the settings.json a worker is started with (--settings). Gearhead Mech Pro reads every section of the
/// file on its own and keeps the defaults of a section it does not find, so the file holds the template the
/// administrator chose (or the user's own settings), with the sections the web host must decide written over it:
/// the automation endpoint (port, token, read only), the solver (CalculiX, processors, work directory) and the
/// window (a normal window, so the off-screen viewport can be sized to the browser canvas).
/// </summary>
public static class WorkerSettingsWriter
{
    // The stored type numbers of the settings sections (Schema_Snapshot.txt), for a section the template lacks
    private const int GeneralType = 10529;
    private const int SolverType = 10543;
    private const int AutomationType = 10525;

    public sealed record WorkerSettings(int Port, string Token, bool ReadOnly, int RequestTimeoutSeconds,
                                        string WorkDirectory, string? CalculixExecutable, int NumberOfCpus);

    public static JsonObject LoadTemplate(string? templatePath)
    {
        if (string.IsNullOrEmpty(templatePath) || !File.Exists(templatePath)) return new JsonObject();
        try
        {
            string text = File.ReadAllText(templatePath);
            return JsonNode.Parse(text, documentOptions: new JsonDocumentOptions
                   {
                       CommentHandling = JsonCommentHandling.Skip,
                       AllowTrailingCommas = true
                   }) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            return new JsonObject();
        }
    }

    /// <summary>Applies the user's own settings (a subset of sections) over the template.</summary>
    public static void Merge(JsonObject target, JsonObject? overrides)
    {
        if (overrides == null) return;
        foreach (KeyValuePair<string, JsonNode?> section in overrides)
        {
            if (section.Value is JsonObject sectionValues && target[section.Key] is JsonObject existing)
            {
                foreach (KeyValuePair<string, JsonNode?> value in sectionValues)
                    existing[value.Key] = value.Value?.DeepClone();
            }
            else target[section.Key] = section.Value?.DeepClone();
        }
    }

    public static void Apply(JsonObject settings, WorkerSettings worker)
    {
        JsonObject automation = Section(settings, "Automation", AutomationType);
        automation["startWithApplication"] = false;
        automation["isReadOnly"] = worker.ReadOnly;
        // The browser keeps its own console; echoing every call of the web front into the output would bury the
        // messages of the meshers and the solver
        automation["echoToPythonPanel"] = false;
        automation["requestTimeout"] = Math.Clamp(worker.RequestTimeoutSeconds, 5, 600);
        automation["port"] = worker.Port;
        automation["accessToken"] = worker.Token;

        JsonObject solver = Section(settings, "Solver", SolverType);
        solver["workDirectory"] = worker.WorkDirectory;
        solver["usePmxFolderAsWorkDirectory"] = false;
        if (!string.IsNullOrEmpty(worker.CalculixExecutable)) solver["calculixExe"] = worker.CalculixExecutable;
        if (worker.NumberOfCpus > 0) solver["numCPUs"] = worker.NumberOfCpus;

        JsonObject general = Section(settings, "General", GeneralType);
        general["openLastFile"] = false;
        general["lastFileName"] = null;
        general["formWindowState"] = "Normal";
        general["formSize"] = new JsonArray(1600, 1000);
    }

    public static void Write(string fileName, JsonObject settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(fileName)!);
        File.WriteAllText(fileName, settings.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    private static JsonObject Section(JsonObject settings, string name, int type)
    {
        if (settings[name] is JsonObject section) return section;
        section = new JsonObject { ["$type"] = type };
        settings[name] = section;
        return section;
    }
}
