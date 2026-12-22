// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors: Gearhead Mech Pro fork

using System;
using System.IO;
using System.Text.Json;

namespace GearheadMechPro.Accounts
{
    // Where the Supabase project of the user accounts is.
    //
    // TODO: replace the placeholders below with the project's values (Supabase dashboard -> Project Settings -> API), or
    // leave them and give the values without a rebuild, first found wins:
    //   1. the environment variables GEARHEAD_SUPABASE_URL and GEARHEAD_SUPABASE_ANON_KEY;
    //   2. a supabase.json file beside GearheadMechPro.exe:
    //        { "url": "https://abcd1234.supabase.co", "anonKey": "eyJ...", "timeoutSeconds": 8 }
    //
    // The anon (publishable) key is meant to ship in client applications; never put the service_role key here.
    // While the values are placeholders, Supabase counts as unreachable and every account is a local one.
    public sealed class SupabaseConfig
    {
        // Placeholders
        public const string PlaceholderUrl = "https://YOUR-PROJECT-REF.supabase.co";
        public const string PlaceholderAnonKey = "YOUR-SUPABASE-ANON-KEY";
        public const int DefaultTimeoutSeconds = 8;
        //
        public string Url { get; set; } = PlaceholderUrl;
        public string AnonKey { get; set; } = PlaceholderAnonKey;
        // How long a request may take before Supabase counts as unreachable and the sign in falls back to local
        public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;
        //
        public bool IsConfigured
        {
            get
            {
                return !string.IsNullOrWhiteSpace(Url) && !string.IsNullOrWhiteSpace(AnonKey) &&
                       Url != PlaceholderUrl && AnonKey != PlaceholderAnonKey &&
                       Uri.TryCreate(Url, UriKind.Absolute, out Uri uri) && uri.Scheme == Uri.UriSchemeHttps;
            }
        }
        public string AuthBaseUrl { get { return (Url ?? "").TrimEnd('/') + "/auth/v1"; } }

        public static SupabaseConfig Load()
        {
            SupabaseConfig config = new SupabaseConfig();
            try
            {
                string fileName = Path.Combine(CaeGlobals.Tools.GetStartupPath(), "supabase.json");
                if (File.Exists(fileName))
                {
                    SupabaseConfig file = JsonSerializer.Deserialize<SupabaseConfig>(File.ReadAllText(fileName),
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (file != null)
                    {
                        if (!string.IsNullOrWhiteSpace(file.Url)) config.Url = file.Url.Trim();
                        if (!string.IsNullOrWhiteSpace(file.AnonKey)) config.AnonKey = file.AnonKey.Trim();
                        if (file.TimeoutSeconds > 0) config.TimeoutSeconds = file.TimeoutSeconds;
                    }
                }
            }
            catch (Exception)
            {
                // A broken file leaves the placeholders: the accounts work locally
            }
            string url = Environment.GetEnvironmentVariable("GEARHEAD_SUPABASE_URL");
            string key = Environment.GetEnvironmentVariable("GEARHEAD_SUPABASE_ANON_KEY");
            if (!string.IsNullOrWhiteSpace(url)) config.Url = url.Trim();
            if (!string.IsNullOrWhiteSpace(key)) config.AnonKey = key.Trim();
            return config;
        }
    }
}
