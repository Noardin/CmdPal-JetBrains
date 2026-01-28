// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using JetBrains.Commands;
using JetBrains.Projects;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using System;
using System.Linq;

namespace JetBrains.Pages;

internal sealed partial class ProjectListItem : ListItem
{
    private readonly Lazy<Details> _details;

    public override IDetails? Details { get => _details.Value; set => base.Details = value; }

    public ProjectListItem(JetBrainsProjectInfo project, JetBrainsIdeLocator locator)
        : base(new OpenProjectCommand(project, locator))
    {
        Title = project.Name;
        Subtitle = project.Path;
        Icon = GetIdeIcon(project.IdeKind);
        Tags = [new Tag(project.IdeDisplayName)];

        
        CommandContextItem[] commands = BuildCommands(project);
        MoreCommands = commands;

        ProjectDetailsBuilder detailsBuilder = new();
        detailsBuilder.WithCommands(commands: [.. commands.Select(item => item.Command)]);

        _details = new Lazy<Details>(() => detailsBuilder.Build(project));
    }

    private static IIconInfo GetIdeIcon(JetBrainsIdeKind kind)
    {
        return kind switch
        {
            JetBrainsIdeKind.IntelliJIdea => IconHelpers.FromRelativePath("Assets\\IntelliJ_IDEA_icon.png"),
            JetBrainsIdeKind.PyCharm => IconHelpers.FromRelativePath("Assets\\PyCharm_icon.png"),
            JetBrainsIdeKind.WebStorm => IconHelpers.FromRelativePath("Assets\\WebStorm_icon.png"),
            JetBrainsIdeKind.Rider => IconHelpers.FromRelativePath("Assets\\Rider_icon.png"),
            _ => IconHelpers.FromRelativePath("Assets\\Toolbox_icon.png"),
        };
    }

    private static CommandContextItem[] BuildCommands(JetBrainsProjectInfo project)
    {
        return
       [
            new CommandContextItem(new CopyTextCommand(project.Path)
            {
                Name = "Copy Path",
                Icon = new IconInfo("\uE8C8"),
            })
            {
                Title = "Copy Path",
            },
            new CommandContextItem(new OpenFolderCommand(project.Path))
            {
                Title = "Open Folder",
            },
            new CommandContextItem(new OpenTerminalCommand(project.Path))
            {
                Title = "Open Terminal",
            },
        ];
    }
}
