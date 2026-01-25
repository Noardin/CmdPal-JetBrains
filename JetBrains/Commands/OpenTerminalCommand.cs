// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Diagnostics;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace JetBrains.Commands;

internal sealed partial class OpenTerminalCommand : InvokableCommand
{
    private readonly string _path;

    public OpenTerminalCommand(string path)
    {
        _path = path;
        Name = "Open Terminal";
        Icon = new IconInfo("\uE756");
    }

    public override ICommandResult Invoke()
    {
        if (!TryLaunchWindowsTerminal() && !TryLaunchCmd())
        {
            var toast = new ToastStatusMessage(new StatusMessage
            {
                Message = "Failed to open a terminal for this project.",
                State = MessageState.Error,
            });
            toast.Show();
        }

        return CommandResult.KeepOpen();
    }

    private bool TryLaunchWindowsTerminal()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "wt.exe",
                Arguments = $"-d \"{_path}\"",
                UseShellExecute = false,
            });
            return true;
        }
        catch
        {
            return false;
        }
    }

    private bool TryLaunchCmd()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/k cd /d \"{_path}\"",
                UseShellExecute = false,
            });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
