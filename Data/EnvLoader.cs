namespace LamsatBeauty.Api.Data;

// Minimal .env loader: KEY=VALUE lines, # comments, optional quotes and
// optional "export " prefix. Keys use the ASP.NET Core environment format,
// e.g. Jwt__Key maps to Jwt:Key.
// The .env file is searched from the working directory and from the
// application directory, walking up parent folders, so it is found whether
// the app is started from the project folder, the repository root, or the
// build output folder. Real environment variables already set win over
// .env values.
public static class EnvLoader
{
    public static void Load(string contentRoot)
    {
        var path = FindEnvFile(contentRoot) ?? FindEnvFile(AppContext.BaseDirectory);
        if (path is null) return;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line.StartsWith("export ", StringComparison.Ordinal))
                line = line["export ".Length..].TrimStart();

            var separator = line.IndexOf('=');
            if (separator <= 0) continue;

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (value.Length >= 2 &&
                ((value.StartsWith('"') && value.EndsWith('"')) ||
                 (value.StartsWith('\'') && value.EndsWith('\''))))
                value = value[1..^1];

            if (Environment.GetEnvironmentVariable(key) is null)
                Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string? FindEnvFile(string startDirectory)
    {
        var directory = new DirectoryInfo(startDirectory);
        for (var depth = 0; directory is not null && depth < 6; depth++)
        {
            var candidate = Path.Combine(directory.FullName, ".env");
            if (File.Exists(candidate)) return candidate;
            // The project folder is the boundary: never fall through to an
            // unrelated .env in a parent folder.
            if (directory.GetFiles("*.csproj").Length > 0) return null;
            directory = directory.Parent;
        }

        return null;
    }
}
