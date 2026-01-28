// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.IO;
using JetBrains.Commands;
using JetBrains.Projects;
using LibGit2Sharp;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Tag = Microsoft.CommandPalette.Extensions.Toolkit.Tag;

namespace JetBrains.Pages;

internal class ProjectDetailsBuilder
{
    private ICommand[]? _commands;


    private static readonly HashSet<string> ReadmeSectionHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "About",
        "Overview",
        "Features",
        "Feature",
        "Description",
        "Summary",
        "Introduction",
    };


    public Details Build(JetBrainsProjectInfo project)
    {
        var branch = TryGetGitBranch(project.Path);
        var readmeBody = TryGetReadmeSection(project.Path, out var sectionTitle);
        var body = string.IsNullOrWhiteSpace(readmeBody)
            ? string.Empty
            : $"### {sectionTitle}{Environment.NewLine}{readmeBody}";

        var metadata = new List<DetailsElement>();
        if (!string.IsNullOrWhiteSpace(branch))
        {
            metadata.Add(new DetailsElement
            {
                Key = "Branch",
                Data = new DetailsTags { Tags = [new Tag($"⎇ {branch}")] },
            });
        }

        metadata.Add(new DetailsElement
        {
            Key = "Commands",
            Data = new DetailsCommands
            {
                Commands = _commands
            }
        });

        return new Details
        {
            Title = project.Name,
            Metadata = metadata.ToArray(),
            Body = body,
        };
    }

    private static string? TryGetGitBranch(string projectPath)
    {
        try
        {
            var repoPath = Repository.Discover(projectPath);
            if (string.IsNullOrWhiteSpace(repoPath))
            {
                return null;
            }

            using var repo = new Repository(repoPath);
            var head = repo.Head;
            if (head is null)
            {
                return null;
            }

            if (repo.Info.IsHeadDetached)
            {
                var sha = head.Tip?.Sha;
                if (!string.IsNullOrWhiteSpace(sha))
                {
                    var shortHash = sha.Length > 7 ? sha[..7] : sha;
                    return $"detached ({shortHash})";
                }

                return "detached";
            }

            return head.FriendlyName;
        }
        catch (LibGit2SharpException)
        {
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        return null;
    }

    private static string? TryGetReadmeSection(string projectPath, out string? sectionTitle)
    {
        sectionTitle = null;
        var readmePath = Path.Combine(projectPath, "README.md");
        if (!File.Exists(readmePath))
        {
            return null;
        }

        try
        {
            var content = File.ReadAllText(readmePath);
            return ExtractSectionFromMarkdown(content, out sectionTitle);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string? ExtractSectionFromMarkdown(string content, out string? sectionTitle)
    {
        sectionTitle = null;
        var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        int? sectionStart = null;
        var headerLevel = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (!line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var level = 0;
            while (level < line.Length && line[level] == '#')
            {
                level++;
            }

            var headerText = line[level..].Trim().TrimEnd(':');
            if (sectionStart is null)
            {
                if (ReadmeSectionHeaders.Contains(headerText))
                {
                    sectionTitle = headerText;
                    sectionStart = i + 1;
                    headerLevel = level;
                }
            }
            else if (level <= headerLevel)
            {
                return BuildSection(lines, sectionStart.Value, i);
            }
        }

        return sectionStart is null ? null : BuildSection(lines, sectionStart.Value, lines.Length);
    }

    private static string BuildSection(string[] lines, int start, int end)
    {
        var buffer = new List<string>();
        for (var i = start; i < end; i++)
        {
            buffer.Add(lines[i]);
        }

        var first = 0;
        while (first < buffer.Count && string.IsNullOrWhiteSpace(buffer[first]))
        {
            first++;
        }

        var last = buffer.Count - 1;
        while (last >= first && string.IsNullOrWhiteSpace(buffer[last]))
        {
            last--;
        }

        if (last < first)
        {
            return string.Empty;
        }

        return string.Join(Environment.NewLine, buffer.GetRange(first, last - first + 1));
    }

    public ProjectDetailsBuilder WithCommands(ICommand[] commands)
    {
        _commands = commands;
        return this;
    }
}
