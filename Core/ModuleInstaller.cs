using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Mgx1000Bridge.Core;

/// <summary>
/// Checks and installs the shared 15 KB MagentaBridgeModule.wasm into MSFS Community folder.
/// Uses the exact same package name and CommBus channel ("magenta.bridge") as Octavi Bridge
/// so both bridges share one tiny WASM module with zero conflict.
/// </summary>
public static class ModuleInstaller
{
    public const string FolderName = "magenta-bridge-module";
    public const string WasmFileName = "MagentaBridgeModule.wasm";
    public const string Version = "0.1.0";
    public const string Title = "Magenta Bridge Module";
    public const string CommBusChannel = "magenta.bridge";

    private const string ResourceName = "Mgx1000Bridge.Modules.MagentaBridgeModule.wasm";

    private static readonly string[] FallbackRoots =
    {
        @"D:\MSFS Content",
        @"C:\MSFS Content",
        @"D:\Xbox\Microsoft Flight Simulator 2024",
        @"C:\Xbox\Microsoft Flight Simulator 2024",
        @"D:\XboxGames\Microsoft Flight Simulator 2024",
        @"C:\XboxGames\Microsoft Flight Simulator 2024",
    };

    private static readonly string[] PackageFamilies =
    {
        "Microsoft.Limitless_8wekyb3d8bbwe",
        "Microsoft.FlightSimulator_8wekyb3d8bbwe",
    };

    private static readonly string[] SimRoamingFolders =
    {
        "Microsoft Flight Simulator 2024",
        "Microsoft Flight Simulator",
    };

    private static string? _communityOverride;

    private static string SettingsPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MagentaMGX1000", "settings.json");

    static ModuleInstaller()
    {
        LoadOverride();
    }

    public static void SetCommunityOverride(string? path)
    {
        _communityOverride = string.IsNullOrWhiteSpace(path) ? null : path.Trim();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var json = JsonSerializer.Serialize(new Dictionary<string, string?> { ["communityFolder"] = _communityOverride },
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsPath, json);
        }
        catch (Exception ex)
        {
            Log.Warn($"Could not save Community folder override: {ex.Message}");
        }
    }

    private static void LoadOverride()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(SettingsPath));
            if (doc.RootElement.TryGetProperty("communityFolder", out var prop))
                _communityOverride = prop.GetString();
        }
        catch { }
    }

    public static string? CommunityFolder()
    {
        if (!string.IsNullOrWhiteSpace(_communityOverride) && Directory.Exists(_communityOverride))
            return _communityOverride;

        foreach (var root in RootsFromSimConfig().Concat(FallbackRoots))
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root)) continue;
            foreach (var name in new[] { "Community", "Community2024" })
            {
                var candidate = Path.Combine(root, name);
                if (Directory.Exists(candidate)) return candidate;
            }
        }
        return null;
    }

    private static IEnumerable<string> RootsFromSimConfig()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        var optFolders = PackageFamilies
            .Select(f => Path.Combine(local, "Packages", f, "LocalCache"))
            .Concat(SimRoamingFolders.Select(n => Path.Combine(roaming, n)));

        foreach (var folder in optFolders)
        {
            string? root = null;
            var opt = Path.Combine(folder, "UserCfg.opt");
            try
            {
                if (!File.Exists(opt)) continue;
                foreach (var line in File.ReadLines(opt))
                {
                    if (!line.TrimStart().StartsWith("InstalledPackagesPath", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var m = Regex.Match(line, "\"([^\"]+)\"");
                    if (m.Success) root = m.Groups[1].Value;
                    break;
                }
            }
            catch { }
            if (!string.IsNullOrWhiteSpace(root)) yield return root!;
        }
    }

    public static string? InstallPath()
    {
        var community = CommunityFolder();
        return community == null ? null : Path.Combine(community, FolderName);
    }

    public static bool IsInstalled()
    {
        var folder = InstallPath();
        if (folder == null) return false;
        return File.Exists(Path.Combine(folder, "manifest.json")) &&
               File.Exists(Path.Combine(folder, "modules", WasmFileName));
    }

    public static string? Install()
    {
        var folder = InstallPath();
        if (folder == null)
            return "Could not locate MSFS Community folder.";

        try
        {
            var modulesDir = Path.Combine(folder, "modules");
            Directory.CreateDirectory(modulesDir);

            var wasmPath = Path.Combine(modulesDir, WasmFileName);
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (stream == null) return "Embedded WASM module missing from build.";
                using var file = File.Create(wasmPath);
                stream.CopyTo(file);
            }

            var manifest = new Dictionary<string, object>
            {
                ["dependencies"] = Array.Empty<string>(),
                ["content_type"] = "MISC",
                ["title"] = Title,
                ["manufacturer"] = "",
                ["creator"] = "Magenta Bridge",
                ["package_version"] = Version,
                ["minimum_game_version"] = "1.19.8",
                ["release_notes"] = new Dictionary<string, object>
                {
                    ["neutral"] = new Dictionary<string, object>
                    {
                        ["LastUpdate"] = "Executes gauge H-events over CommBus for Magenta Bridge / MGX1000 Bridge.",
                    },
                },
            };

            var manifestPath = Path.Combine(folder, "manifest.json");
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest,
                new JsonSerializerOptions { WriteIndented = true }));

            WriteLayout(folder, manifestPath, wasmPath);
            Log.Info($"WASM module installed to {folder}");
            return null;
        }
        catch (Exception ex)
        {
            Log.Error("WASM module install failed", ex);
            return ex.Message;
        }
    }

    private static void WriteLayout(string folder, string manifestPath, string wasmPath)
    {
        var layoutPath = Path.Combine(folder, "layout.json");
        long selfSize = 0;

        for (int pass = 0; pass < 3; pass++)
        {
            var files = new List<Dictionary<string, object>>
            {
                Entry("manifest.json", manifestPath),
                Entry($"modules/{WasmFileName}", wasmPath),
                new()
                {
                    ["path"] = "layout.json",
                    ["size"] = selfSize,
                    ["date"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                },
            };

            var json = JsonSerializer.Serialize(new Dictionary<string, object> { ["content"] = files },
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(layoutPath, json);

            var actual = new FileInfo(layoutPath).Length;
            if (actual == selfSize) break;
            selfSize = actual;
        }
    }

    private static Dictionary<string, object> Entry(string relative, string fullPath)
    {
        var info = new FileInfo(fullPath);
        return new Dictionary<string, object>
        {
            ["path"] = relative,
            ["size"] = info.Length,
            ["date"] = new DateTimeOffset(info.LastWriteTimeUtc).ToUnixTimeSeconds(),
        };
    }
}
