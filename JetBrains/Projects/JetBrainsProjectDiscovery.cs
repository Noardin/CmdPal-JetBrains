// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace JetBrains.Projects;

internal sealed partial class JetBrainsProjectDiscovery : IDisposable
{
    private readonly object _sync = new();
    private IReadOnlyList<JetBrainsProjectInfo> _cachedProjects = [];
    private bool _cacheDirty = true;
    private FileSystemWatcher? _watcher;
    public event EventHandler? ChangeHandler;

    public IReadOnlyList<JetBrainsProjectInfo> GetProjects()
    {
        EnsureWatcher();
        lock (_sync)
        {
            if (!_cacheDirty)
            {
                return _cachedProjects;
            }

            _cachedProjects = DiscoverProjects();
            _cacheDirty = false;
            return _cachedProjects;
        }
    }

    private static IReadOnlyList<JetBrainsProjectInfo> DiscoverProjects()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            return [];
        }

        var jetBrainsRoot = Path.Combine(appData, "JetBrains");
        if (!Directory.Exists(jetBrainsRoot))
        {
            return [];
        }

        var result = new List<JetBrainsProjectInfo>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ideConfigs = new List<(string Path, JetBrainsIdeKind Kind, string IdeName)>();
        foreach (var ideDirectory in Directory.EnumerateDirectories(jetBrainsRoot))
        {
            if (!TryGetIdeKind(ideDirectory, out var ideKind, out var ideName))
            {
                continue;
            }

            ideConfigs.Add((ideDirectory, ideKind, ideName));
        }

        foreach (var config in ideConfigs.OrderBy(config => GetIdePriority(config.Kind)))
        {
            var ideDirectory = config.Path;
            var ideKind = config.Kind;
            var ideName = config.IdeName;

            var recentProjectsFile = Path.Combine(ideDirectory, "options", "recentProjects.xml");
            if (!File.Exists(recentProjectsFile))
            {
                continue;
            }

            foreach (var projectPath in ExtractProjectPaths(recentProjectsFile))
            {
                var normalized = NormalizePath(projectPath);
                if (string.IsNullOrWhiteSpace(normalized))
                {
                    continue;
                }

                if (IsDefaultRootDirectory(normalized))
                {
                    continue;
                }

                var key = $"{ideKind}:{normalized}";
                if (!seen.Add(key))
                {
                    continue;
                }

                var name = Path.GetFileName(normalized.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (string.IsNullOrWhiteSpace(name))
                {
                    name = normalized;
                }

                result.Add(new JetBrainsProjectInfo(name, normalized, ideKind, ideName));
            }
        }

        return result;
    }

    private static IEnumerable<string> ExtractProjectPaths(string recentProjectsFile)
    {
        XDocument document;
        try
        {
            document = XDocument.Load(recentProjectsFile);
        }
        catch
        {
            yield break;
        }

        var component = document.Descendants("component")
            .FirstOrDefault(node => string.Equals((string?)node.Attribute("name"), "RecentProjectsManager", StringComparison.OrdinalIgnoreCase));
        if (component is null)
        {
            yield break;
        }

        var entries = component.Descendants()
            .SelectMany(node => node.Attributes())
            .Where(attr => attr.Name.LocalName is "value" or "key")
            .Select(attr => ExpandPathMacros(attr.Value))
            .Where(IsPathCandidate)
            .Select(NormalizePath)
            .Where(path => !string.IsNullOrWhiteSpace(path));

        foreach (var entry in entries)
        {
            yield return entry;
        }
    }

    private static string ExpandPathMacros(string value)
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(userProfile))
        {
            return value;
        }

        return value.Replace("$USER_HOME$", userProfile, StringComparison.OrdinalIgnoreCase)
            .Replace("$HOME$", userProfile, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsPathCandidate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (value.Contains(":/", StringComparison.Ordinal) || value.Contains(":\\", StringComparison.Ordinal))
        {
            return true;
        }

        if (value.StartsWith("\\\\", StringComparison.Ordinal) || value.StartsWith("/", StringComparison.Ordinal))
        {
            return true;
        }

        return value.Contains("$USER_HOME$", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("$HOME$", StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizePath(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Replace('/', Path.DirectorySeparatorChar).Trim('\"');

        if (normalized.EndsWith($"{Path.DirectorySeparatorChar}.idea", StringComparison.OrdinalIgnoreCase) ||
            normalized.EndsWith($"{Path.AltDirectorySeparatorChar}.idea", StringComparison.OrdinalIgnoreCase) ||
            normalized.EndsWith(".idea", StringComparison.OrdinalIgnoreCase))
        {
            var parent = Path.GetDirectoryName(normalized);
            if (!string.IsNullOrWhiteSpace(parent))
            {
                normalized = parent;
            }
        }

        return normalized.Trim();
    }

    private static bool IsDefaultRootDirectory(string path)
    {
        var lastSegment = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrWhiteSpace(lastSegment))
        {
            return false;
        }

        return lastSegment.Equals("IdeaProjects", StringComparison.OrdinalIgnoreCase) ||
               lastSegment.Equals("PyCharmProjects", StringComparison.OrdinalIgnoreCase) ||
               lastSegment.Equals("WebStormProjects", StringComparison.OrdinalIgnoreCase) ||
               lastSegment.Equals("RiderProjects", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryGetIdeKind(string ideDirectory, out JetBrainsIdeKind kind, out string ideName)
    {
        var name = Path.GetFileName(ideDirectory);
        if (name.StartsWith("IntelliJIdea", StringComparison.OrdinalIgnoreCase))
        {
            kind = JetBrainsIdeKind.IntelliJIdea;
            ideName = "IntelliJ IDEA";
            return true;
        }

        if (name.StartsWith("PyCharm", StringComparison.OrdinalIgnoreCase))
        {
            kind = JetBrainsIdeKind.PyCharm;
            ideName = "PyCharm";
            return true;
        }

        if (name.StartsWith("WebStorm", StringComparison.OrdinalIgnoreCase))
        {
            kind = JetBrainsIdeKind.WebStorm;
            ideName = "WebStorm";
            return true;
        }

        if (name.StartsWith("Rider", StringComparison.OrdinalIgnoreCase))
        {
            kind = JetBrainsIdeKind.Rider;
            ideName = "Rider";
            return true;
        }

        kind = default;
        ideName = string.Empty;
        return false;
    }

    private static int GetIdePriority(JetBrainsIdeKind kind)
    {
        return kind switch
        {
            JetBrainsIdeKind.IntelliJIdea => 0,
            JetBrainsIdeKind.PyCharm => 1,
            JetBrainsIdeKind.WebStorm => 2,
            JetBrainsIdeKind.Rider => 3,
            _ => 9,
        };
    }

    private void EnsureWatcher()
    {
        if (_watcher is not null)
        {
            return;
        }

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            return;
        }

        var jetBrainsRoot = Path.Combine(appData, "JetBrains");
        if (!Directory.Exists(jetBrainsRoot))
        {
            return;
        }

        _watcher = new FileSystemWatcher(jetBrainsRoot)
        {
            Filter = "recentProjects.xml",
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.DirectoryName,
            EnableRaisingEvents = true,
        };

        _watcher.Changed += OnConfigChanged;
        _watcher.Created += OnConfigChanged;
        _watcher.Deleted += OnConfigChanged;
        _watcher.Renamed += OnConfigChanged;
    }

    private void OnConfigChanged(object? sender, FileSystemEventArgs e)
    {
        lock (_sync)
        {
            _cacheDirty = true;
        }
        ChangeHandler?.Invoke(sender, e);
    }

    public void Dispose()
    {
        if (_watcher is null)
        {
            return;
        }

        _watcher.EnableRaisingEvents = false;
        _watcher.Changed -= OnConfigChanged;
        _watcher.Created -= OnConfigChanged;
        _watcher.Deleted -= OnConfigChanged;
        _watcher.Renamed -= OnConfigChanged;
        _watcher.Dispose();
        _watcher = null;
    }
}
