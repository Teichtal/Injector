using System;
using System.Text.Json;

namespace Minjector
{
    public static class Settings
    {
        public static bool argsLaunch = false;
        public static string dllPath = string.Empty;
        public static string procName = string.Empty;
        public static List<string> shortcuts = new List<string>();
        public static bool LoadJson(string filePath = "config.json")
        {
            try
            {
                if (!File.Exists(filePath))
                    return false;

                var data = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(filePath));
                if (data is null)
                    return false;

                dllPath = data.DllPath ?? string.Empty;
                procName = data.ProcName ?? string.Empty;
                shortcuts = data.Shortcuts ?? new List<string>();
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        public static bool SaveJson(string filePath = "config.json")
        {
            try
            {
                var data = new SettingsData
                {
                    DllPath = dllPath,
                    ProcName = procName,
                    Shortcuts = shortcuts ?? new List<string>()
                };

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };

                File.WriteAllText(filePath, JsonSerializer.Serialize(data, options));
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        private sealed class SettingsData
        {
            public string? DllPath { get; set; }
            public string? ProcName { get; set; }
            public List<string>? Shortcuts { get; set; }
            public string? RepoUrl { get; set; }
        }
    }

}