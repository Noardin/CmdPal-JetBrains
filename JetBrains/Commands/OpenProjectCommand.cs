// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Diagnostics;
using JetBrains.Projects;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace JetBrains.Commands;

internal sealed partial class OpenProjectCommand : InvokableCommand
{
    private readonly JetBrainsProjectInfo _project;
    private readonly JetBrainsIdeLocator _locator;

    public OpenProjectCommand(JetBrainsProjectInfo project, JetBrainsIdeLocator locator)
    {
        _project = project;
        _locator = locator;
        Name = "Open Project";
        Icon = new IconInfo("\uE8A5");
    }

    public override ICommandResult Invoke()
    {
        var exe = _locator.FindIdeExecutable(_project.IdeKind);
        if (string.IsNullOrWhiteSpace(exe))
        {
            ShowToast($"Could not find {_project.IdeDisplayName} installation.");
            return CommandResult.KeepOpen();
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = exe,
                Arguments = $"\"{_project.Path}\"",
                UseShellExecute = false,
            });
        }
        catch (Exception ex)
        {
            ShowToast($"Failed to launch {_project.IdeDisplayName}: {ex.Message}");
        }

        return CommandResult.KeepOpen();
    }

    private static void ShowToast(string message)
    {
        var toast = new ToastStatusMessage(new StatusMessage
        {
            Message = message,
            State = MessageState.Error,
        });
        toast.Show();
    }
}
