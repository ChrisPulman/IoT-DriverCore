// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Runs the deliberately narrow elevated service management entry point.</summary>
internal static partial class WindowsServiceCommands
{
    /// <summary>The Windows NotSupported error.</summary>
    private const int NotSupported = 50;

    /// <summary>The Windows WaitTimeout error.</summary>
    private const int WaitTimeout = 1460;

    /// <summary>The Windows GeneralFailure error.</summary>
    private const int GeneralFailure = 31;

    /// <summary>The Windows AlreadyExists error.</summary>
    private const int AlreadyExists = 183;

    /// <summary>The Windows ElevationRequired error.</summary>
    private const int ElevationRequired = 740;

    /// <summary>The Windows ServiceExists error.</summary>
    private const int ServiceExists = 1073;

    /// <summary>The Windows ServiceMissing error.</summary>
    private const int ServiceMissing = 1060;

    /// <summary>The Windows AccessDenied error.</summary>
    private const int AccessDenied = 5;

    /// <summary>The Windows InvalidParameter error.</summary>
    private const int InvalidParameter = 87;

    /// <summary>The Windows file not found error.</summary>
    private const int FileMissing = 2;

    /// <summary>The state transition deadline in seconds.</summary>
    private const int TransitionTimeoutSeconds = 30;

    /// <summary>Runs a fixed service command and returns a Windows error code.</summary>
    /// <param name="args">The complete command line.</param>
    /// <returns>Zero on success, otherwise a Windows error code.</returns>
    internal static async Task<int> ExecuteAsync(string[] args)
    {
        if (!IsCommand(args))
        {
            return InvalidParameter;
        }

        if (!OperatingSystem.IsWindows())
        {
            return NotSupported;
        }

        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            {
                return ElevationRequired;
            }

            if (args[1] == "install")
            {
                return await InstallAsync().ConfigureAwait(false);
            }

            if (args[1] == "uninstall")
            {
                return await UninstallAsync().ConfigureAwait(false);
            }

            ChangeState(args[1] == "start");
            return 0;
        }
        catch (Exception exception) when (IsExpectedFailure(exception))
        {
            return GetErrorCode(exception);
        }
    }

    /// <summary>Validates the exact supported command syntax.</summary>
    /// <param name="args">The complete command line.</param>
    /// <returns>Whether the arguments represent a supported command.</returns>
    private static bool IsCommand(string[] args) =>
        args.Length == 2 && args[0] == "--windows-service" && args[1] is "install" or "start" or "stop" or "uninstall";

    /// <summary>Identifies failures with a stable command exit code.</summary>
    /// <param name="exception">The command failure.</param>
    /// <returns>Whether the failure can be returned as a Windows code.</returns>
    private static bool IsExpectedFailure(Exception exception) =>
        exception is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException
        or System.TimeoutException or System.ServiceProcess.TimeoutException or ArgumentException;

    /// <summary>Finds the native error represented by an operation failure.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>The Windows error code.</returns>
    private static int GetErrorCode(Exception exception) => exception switch
    {
        Win32Exception native => native.NativeErrorCode,
        UnauthorizedAccessException => AccessDenied,
        System.ServiceProcess.TimeoutException or System.TimeoutException => WaitTimeout,
        IOException io => io.HResult & 0xffff,
        { InnerException: { } inner } => GetErrorCode(inner),
        ArgumentException => InvalidParameter,
        _ => GeneralFailure,
    };

    /// <summary>Waits for the requested service state, including an in-progress transition.</summary>
    /// <param name="start">Whether the desired state is running.</param>
    [SupportedOSPlatform("windows")]
    private static void ChangeState(bool start)
    {
        using var service = new ServiceController(SimulatorManagement.ServiceName);
        var desired = start ? ServiceControllerStatus.Running : ServiceControllerStatus.Stopped;
        var timeout = TimeSpan.FromSeconds(TransitionTimeoutSeconds);
        service.Refresh();
        if (service.Status == desired)
        {
            return;
        }

        if (service.Status == ServiceControllerStatus.StopPending)
        {
            service.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
        }
        else if (service.Status == ServiceControllerStatus.StartPending)
        {
            service.WaitForStatus(ServiceControllerStatus.Running, timeout);
        }

        service.Refresh();
        if (service.Status == desired)
        {
            return;
        }

        if (start)
        {
            service.Start();
        }
        else
        {
            service.Stop(stopDependentServices: false);
        }

        service.WaitForStatus(desired, timeout);
    }

    /// <summary>Copies the complete adjacent payload to a new protected directory before registration.</summary>
    /// <returns>The service registration exit code.</returns>
    /// <exception cref="Win32Exception">The service registration process could not start.</exception>
    [SupportedOSPlatform("windows")]
    private static async Task<int> InstallAsync()
    {
        using (var existing = new ServiceController(SimulatorManagement.ServiceName))
        {
            try
            {
                _ = existing.Status;
                return ServiceExists;
            }
            catch (InvalidOperationException exception) when (exception.InnerException is Win32Exception { NativeErrorCode: ServiceMissing })
            {
                // Only a missing service permits creating a new registration.
            }
        }

        var source = new DirectoryInfo(AppContext.BaseDirectory);
        const string executableName = "MockS7Plc.Host.exe";
        foreach (var required in new[] { executableName, "MockS7Plc.Host.dll", "MockS7Plc.Host.deps.json", "MockS7Plc.Host.runtimeconfig.json" })
        {
            if (!File.Exists(Path.Combine(source.FullName, required)))
            {
                return FileMissing;
            }
        }

        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var destination = new DirectoryInfo(Path.Combine(programFiles, $"MockS7Plc-{Guid.NewGuid():N}"));
        if (destination.Exists || (File.GetAttributes(programFiles) & FileAttributes.ReparsePoint) != 0)
        {
            return AlreadyExists;
        }

        CreateProtectedDirectory(destination);
        try
        {
            CopyPayload(source, destination);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            destination.Delete(true);
            throw;
        }

        var result = await RunServiceControlAsync(
        [
            "create", SimulatorManagement.ServiceName, "binPath=", $"\"{Path.Combine(destination.FullName, executableName)}\"",
            "start=", "demand", "DisplayName=", "Mock S7 PLC Simulator",
        ]).ConfigureAwait(false);
        if (result != 0 && IsServiceMissing())
        {
            destination.Delete(true);
        }

        return result;
    }

    /// <summary>Creates the installation directory with an explicit administrator and system ACL.</summary>
    /// <param name="destination">The fresh installation directory.</param>
    [SupportedOSPlatform("windows")]
    private static void CreateProtectedDirectory(DirectoryInfo destination)
    {
        var security = new DirectorySecurity();
        security.SetOwner(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null));
        security.SetAccessRuleProtection(true, false);
        const InheritanceFlags inheritance = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        foreach (var sid in new[] { WellKnownSidType.LocalSystemSid, WellKnownSidType.BuiltinAdministratorsSid })
        {
            security.AddAccessRule(new(new SecurityIdentifier(sid, null), FileSystemRights.FullControl, inheritance, PropagationFlags.None, AccessControlType.Allow));
        }

        security.AddAccessRule(new(
            new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null),
            FileSystemRights.ReadAndExecute,
            inheritance,
            PropagationFlags.None,
            AccessControlType.Allow));
        destination.Create(security);
    }

    /// <summary>Checks whether registration definitely did not create the service.</summary>
    /// <returns>Whether SCM reports a missing service.</returns>
    [SupportedOSPlatform("windows")]
    private static bool IsServiceMissing()
    {
        using var service = new ServiceController(SimulatorManagement.ServiceName);
        try
        {
            _ = service.Status;
            return false;
        }
        catch (InvalidOperationException exception) when (exception.InnerException is Win32Exception { NativeErrorCode: ServiceMissing })
        {
            return true;
        }
    }

    /// <summary>Copies files without replacing existing files or following symbolic links.</summary>
    /// <param name="source">The bundled payload directory.</param>
    /// <param name="destination">The new installation directory.</param>
    /// <exception cref="IOException">A payload entry is a symbolic link.</exception>
    private static void CopyPayload(DirectoryInfo source, DirectoryInfo destination)
    {
        if ((source.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new IOException("The service payload must not contain symbolic links.");
        }

        foreach (var file in source.EnumerateFiles())
        {
            if ((file.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                throw new IOException("The service payload must not contain symbolic links.");
            }

            _ = file.CopyTo(Path.Combine(destination.FullName, file.Name), false);
        }

        foreach (var directory in source.EnumerateDirectories())
        {
            CopyPayload(directory, destination.CreateSubdirectory(directory.Name));
        }
    }
}
