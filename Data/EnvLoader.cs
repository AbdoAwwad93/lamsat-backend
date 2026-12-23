namespace LamsatBeauty.Api.Data;

// Minimal .env loader: KEY=VALUE lines, # comments, optional quotes.
// Keys use the ASP.NET Core environment format, e.g. Jwt__Key maps to Jwt:Key.
// Real environment variables already set win over .env values.
public static class EnvLoader
{
    public static void Load(string contentRoot)
    {
        var path = Path.Combine(contentRoot, ".env");
        if (!File.Exists(path)) return;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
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
}
