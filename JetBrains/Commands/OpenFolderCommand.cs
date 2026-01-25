// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Diagnostics;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace JetBrains.Commands;

internal sealed partial class OpenFolderCommand : InvokableCommand
{
    private readonly string _path;

    public OpenFolderCommand(string path)
    {
        _path = path;
        Name = "Open Folder";
        Icon = new IconInfo("\uE8B7");
    }

    public override ICommandResult Invoke()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{_path}\"",
                UseShellExecute = false,
            });
        }
        catch (Exception ex)
        {
            var toast = new ToastStatusMessage(new StatusMessage
            {
                Message = $"Failed to open folder: {ex.Message}",
                State = MessageState.Error,
            });
            toast.Show();
        }

        return CommandResult.KeepOpen();
    }
}
