// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.

using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GearheadMechPro.Web.Workers;

/// <summary>
/// Python literals for values that come from the browser. Everything the host puts into Python source goes
/// through here, so a file name or an item name can never end the string it is in.
/// </summary>
public static class PythonLiteral
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>A double quoted Python string. A JSON string with \", \\, \n and \uXXXX escapes is one.</summary>
    public static string String(string value)
    {
        StringBuilder text = new(JsonSerializer.Serialize(value ?? "", Options));
        // JSON leaves these as they are; Python source must not see a raw line separator inside a string either
        text.Replace("\u2028", "\\u2028").Replace("\u2029", "\\u2029");
        return text.ToString();
    }

    public static string StringList(IEnumerable<string> values)
    {
        return "[" + string.Join(", ", values.Select(String)) + "]";
    }

    public static string Number(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentException("A number must be finite.");
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    public static string NumberList(IEnumerable<double> values)
    {
        return "[" + string.Join(", ", values.Select(Number)) + "]";
    }

    public static string Bool(bool value) => value ? "True" : "False";
}
