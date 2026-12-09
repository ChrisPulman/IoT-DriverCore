// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using Microsoft.Win32;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Removes service registration while preserving simulation data.</summary>
internal static partial class WindowsServiceCommands
{
    /// <summary>Extensions of the bundled managed and native runtime files.</summary>
    private static readonly string[] BundleExtensions = [".dll", ".exe", ".pdb", ".xml", ".a", ".dylib", ".so"];

    /// <summary>Stops and unregisters the service before cleaning proven installer files.</summary>
    /// <returns>A Windows operation result.</returns>
    [SupportedOSPlatform("windows")]
    internal static async Task<int> UninstallAsync()
    {
        if (IsServiceMissing())
        {
            return 0;
        }

        // Read before deletion; SCM removes this key when its last handle closes.
        string? imagePath;
        using (var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{SimulatorManagement.ServiceName}"))
        {
            imagePath = key?.GetValue("ImagePath", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
        }

        var directory = GetInstallerDirectory(imagePath);
        ChangeState(false);
        var result = await RunServiceControlAsync(["delete", SimulatorManagement.ServiceName]).ConfigureAwait(false);
        const int markedForDeletion = 1072;
        if (result is not (0 or ServiceMissing or markedForDeletion))
        {
            return result;
        }

        var deadline = Stopwatch.GetTimestamp();
        while (!IsServiceMissing())
        {
            if (Stopwatch.GetElapsedTime(deadline) >= TimeSpan.FromSeconds(TransitionTimeoutSeconds))
            {
                return markedForDeletion;
            }

            const int pollingMilliseconds = 200;
            await Task.Delay(pollingMilliseconds).ConfigureAwait(false);
        }

        if (directory is not null)
        {
            DeleteMatchingPayload(new(AppContext.BaseDirectory), directory);
        }

        return 0;
    }

    /// <summary>Recognizes only the exact protected desktop installer layout.</summary>
    /// <param name="imagePath">The unexpanded SCM executable command.</param>
    /// <returns>The proven installer directory, or null for a manual registration.</returns>
    [SupportedOSPlatform("windows")]
    internal static DirectoryInfo? GetInstallerDirectory(string? imagePath)
    {
        if (imagePath is null || imagePath.Length < 3 || imagePath[0] != '"' || imagePath[^1] != '"')
        {
            return null;
        }

        var executable = imagePath[1..^1];
        if (!IsCanonicalHostImage(executable))
        {
            return null;
        }

        var directory = new DirectoryInfo(Path.GetDirectoryName(executable)!);
        if (!HasInstallerLayout(directory))
        {
            return null;
        }

        return HasInstallerSecurity(directory) ? directory : null;
    }

    /// <summary>Deletes only matching shipped files, retaining unknown content and symbolic links.</summary>
    /// <param name="source">The current adjacent shipped payload.</param>
    /// <param name="destination">The proven installer directory.</param>
    internal static void DeleteMatchingPayload(DirectoryInfo source, DirectoryInfo destination)
    {
        if (!source.Exists || !destination.Exists
            || (source.Attributes & FileAttributes.ReparsePoint) != 0 || (destination.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            return;
        }

        foreach (var file in destination.EnumerateFiles())
        {
            var shipped = new FileInfo(Path.Combine(source.FullName, file.Name));
            if (!IsMatchingCandidate(file, shipped))
            {
                continue;
            }

            bool matches;
            using (var installedStream = file.OpenRead())
            using (var shippedStream = shipped.OpenRead())
            {
                matches = CryptographicOperations.FixedTimeEquals(SHA256.HashData(installedStream), SHA256.HashData(shippedStream));
            }

            if (matches)
            {
                file.Delete();
            }
        }

        foreach (var child in destination.EnumerateDirectories())
        {
            DeleteMatchingPayload(new(Path.Combine(source.FullName, child.Name)), child);
        }

        using var entries = destination.EnumerateFileSystemInfos().GetEnumerator();
        if (!entries.MoveNext())
        {
            destination.Delete();
        }
    }

    /// <summary>Checks the exact GUID directory under Program Files.</summary>
    /// <param name="directory">The candidate directory.</param>
    /// <returns>Whether the layout matches the desktop installer.</returns>
    private static bool HasInstallerLayout(DirectoryInfo directory)
    {
        var programFiles = new DirectoryInfo(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        const string prefix = "MockS7Plc-";
        return directory.Exists && !(!string.Equals(directory.Parent?.FullName, programFiles.FullName, StringComparison.OrdinalIgnoreCase)
            || !directory.Name.StartsWith(prefix, StringComparison.Ordinal)
            || !Guid.TryParseExact(directory.Name[prefix.Length..], "N", out _)
            || (directory.Attributes & FileAttributes.ReparsePoint) != 0
            || (programFiles.Attributes & FileAttributes.ReparsePoint) != 0);
    }

    /// <summary>Validates the canonical executable without command arguments.</summary>
    /// <param name="executable">The unquoted executable.</param>
    /// <returns>Whether it is a canonical host image.</returns>
    private static bool IsCanonicalHostImage(string executable) =>
        Path.IsPathFullyQualified(executable) && !executable.Contains('"')
        && string.Equals(Path.GetFullPath(executable), executable, StringComparison.OrdinalIgnoreCase)
        && string.Equals(Path.GetFileName(executable), "MockS7Plc.Host.exe", StringComparison.OrdinalIgnoreCase);

    /// <summary>Checks that ordinary users cannot modify installer files.</summary>
    /// <param name="directory">The candidate install directory.</param>
    /// <returns>Whether only privileged identities can write.</returns>
    [SupportedOSPlatform("windows")]
    private static bool HasInstallerSecurity(DirectoryInfo directory)
    {
        var security = directory.GetAccessControl();
        if (!security.AreAccessRulesProtected)
        {
            return false;
        }

        var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
        var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        var owner = security.GetOwner(typeof(SecurityIdentifier));
        if (!administrators.Equals(owner) && !system.Equals(owner))
        {
            return false;
        }

        const FileSystemRights writeRights = FileSystemRights.Write | FileSystemRights.Delete | FileSystemRights.DeleteSubdirectoriesAndFiles
            | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;
        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            if (rule.AccessControlType == AccessControlType.Allow && (rule.FileSystemRights & writeRights) != 0
            && !rule.IdentityReference.Equals(administrators) && !rule.IdentityReference.Equals(system))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Excludes user content and links from payload matching.</summary>
    /// <param name="file">The installed file.</param>
    /// <param name="shipped">The current payload counterpart.</param>
    /// <returns>Whether binary comparison is permitted.</returns>
    private static bool IsMatchingCandidate(FileInfo file, FileInfo shipped)
    {
        var knownExtension = Array.IndexOf(BundleExtensions, file.Extension) >= 0;
        var hostMetadata = IsHostMetadata(file.Name);
        return (knownExtension || hostMetadata) && shipped.Exists
            && (file.Attributes & FileAttributes.ReparsePoint) == 0
            && (shipped.Attributes & FileAttributes.ReparsePoint) == 0
            && file.Length == shipped.Length;
    }

    /// <summary>Recognizes the exact generated host metadata files.</summary>
    /// <param name="name">The file name.</param>
    /// <returns>Whether this is shipped host metadata.</returns>
    private static bool IsHostMetadata(string name) =>
        name is "MockS7Plc.Host.deps.json" or "MockS7Plc.Host.runtimeconfig.json" or "MockS7Plc.Host.staticwebassets.endpoints.json";

    /// <summary>Runs the fixed Windows service control utility with a bounded wait.</summary>
    /// <param name="arguments">Separate SCM arguments.</param>
    /// <returns>The native utility exit code.</returns>
    /// <exception cref="System.ComponentModel.Win32Exception">The utility could not start.</exception>
    [SupportedOSPlatform("windows")]
    private static async Task<int> RunServiceControlAsync(string[] arguments)
    {
        var startInfo = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "sc.exe"))
        { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo) ?? throw new System.ComponentModel.Win32Exception(GeneralFailure);
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(TransitionTimeoutSeconds)).ConfigureAwait(false);
        return process.ExitCode;
    }
}
