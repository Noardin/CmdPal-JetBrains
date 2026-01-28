// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Projects;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace JetBrains.Pages;

internal sealed partial class RecentProjectsPage : DynamicListPage, IDisposable
{
    private readonly JetBrainsProjectDiscovery _discovery = new();
    private readonly JetBrainsIdeLocator _locator = new();

    public RecentProjectsPage()
    {
        Icon = IconHelpers.FromRelativePath("Assets\\Toolbox_icon.png");
        Title = "JetBrains Projects";
        Name = "Recent Projects";
        PlaceholderText = "Search JetBrains projects";
        ShowDetails = true;

        _discovery.ChangeHandler += (_, _) => RaiseItemsChanged();
    }

    public override void UpdateSearchText(string oldSearch, string newSearch) => RaiseItemsChanged();

    public override IListItem[] GetItems()
    {
        var projects = _discovery.GetProjects();
        var filtered = FilterProjects(projects, SearchText);
        var ideInfoGroups = filtered.GroupBy(p => p.IdeKind);

        if (filtered.Count == 0)
        {
            return [CreateStatusItem("No projects found", "Open a project in JetBrains to populate recent projects.")];
        }

        return ideInfoGroups.SelectMany(group => new Section(group.First().IdeDisplayName, group.Select(p => new ProjectListItem(p, _locator)).ToArray())).ToArray();
    }

    private static IListItem CreateStatusItem(string title, string subtitle)
    {
        return new ListItem(new NoOpCommand())
        {
            Title = title,
            Subtitle = subtitle,
        };
    }

    private static IReadOnlyList<JetBrainsProjectInfo> FilterProjects(IReadOnlyList<JetBrainsProjectInfo> projects, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return projects;
        }

        return projects
            .Where(project =>
                project.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                project.Path.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                project.IdeDisplayName.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }


    public void Dispose()
    {
        _discovery.Dispose();
    }
}
