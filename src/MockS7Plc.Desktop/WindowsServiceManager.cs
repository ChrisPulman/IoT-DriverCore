// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.ServiceProcess;
using IoT.Driver.S7PlcRx.Simulator;

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>Queries the local service and requests elevation for changes.</summary>
internal static class WindowsServiceManager
{
    /// <summary>The fixed bundled executable path relative to the desktop directory.</summary>
    private const string HostPath = @".\Host\MockS7Plc.Host.exe";

    /// <summary>The Windows error for a service that is absent.</summary>
    private const int ServiceDoesNotExist = 1060;

    /// <summary>The Windows error for a service still awaiting deletion.</summary>
    private const int ServiceMarkedForDeletion = 1072;

    /// <summary>The Windows error returned when the user cancels elevation.</summary>
    private const int ElevationCancelled = 1223;

    /// <summary>The .NET app host error when its shared framework is missing.</summary>
    private const int MissingSharedFramework = unchecked((int)0x80008096);

    /// <summary>Queries the local Service Control Manager without running an elevated process.</summary>
    /// <returns>The current service status, or null when the service is absent.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task<ServiceControllerStatus?> GetStatusAsync() => Task.Run<ServiceControllerStatus?>(static () =>
    {
        using var service = new ServiceController(SimulatorManagement.ServiceName);
        try
        {
            return service.Status;
        }
        catch (InvalidOperationException exception) when (exception.InnerException is Win32Exception { NativeErrorCode: ServiceDoesNotExist })
        {
            return null;
        }
    });

    /// <summary>Runs a bundled service management command as administrator.</summary>
    /// <param name="action">The install, start, stop, or uninstall operation.</param>
    /// <returns>The operation as an asynchronous task.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task RunAsync(string action) => Task.Run(async () =>
    {
        var applicationDirectory = AppContext.BaseDirectory;
        if (!File.Exists(Path.Combine(applicationDirectory, HostPath)))
        {
            throw new InvalidOperationException("The bundled simulator host is missing. Rebuild or reinstall the desktop application with its Host folder.");
        }

        var request = new ProcessStartInfo(HostPath) { UseShellExecute = true, WorkingDirectory = applicationDirectory, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden };
        request.ArgumentList.Add("--windows-service");
        request.ArgumentList.Add(action);

        try
        {
            using var operation = Process.Start(request) ?? throw new InvalidOperationException("Windows did not launch the service operation.");
            await operation.WaitForExitAsync().ConfigureAwait(false);
            if (operation.ExitCode != 0)
            {
                throw DescribeFailure(action, operation.ExitCode);
            }
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == ElevationCancelled)
        {
            throw new InvalidOperationException("Administrator approval was canceled. Try again and approve the Windows prompt.", exception);
        }
    });

    /// <summary>Converts a service command failure into feedback for the desktop.</summary>
    /// <param name="action">The requested operation.</param>
    /// <param name="error">The helper exit code or Windows error code.</param>
    /// <returns>An exception containing the message for the user.</returns>
    private static InvalidOperationException DescribeFailure(string action, int error) => error switch
    {
        MissingSharedFramework => new("Install the .NET 10 ASP.NET Core Runtime for Windows to use the bundled simulator host."),
        ServiceMarkedForDeletion => new("Windows is still removing the service. Close any open Windows Services consoles and refresh the service status."),
        _ => new($"Could not {action} the Windows service. {new Win32Exception(error).Message} (Windows error {error})."),
    };
}
