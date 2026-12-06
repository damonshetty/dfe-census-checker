namespace CensusChecker.Core;

/// <summary>Finds the data folder (rules and guidance). Checks CENSUS_DATA_DIR, then the app folder, then parent folders.</summary>
public static class DataPaths
{
    public static string FindDataDir()
    {
        var env = Environment.GetEnvironmentVariable("CENSUS_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(Path.Combine(env, "rules")))
            return env;

        foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var dir = new DirectoryInfo(start);
            while (dir is not null)
            {
                var candidate = Path.Combine(dir.FullName, "data");
                if (File.Exists(Path.Combine(candidate, "rules", "rules-2026-27.json")))
                    return candidate;
                dir = dir.Parent;
            }
        }
        throw new DirectoryNotFoundException("Could not find data/rules/rules-2026-27.json. Set CENSUS_DATA_DIR.");
    }
}
