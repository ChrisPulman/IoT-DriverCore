// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Simulator;

namespace IoT.Driver.MockS7Plc.Tests;

/// <summary>Tests which files are removed when the Windows service is uninstalled.</summary>
public sealed class WindowsServiceCommandsTests
{
    /// <summary>Preserves simulations, changed binaries, and the original payload.</summary>
    /// <param name="libraryExtension">The bundled runtime library extension.</param>
    /// <param name="cancellationToken">The test cancellation token.</param>
    /// <returns>The test operation.</returns>
    [Test]
    [Arguments(".dll")]
    [Arguments(".a")]
    [Arguments(".dylib")]
    [Arguments(".so")]
    [Timeout(30_000)]
    public async Task UninstallCleanup_RemovesMatchingPayloadAndKeepsSavedSimulation(string libraryExtension, CancellationToken cancellationToken)
    {
        var workspace = Directory.CreateTempSubdirectory("MockS7Plc-uninstall-");
        try
        {
            var bundled = workspace.CreateSubdirectory("bundled");
            var installed = workspace.CreateSubdirectory("installed");
            var installedMetadata = Path.Combine(installed.FullName, "MockS7Plc.Host.deps.json");
            var installedSimulation = Path.Combine(installed.FullName, "simulation.json");
            var installedChangedBinary = Path.Combine(installed.FullName, "Modified.dll");
            var libraryName = $"Library{libraryExtension}";
            var bundledLibrary = Path.Combine(bundled.CreateSubdirectory("runtime").FullName, libraryName);
            var installedRuntime = installed.CreateSubdirectory("runtime");
            var installedLibrary = Path.Combine(installedRuntime.FullName, libraryName);
            const string simulation = "{\"tags\":[{\"path\":\"Simulator.Count\",\"dataType\":\"DInt\",\"value\":\"42\"}]}";

            await File.WriteAllTextAsync(Path.Combine(bundled.FullName, "MockS7Plc.Host.deps.json"), "{}", cancellationToken);
            await File.WriteAllTextAsync(installedMetadata, "{}", cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(bundled.FullName, "simulation.json"), simulation, cancellationToken);
            await File.WriteAllTextAsync(installedSimulation, simulation, cancellationToken);
            await File.WriteAllTextAsync(Path.Combine(bundled.FullName, "Modified.dll"), "old", cancellationToken);
            await File.WriteAllTextAsync(installedChangedBinary, "new", cancellationToken);
            await File.WriteAllTextAsync(bundledLibrary, "library", cancellationToken);
            await File.WriteAllTextAsync(installedLibrary, "library", cancellationToken);

            WindowsServiceCommands.DeleteMatchingPayload(bundled, installed);

            await Assert.That(File.Exists(installedMetadata)).IsFalse();
            await Assert.That(Directory.Exists(installedRuntime.FullName)).IsFalse();
            await Assert.That(await File.ReadAllTextAsync(installedSimulation, cancellationToken)).IsEqualTo(simulation);
            await Assert.That(await File.ReadAllTextAsync(installedChangedBinary, cancellationToken)).IsEqualTo("new");
            await Assert.That(File.Exists(bundledLibrary)).IsTrue();
        }
        finally
        {
            workspace.Delete(recursive: true);
        }
    }
}
