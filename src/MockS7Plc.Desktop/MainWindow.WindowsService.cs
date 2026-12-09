// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.ServiceProcess;
using System.Windows;
using System.Windows.Controls;
using IoT.Driver.S7PlcRx.Simulator;

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>Manages the local Windows service without changing the simulation draft.</summary>
public partial class MainWindow
{
    /// <summary>The service start command.</summary>
    private const string StartServiceAction = "start";

    /// <summary>Whether a service status request is already in progress.</summary>
    private int _serviceRefreshing;

    /// <summary>Whether a Windows service action is in progress.</summary>
    private bool _serviceOperation;

    /// <summary>Refreshes the service state when its tab is opened.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, MainTabs) && ReferenceEquals(MainTabs.SelectedItem, WindowsServiceTab))
        {
            await RefreshWindowsServiceAsync();
        }
    }

    /// <summary>Refreshes the service state on request.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void RefreshService_Click(object sender, RoutedEventArgs e) => await RefreshWindowsServiceAsync();

    /// <summary>Installs the service.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void InstallService_Click(object sender, RoutedEventArgs e) => await ChangeWindowsServiceAsync("install");

    /// <summary>Starts the service and connects to its management endpoint.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void StartService_Click(object sender, RoutedEventArgs e) => await ChangeWindowsServiceAsync(StartServiceAction);

    /// <summary>Stops the service.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void StopService_Click(object sender, RoutedEventArgs e) => await ChangeWindowsServiceAsync("stop");

    /// <summary>Confirms and uninstalls the service without deleting saved simulations.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void UninstallService_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
            this,
            "Uninstall the MockS7Plc Windows service? A running simulator will stop and disconnect its PLC clients. Your saved simulations will be kept.",
            "Uninstall Windows service",
            MessageBoxButton.OKCancel,
            MessageBoxImage.Warning,
            MessageBoxResult.Cancel) == MessageBoxResult.OK)
        {
            await ChangeWindowsServiceAsync("uninstall");
        }
    }

    /// <summary>Runs a service operation through the common operation gate.</summary>
    /// <param name="action">The requested service action.</param>
    /// <returns>The operation result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private Task ChangeWindowsServiceAsync(string action) => RunAsync(async () =>
    {
        _serviceOperation = true;
        SetWindowsServiceButtons(null, false);
        WindowsServiceStatus.Text = $"Service operation in progress: {action}…";
        try
        {
            if (action == StartServiceAction)
            {
                var endpoint = new Uri($"http://127.0.0.1:{SimulatorManagement.DefaultPort}/api/status");
                using var probe = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                if (await TryReadHostAsync(endpoint, probe.Token) is { HostMode: "Console" })
                {
                    throw new InvalidOperationException($"A console simulator is using management port {endpoint.Port}. Stop the console simulator to free the port, then start the Windows service.");
                }
            }

            await WindowsServiceManager.RunAsync(action);
            if (action == StartServiceAction)
            {
                await ConnectWindowsServiceAsync();
            }
            else
            {
                Feedback.Text = action switch
                {
                    "install" => "Windows service installed. Start it when ready.",
                    "uninstall" => "Windows service uninstalled. Saved simulations were kept.",
                    _ => "Windows service stopped.",
                };
            }
        }
        finally
        {
            _serviceOperation = false;
            await RefreshWindowsServiceAsync();
        }
    });

    /// <summary>Reads and displays the Windows Service Control Manager state.</summary>
    /// <returns>The operation result.</returns>
    private async Task RefreshWindowsServiceAsync()
    {
        if (Interlocked.Exchange(ref _serviceRefreshing, 1) != 0)
        {
            return;
        }

        try
        {
            var status = await WindowsServiceManager.GetStatusAsync();
            if (!_serviceOperation)
            {
                WindowsServiceStatus.Text = status is null ? "Service is not installed." : $"Service status: {status}.";
                SetWindowsServiceButtons(status, true);
            }
        }
        catch (Exception exception)
        {
            WindowsServiceStatus.Text = $"Cannot read service status: {exception.Message}";
            SetWindowsServiceButtons(null, false);
        }
        finally
        {
            _ = Interlocked.Exchange(ref _serviceRefreshing, 0);
        }
    }

    /// <summary>Enables actions appropriate for the current service state.</summary>
    /// <param name="status">The service state, or null if not installed.</param>
    /// <param name="known">Whether the state was read successfully.</param>
    private void SetWindowsServiceButtons(ServiceControllerStatus? status, bool known)
    {
        InstallServiceButton.IsEnabled = known && status is null;
        StartServiceButton.IsEnabled = known && status == ServiceControllerStatus.Stopped;
        StopServiceButton.IsEnabled = known && status == ServiceControllerStatus.Running;
        UninstallServiceButton.IsEnabled = known && status is ServiceControllerStatus.Stopped or ServiceControllerStatus.Running;
    }

    /// <summary>Waits for the service host to identify itself before switching the connection.</summary>
    /// <returns>The operation result.</returns>
    /// <exception cref="InvalidOperationException">The endpoint belongs to another host or the service does not become reachable.</exception>
    private async Task ConnectWindowsServiceAsync()
    {
        var baseAddress = new Uri($"http://127.0.0.1:{SimulatorManagement.DefaultPort}/");
        var endpoint = new Uri(baseAddress, "api/status");
        using var deadline = new CancellationTokenSource(HostStartupTimeout);
        using var retry = new PeriodicTimer(HostRetryDelay);
        try
        {
            while (!deadline.IsCancellationRequested)
            {
                if (await TryReadHostAsync(endpoint, deadline.Token) is { } status)
                {
                    if (!string.Equals(status.HostMode, "Windows Service", StringComparison.Ordinal))
                    {
                        throw new InvalidOperationException($"The management port {endpoint.Port} belongs to a {status.HostMode ?? "different"} host. Stop that host and try again.");
                    }

                    ServiceUrl.Text = baseAddress.ToString().TrimEnd('/');
                    ReportHostStartup(status);
                    return;
                }

                _ = await retry.WaitForNextTickAsync(deadline.Token);
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested)
        {
            // Report a clear startup timeout below.
        }

        throw new InvalidOperationException($"The Windows service started but its management endpoint did not respond on port {endpoint.Port}. Check the service logs and refresh its status.");
    }
}
