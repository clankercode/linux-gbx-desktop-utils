// SPDX-License-Identifier: GPL-3.0-or-later OR Unlicense OR CC0-1.0
namespace DolphinGbx.Tests;

public static class Fixtures
{
    public static string PathOf(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Committed fixture is missing: {path}");
        }

        return path;
    }

    public static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "DolphinGbx.slnx"))
               && !File.Exists(Path.Combine(dir.FullName, "justfile")))
        {
            dir = dir.Parent;
        }

        if (dir is null)
        {
            throw new DirectoryNotFoundException("Could not locate the repository root from the test output.");
        }

        return Path.Combine([dir.FullName, .. parts]);
    }

    public static string BuiltHost(string projectDir, string assemblyName)
    {
        var configuration = "Debug";
        var path = RepoFile("src", projectDir, "bin", configuration, "net10.0", assemblyName);
        if (!File.Exists(path))
        {
            configuration = "Release";
            path = RepoFile("src", projectDir, "bin", configuration, "net10.0", assemblyName);
        }

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Built host is missing: {path}");
        }

        return path;
    }
}
