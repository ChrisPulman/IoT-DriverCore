// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using IoT.Driver.S7PlcRx.Simulator;
using Microsoft.Win32;

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>Opens portable simulations and launches a local console host.</summary>
public partial class MainWindow
{
    /// <summary>The dialog filter for portable simulations.</summary>
    private const string SimulationFilter = "Simulator configuration (*.json)|*.json";

    /// <summary>The filename of a published or built simulator host.</summary>
    private const string HostExecutable = "MockS7Plc.Host.exe";

    /// <summary>The limit for waiting for a launched host.</summary>
    private static readonly TimeSpan HostStartupTimeout = TimeSpan.FromSeconds(15);

    /// <summary>The delay between connection attempts during startup.</summary>
    private static readonly TimeSpan HostRetryDelay = TimeSpan.FromMilliseconds(250);

    /// <summary>The current draft's portable file path.</summary>
    private string? _simulationFile;

    /// <summary>The most recently selected simulator host executable.</summary>
    private string? _hostExecutable;

    /// <summary>Reads a saved simulation and points to the source of a JSON error.</summary>
    /// <param name="path">The selected configuration path.</param>
    /// <returns>The stored simulation.</returns>
    /// <exception cref="InvalidDataException">The JSON is malformed or is missing an essential section.</exception>
    private static async Task<SimulatorConfiguration> ReadSimulationAsync(string path)
    {
        SimulatorConfiguration configuration;
        try
        {
            configuration = await SimulatorConfigurationFiles.ReadAsync(path, CancellationToken.None);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"Check JSON at line {(exception.LineNumber ?? 0) + 1} ({exception.Path ?? "$"}) in '{Path.GetFileName(path)}'.",
                exception);
        }

        if (configuration.Areas is null || configuration.Tags is null || configuration.Connection is null || configuration.DataSource is null)
        {
            throw new InvalidDataException("The simulation file needs non-null areas, tags, connection settings, and data source settings.");
        }

        return configuration;
    }

    /// <summary>Loads a portable configuration into the editor without contacting a host.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void OpenSimulation_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Open saved simulation", Filter = SimulationFilter };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        await RunAsync(async () =>
        {
            var configuration = await ReadSimulationAsync(dialog.FileName);
            LoadConfiguration(configuration);
            _simulationFile = dialog.FileName;
            Feedback.Text = $"Loaded {configuration.Tags.Length:N0} tags from '{Path.GetFileName(_simulationFile)}'. Apply to a host or start a local simulator.";
        });
    }

    /// <summary>Saves the current draft as a reusable file.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void SaveSimulationAs_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Title = "Save simulation as", Filter = SimulationFilter, FileName = Path.GetFileName(_simulationFile) ?? "simulation.json" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        await RunAsync(async () =>
        {
            await SimulatorConfigurationFiles.WriteAsync(dialog.FileName, ReadConfiguration(), CancellationToken.None);
            _simulationFile = dialog.FileName;
            Feedback.Text = $"Saved '{Path.GetFileName(_simulationFile)}'.";
        });
    }

    /// <summary>Checks the draft using the same validation the host applies before opening listeners.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void ValidateSimulation_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var configuration = ReadConfiguration();
        using var response = await _client.PostAsJsonAsync(Endpoint("api/validate"), configuration);
        await EnsureSuccessAsync(response);
        Feedback.Text = "Settings verified. Apply to host to start the listeners with this configuration.";
    });

    /// <summary>Starts a local console host and connects after the management endpoint is ready.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    /// <exception cref="InvalidOperationException">The address is invalid or the console host could not start.</exception>
    private async void StartLocalSimulator_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var endpoint = Endpoint("api/status");
        if (!endpoint.IsLoopback || endpoint.Scheme != Uri.UriSchemeHttp || endpoint.Port == 0)
        {
            throw new InvalidOperationException("Enter a local HTTP address such as http://127.0.0.1:8102 to start a simulator.");
        }

        using var probe = new CancellationTokenSource(HostRetryDelay);
        if (await TryReadHostAsync(endpoint, probe.Token) is { } existing)
        {
            ReportHostStartup(existing);
            return;
        }

        var executable = SelectHostExecutable();
        if (executable is null)
        {
            return;
        }

        using var started = Process.Start(CreateHostStartInfo(executable, endpoint.Port))
            ?? throw new InvalidOperationException("Windows did not start the simulator host.");
        var status = await WaitForHostAsync(started, endpoint);
        ReportHostStartup(status);
    });

    /// <summary>Finds the local host or lets the user point to its executable.</summary>
    /// <returns>The host executable, or null when the user cancels.</returns>
    private string? SelectHostExecutable()
    {
        var candidate = _hostExecutable ?? Path.Combine(AppContext.BaseDirectory, "Host", HostExecutable);
        if (File.Exists(candidate))
        {
            return candidate;
        }

        var dialog = new OpenFileDialog { Title = "Locate the MockS7Plc host executable", FileName = HostExecutable, Filter = $"MockS7Plc host|{HostExecutable}" };
        if (dialog.ShowDialog(this) != true)
        {
            return null;
        }

        _hostExecutable = dialog.FileName;
        return _hostExecutable;
    }

    /// <summary>Passes the selected management port and saved simulation to a local console.</summary>
    /// <param name="executable">The host executable.</param>
    /// <param name="port">The management API port.</param>
    /// <returns>The launch settings.</returns>
    private ProcessStartInfo CreateHostStartInfo(string executable, int port)
    {
        var startInfo = new ProcessStartInfo(executable) { WorkingDirectory = Path.GetDirectoryName(executable)!, UseShellExecute = false };
        startInfo.ArgumentList.Add("--management-port");
        startInfo.ArgumentList.Add(port.ToString(CultureInfo.InvariantCulture));
        if (_simulationFile is not null)
        {
            startInfo.ArgumentList.Add("--config");
            startInfo.ArgumentList.Add(_simulationFile);
        }

        return startInfo;
    }

    /// <summary>Checks for a reachable management endpoint.</summary>
    /// <param name="endpoint">The local status endpoint.</param>
    /// <param name="cancellationToken">The connection deadline.</param>
    /// <returns>The current host state, or null while the port is unavailable.</returns>
    private async Task<SimulatorStatus?> TryReadHostAsync(Uri endpoint, CancellationToken cancellationToken)
    {
        try
        {
            return await _client.GetFromJsonAsync<SimulatorStatus>(endpoint, cancellationToken);
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Waits for the new process to provide its management state.</summary>
    /// <param name="started">The host process.</param>
    /// <param name="endpoint">The management status endpoint.</param>
    /// <returns>The simulator status.</returns>
    /// <exception cref="InvalidOperationException">The process exited or did not become reachable.</exception>
    private async Task<SimulatorStatus> WaitForHostAsync(Process started, Uri endpoint)
    {
        using var deadline = new CancellationTokenSource(HostStartupTimeout);
        using var retry = new PeriodicTimer(HostRetryDelay);
        try
        {
            while (!started.HasExited && !deadline.IsCancellationRequested)
            {
                if (await TryReadHostAsync(endpoint, deadline.Token) is { } status)
                {
                    return status;
                }

                _ = await retry.WaitForNextTickAsync(deadline.Token);
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            // Report startup timeout with the requested port below.
        }

        var reason = started.HasExited ? $"exited with code {started.ExitCode}" : "did not respond in time";
        throw new InvalidOperationException($"The simulator {reason}. Check its console output and the management port {endpoint.Port}.");
    }

    /// <summary>Reports the attached host while preserving current edits.</summary>
    /// <param name="status">The host status.</param>
    private void ReportHostStartup(SimulatorStatus status)
    {
        ShowStatus(status);
        Feedback.Text = status.StartupError ?? "Simulator connected. Load its settings or apply your draft.";
    }
}
