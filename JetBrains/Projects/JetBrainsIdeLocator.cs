// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace JetBrains.Projects;

internal sealed class JetBrainsIdeLocator
{
    private readonly Dictionary<JetBrainsIdeKind, string?> _cache = new();

    public string? FindIdeExecutable(JetBrainsIdeKind ideKind)
    {
        if (_cache.TryGetValue(ideKind, out var cached))
        {
            return cached;
        }

        var exe = FindInToolbox(ideKind) ?? FindInProgramFiles(ideKind);
        _cache[ideKind] = exe;
        return exe;
    }

    private static string? FindInToolbox(JetBrainsIdeKind ideKind)
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            return null;
        }

        var toolboxApps = Path.Combine(localAppData, "JetBrains", "Toolbox", "apps");
        if (!Directory.Exists(toolboxApps))
        {
            return null;
        }

        foreach (var product in GetToolboxProducts(ideKind))
        {
            var productRoot = Path.Combine(toolboxApps, product, "ch-0");
            if (!Directory.Exists(productRoot))
            {
                continue;
            }

            var buildDirs = Directory.EnumerateDirectories(productRoot)
                .OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase);

            foreach (var buildDir in buildDirs)
            {
                var exe = FindExecutableInBin(buildDir, GetExecutableNames(ideKind));
                if (exe is not null)
                {
                    return exe;
                }
            }
        }

        return null;
    }

    private static string? FindInProgramFiles(JetBrainsIdeKind ideKind)
    {
        foreach (var root in GetProgramFilesRoots())
        {
            var jetBrainsRoot = Path.Combine(root, "JetBrains");
            if (!Directory.Exists(jetBrainsRoot))
            {
                continue;
            }

            var candidates = Directory.EnumerateDirectories(jetBrainsRoot)
                .Where(dir => IsIdeInstallDirectory(dir, ideKind))
                .OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase);

            foreach (var candidate in candidates)
            {
                var exe = FindExecutableInBin(candidate, GetExecutableNames(ideKind));
                if (exe is not null)
                {
                    return exe;
                }
            }
        }

        return null;
    }

    private static IEnumerable<string> GetProgramFilesRoots()
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (!string.IsNullOrWhiteSpace(programFiles))
        {
            yield return programFiles;
        }

        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        if (!string.IsNullOrWhiteSpace(programFilesX86))
        {
            yield return programFilesX86;
        }
    }

    private static IEnumerable<string> GetExecutableNames(JetBrainsIdeKind ideKind)
    {
        return ideKind switch
        {
            JetBrainsIdeKind.IntelliJIdea => new[] { "idea64.exe", "idea.exe" },
            JetBrainsIdeKind.PyCharm => new[] { "pycharm64.exe", "pycharm.exe" },
            JetBrainsIdeKind.WebStorm => new[] { "webstorm64.exe", "webstorm.exe" },
            JetBrainsIdeKind.Rider => new[] { "rider64.exe", "rider.exe" },
            _ => Array.Empty<string>(),
        };
    }

    private static IEnumerable<string> GetToolboxProducts(JetBrainsIdeKind ideKind)
    {
        return ideKind switch
        {
            JetBrainsIdeKind.IntelliJIdea => new[] { "IDEA-U", "IDEA-C" },
            JetBrainsIdeKind.PyCharm => new[] { "PyCharm-P", "PyCharm-C" },
            JetBrainsIdeKind.WebStorm => new[] { "WebStorm" },
            JetBrainsIdeKind.Rider => new[] { "Rider" },
            _ => Array.Empty<string>(),
        };
    }

    private static bool IsIdeInstallDirectory(string path, JetBrainsIdeKind ideKind)
    {
        var name = Path.GetFileName(path);
        return ideKind switch
        {
            JetBrainsIdeKind.IntelliJIdea => name.Contains("IntelliJ IDEA", StringComparison.OrdinalIgnoreCase),
            JetBrainsIdeKind.PyCharm => name.Contains("PyCharm", StringComparison.OrdinalIgnoreCase),
            JetBrainsIdeKind.WebStorm => name.Contains("WebStorm", StringComparison.OrdinalIgnoreCase),
            JetBrainsIdeKind.Rider => name.Contains("Rider", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }

    private static string? FindExecutableInBin(string ideRoot, IEnumerable<string> exeNames)
    {
        var binPath = Path.Combine(ideRoot, "bin");
        if (!Directory.Exists(binPath))
        {
            return null;
        }

        foreach (var exeName in exeNames)
        {
            var candidate = Path.Combine(binPath, exeName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }
}
