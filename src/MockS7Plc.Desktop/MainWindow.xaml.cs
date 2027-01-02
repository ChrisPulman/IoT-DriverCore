// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using IoT.Driver.S7PlcRx.Simulator;

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>Service configuration and live inspection window.</summary>
[System.Diagnostics.DebuggerDisplay("MainWindow: {_client}")]
public partial class MainWindow : IDisposable
{
    /// <summary>The maximum supported PDU size.</summary>
    private const int MaximumPduLength = 8192;

    /// <summary>The PDU preset that resolves to the selected family's limit.</summary>
    private const string FamilyDefault = "Family default";

    /// <summary>The listener port preset that lets Windows allocate a free port.</summary>
    private const string AutomaticPort = "Auto";

    /// <summary>HTTP client for the service.</summary>
    private readonly HttpClient _client = new() { Timeout = TimeSpan.FromSeconds(10) };

    /// <summary>Status refresh timer.</summary>
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    /// <summary>Whether one background status request is in flight.</summary>
    private bool _refreshing;

    /// <summary>Atomic operation latch.</summary>
    private int _busy;

    /// <summary>The connection settings loaded before editing the visible fields.</summary>
    private SimulatorConnectionSettings _loadedConnection = new();

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        WindowsServiceDescription.Text = $"The service uses local management port {SimulatorManagement.DefaultPort}. "
            + "Starting it connects this window when the service is ready; your current draft remains unchanged.";
        _client.DefaultRequestHeaders.Add(SimulatorManagement.ClientHeader, SimulatorManagement.ClientVersion);
        Areas.ItemsSource = new ObservableCollection<AreaRow>();
        Tags.ItemsSource = new ObservableCollection<TagRow>();
        PlcFamily.ItemsSource = SimulatorPlcProfiles.All;
        Address.ItemsSource = new[] { "127.0.0.1", "0.0.0.0", "::1", "::" };
        Address.ToolTip = "127.0.0.1: loopback; 0.0.0.0: all IPv4 interfaces. Type a custom IP address.";
        ClassicPort.ItemsSource = new[] { "102", "1102", "10102", AutomaticPort };
        SymbolicPort.ItemsSource = new[] { "1103", "102", "11103", AutomaticPort };
        DataSourceMode.ItemsSource = new[] { "Simulation", "Beckhoff ADS" };
        AdsPort.ItemsSource = new[] { "801", "802", "803", "804", "851", "852", "853", "854" };
        Pdu.ItemsSource = new[] { FamilyDefault, "240", "480", "960" };
        Rack.ItemsSource = new[] { string.Empty, "0", "1" };
        Slot.ItemsSource = new[] { string.Empty, "0", "1", "2", "3" };
        var areaNames = new[] { "Input", "Output", "Memory", "DataBlock", "Timer", "Counter" };
        MemoryArea.ItemsSource = areaNames;
        AreaColumn.ItemsSource = areaNames;
        TypeColumn.ItemsSource = new[] { "Bool", "SInt", "USInt", "Byte", "Int", "UInt", "Word", "DInt", "UDInt", "DWord", "LInt", "ULInt", "LWord", "Real", "LReal", "String", "WString" };
        LoadConfiguration(SimulatorPlcProfiles.CreateConfiguration(SimulatorPlcType.S71500));
        _timer.Tick += Refresh_Tick;
        _timer.Start();
        Closed += (_, _) => Dispose();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the service client and stops polling.</summary>
    /// <param name="disposing">Whether managed resources should be released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _timer.Stop();
        _timer.Tick -= Refresh_Tick;
        _client.Dispose();
    }

    /// <summary>Parses a numeric input.</summary>
    /// <param name="box">Numeric input.</param>
    /// <returns>The parsed integer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Number(TextBox box) => int.Parse(box.Text, CultureInfo.InvariantCulture);

    /// <summary>Reads an optional byte override.</summary>
    /// <param name="box">The input field.</param>
    /// <returns>The supplied override or null.</returns>
    private static byte? OptionalByte(ComboBox box) => string.IsNullOrWhiteSpace(box.Text) ? null : (byte)ParseNumber(box.Text, box.Name, 0, byte.MaxValue);

    /// <summary>Parses a numeric preset or custom value.</summary>
    /// <param name="text">The selected value.</param>
    /// <param name="name">The setting label.</param>
    /// <param name="minimum">The minimum value.</param>
    /// <param name="maximum">The maximum value.</param>
    /// <param name="zeroPreset">An optional label that resolves to zero.</param>
    /// <returns>The numeric value.</returns>
    /// <exception cref="InvalidOperationException">The value is not a supported number.</exception>
    private static int ParseNumber(string text, string name, int minimum, int maximum, string? zeroPreset = null)
    {
        if (string.Equals(text, zeroPreset, StringComparison.Ordinal))
        {
            return 0;
        }

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) || value < minimum || value > maximum)
        {
            throw new InvalidOperationException($"{name}: enter a whole number from {minimum} to {maximum}, or choose a listed preset.");
        }

        return value;
    }

    /// <summary>Reads an optional text override.</summary>
    /// <param name="box">The input field.</param>
    /// <returns>The trimmed override or null.</returns>
    private static string? OptionalText(TextBox box) => string.IsNullOrWhiteSpace(box.Text) ? null : box.Text.Trim();

    /// <summary>Commits pending grid edits.</summary>
    /// <param name="grid">The edited table.</param>
    /// <exception cref="InvalidOperationException">Thrown when <c>!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true)</c>.</exception>
    private static void Commit(DataGrid grid)
    {
        if (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true))
        {
            throw new InvalidOperationException("Correct invalid table values before saving.");
        }
    }

    /// <summary>Reports service error details.</summary>
    /// <param name="response">The HTTP response.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>!response.IsSuccessStatusCode</c>.</exception>
    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var fallback = $"The host returned HTTP {(int)response.StatusCode} ({response.StatusCode}).";
        throw new InvalidOperationException(await ReadProblemAsync(response) ?? fallback);
    }

    /// <summary>Extracts actionable details from a management error response.</summary>
    /// <param name="response">The management error.</param>
    /// <returns>The problem detail, if the host supplied one.</returns>
    private static async Task<string?> ReadProblemAsync(HttpResponseMessage response)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var problem = await JsonDocument.ParseAsync(stream);
            return problem.RootElement.ValueKind == JsonValueKind.Object
                && problem.RootElement.TryGetProperty("detail", out var detail)
                && detail.ValueKind == JsonValueKind.String
                ? detail.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Displays a configured port with its Auto preset when applicable.</summary>
    /// <param name="port">The configured listener port.</param>
    /// <returns>The preset or explicit port number.</returns>
    private static string FormatPort(int port) => port == 0 ? AutomaticPort : port.ToString(CultureInfo.InvariantCulture);

    /// <summary>Updates effective family capabilities without replacing connection overrides.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private void PlcFamily_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PlcFamily.SelectedItem is not SimulatorPlcProfile profile)
        {
            return;
        }

        EnableSymbolic.IsEnabled = profile.SupportsSymbolic;
        if (!profile.SupportsSymbolic)
        {
            EnableSymbolic.Checked = false;
        }

        FamilyCapability.Text = profile.SupportsSymbolic
            ? "Simulator capability: classic S7 and symbolic S7CommPlus. Family selection preserves overrides."
            : "Simulator capability: classic S7 only. Symbolic S7CommPlus is unavailable for this family.";
    }

    /// <summary>Applies the selected family's suggested connection settings.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private void ApplyDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (PlcFamily.SelectedItem is not SimulatorPlcProfile profile)
        {
            return;
        }

        Rack.Text = profile.DefaultRack.ToString(CultureInfo.InvariantCulture);
        Slot.Text = profile.DefaultSlot.ToString(CultureInfo.InvariantCulture);
        var defaults = SimulatorPlcProfiles.CreateConfiguration(profile.PlcType);
        Address.Text = defaults.Address;
        ClassicPort.Text = defaults.ClassicPort.ToString(CultureInfo.InvariantCulture);
        SymbolicPort.Text = defaults.SymbolicPort.ToString(CultureInfo.InvariantCulture);
        Pdu.Text = FamilyDefault;
        OrderCode.Text = profile.DefaultOrderCode;
        CpuName.Text = profile.Name;
        ClassicTsap.Text = string.Empty;
        EnableClassic.Checked = true;
        EnableSymbolic.Checked = profile.SupportsSymbolic;
        Feedback.Text = "Family connection defaults applied locally. Apply to host to restart listeners.";
    }

    /// <summary>Builds the service endpoint.</summary>
    /// <param name="path">The API path.</param>
    /// <returns>The operation result.</returns>
    /// <exception cref="InvalidOperationException">The service URL is invalid.</exception>
    private Uri Endpoint(string path)
    {
        if (!Uri.TryCreate($"{ServiceUrl.Text.Trim().TrimEnd('/')}/", UriKind.Absolute, out var address) || (address.Scheme != "http" && address.Scheme != "https"))
        {
            throw new InvalidOperationException("Enter an absolute HTTP or HTTPS service URL.");
        }

        return new(address, path);
    }

    /// <summary>Runs an operation and reports failures.</summary>
    /// <param name="operation">The service operation.</param>
    /// <returns>The operation result.</returns>
    private async Task RunAsync(Func<Task> operation)
    {
        if (Interlocked.Exchange(ref _busy, 1) != 0)
        {
            Feedback.Text = "A service operation is in progress. Try again when it completes.";
            return;
        }

        try
        {
            await operation();
        }
        catch (Exception exception)
        {
            Feedback.Text = exception is HttpRequestException { HttpRequestError: HttpRequestError.ConnectionError }
                ? $"No host responds at {ServiceUrl.Text}. Check the URL, start the Windows service, or choose Start local simulator."
                : exception.Message;
        }
        finally
        {
            _ = Interlocked.Exchange(ref _busy, 0);
        }
    }

    /// <summary>Reads the current service status.</summary>
    /// <returns>The service status snapshot.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>await _client.GetFromJsonAsync&lt;SimulatorStatus&gt;(Endpoint("api/status"))</c> is <see langword="null"/>.</exception>
    private async Task<SimulatorStatus> StatusAsync() =>
        await _client.GetFromJsonAsync<SimulatorStatus>(Endpoint("api/status"))
        ?? throw new InvalidOperationException("The service returned an empty status.");

    /// <summary>Displays listener statistics without replacing edits.</summary>
    /// <param name="status">The service snapshot.</param>
    private void ShowStatus(SimulatorStatus status)
    {
        Statistics.Text =
            $"Classic {(status.ClassicPort == 0 ? "disabled" : $":{status.ClassicPort}")} · {status.ClassicClients} clients · {status.ClassicReads} reads / {status.ClassicWrites} writes     |     "
            + $"Symbolic {(status.SymbolicPort == 0 ? "disabled" : $":{status.SymbolicPort}")} · {status.SymbolicClients} clients · {status.SymbolicReads} reads / {status.SymbolicWrites} writes";
        CertificatePin.Text = status.CertificateSha256;
        HostDetails.Text = $"Host: {status.HostMode ?? "Connected"} · Configuration: {status.ConfigurationPath ?? "not reported"}";
        HostDetails.Visibility = Visibility.Visible;
        StartupError.Text = status.StartupError ?? string.Empty;
        StartupError.Visibility = status.StartupError is null ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Refreshes service statistics.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void Refresh_Tick(object? sender, EventArgs e)
    {
        if (WindowsServiceTab.IsSelected && Volatile.Read(ref _busy) == 0)
        {
            await RefreshWindowsServiceAsync();
        }

        if (AutoRefresh.IsChecked != true || _refreshing || Volatile.Read(ref _busy) != 0)
        {
            return;
        }

        _refreshing = true;
        var url = ServiceUrl.Text;
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            var status = await TryReadHostAsync(Endpoint("api/status"), timeout.Token);
            if (Volatile.Read(ref _busy) == 0 && string.Equals(url, ServiceUrl.Text, StringComparison.Ordinal))
            {
                if (status is null)
                {
                    ShowDisconnected();
                }
                else
                {
                    ShowStatus(status);
                }
            }
        }
        catch (InvalidOperationException)
        {
            ShowDisconnected();
        }
        finally
        {
            _refreshing = false;
        }
    }

    /// <summary>Clears host information when the status endpoint cannot be reached.</summary>
    private void ShowDisconnected()
    {
        Statistics.Text = "Service disconnected";
        CertificatePin.Text = string.Empty;
        HostDetails.Visibility = Visibility.Collapsed;
        StartupError.Visibility = Visibility.Collapsed;
    }

    /// <summary>Loads service configuration into the editor.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void Load_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var status = await StatusAsync();
        LoadConfiguration(status.Configuration);
        _simulationFile = null;
        ShowStatus(status);
        Feedback.Text = "Host configuration loaded. Edits stay local until applied.";
    });

    /// <summary>Replaces the local draft with a simulation.</summary>
    /// <param name="configuration">The simulation to edit.</param>
    private void LoadConfiguration(SimulatorConfiguration configuration)
    {
        LoadDataSource(configuration.DataSource);
        Address.Text = configuration.Address;
        ClassicPort.Text = FormatPort(configuration.ClassicPort);
        SymbolicPort.Text = FormatPort(configuration.SymbolicPort);
        Pdu.Text = configuration.PduLength == 0 ? FamilyDefault : configuration.PduLength.ToString(CultureInfo.InvariantCulture);
        var connection = configuration.Connection;
        _loadedConnection = connection;
        var profile = SimulatorPlcProfiles.Get(connection.PlcType);
        PlcFamily.SelectedItem = profile;
        EnableClassic.Checked = connection.EnableClassic;
        EnableSymbolic.Checked = profile.SupportsSymbolic && connection.EnableSymbolic.GetValueOrDefault(true);
        Rack.Text = connection.Rack?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        Slot.Text = connection.Slot?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        ClassicTsap.Text = connection.ClassicTsap ?? string.Empty;
        LoadIdentity(connection);
        var areas = new ObservableCollection<AreaRow>();
        foreach (var area in configuration.Areas)
        {
            areas.Add(new AreaRow { Area = area.Area, DbNumber = area.DbNumber, Size = area.Size });
        }

        Areas.ItemsSource = areas;
        var tags = new ObservableCollection<TagRow>();
        foreach (var tag in configuration.Tags)
        {
            tags.Add(new TagRow { Path = tag.Path, DataType = tag.DataType, Value = tag.Value, StringLength = tag.StringLength, AdsSymbol = tag.AdsSymbol });
        }

        Tags.ItemsSource = tags;
        UpdateTagChoices(configuration.Tags);
        SaveButton.IsEnabled = true;
        ImportButton.IsEnabled = true;
        ImportWarnings.Visibility = Visibility.Collapsed;
    }

    /// <summary>Loads data source settings into the draft editor.</summary>
    /// <param name="source">The saved data source settings.</param>
    private void LoadDataSource(SimulatorDataSourceSettings source)
    {
        DataSourceMode.SelectedIndex = source.Mode == SimulatorDataSourceMode.BeckhoffAds ? 1 : 0;
        AmsNetId.Text = source.AmsNetId;
        AdsPort.SelectedValue = source.Port.ToString(CultureInfo.InvariantCulture);
        AdsSubscriptionRoot.Text = source.SubscriptionRoot;
    }

    /// <summary>Loads optional CPU identity fields.</summary>
    /// <param name="connection">The connection settings.</param>
    private void LoadIdentity(SimulatorConnectionSettings connection)
    {
        CpuName.Text = connection.CpuName ?? string.Empty;
        OrderCode.Text = connection.OrderCode ?? string.Empty;
    }

    /// <summary>Runs an operation and reports failures.</summary>
    /// <summary>Saves configuration to the service.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void Save_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var configuration = ReadConfiguration();
        using var response = await _client.PutAsJsonAsync(Endpoint("api/configuration"), configuration);
        await EnsureSuccessAsync(response);
        var status = await response.Content.ReadFromJsonAsync<SimulatorStatus>();
        if (status is not null)
        {
            ShowStatus(status);
        }

        UpdateTagChoices(configuration.Tags);
        Feedback.Text = "Configuration applied to the host.";
    });

    /// <summary>Lists configured symbols for selection while preserving the current path.</summary>
    /// <param name="tags">The configured symbolic tags.</param>
    private void UpdateTagChoices(SimulatorTag[] tags)
    {
        var current = TagPath.Text;
        var paths = new string[tags.Length];
        for (var index = 0; index < tags.Length; index++)
        {
            paths[index] = tags[index].Path;
        }

        Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
        TagPath.ItemsSource = paths;
        TagPath.Text = current;
    }

    /// <summary>Reads the local draft after committing table edits.</summary>
    /// <returns>The draft simulation.</returns>
    private SimulatorConfiguration ReadConfiguration()
    {
        ValidateAddress();
        Commit(Areas);
        Commit(Tags);
        var areaRows = (ObservableCollection<AreaRow>)Areas.ItemsSource;
        var areas = new SimulatorArea[areaRows.Count];
        for (var index = 0; index < areaRows.Count; index++)
        {
            var area = areaRows[index];
            areas[index] = new(area.Area, area.DbNumber, area.Size);
        }

        var tagRows = (ObservableCollection<TagRow>)Tags.ItemsSource;
        var tags = new SimulatorTag[tagRows.Count];
        for (var index = 0; index < tagRows.Count; index++)
        {
            var tag = tagRows[index];
            tags[index] = new(tag.Path, tag.DataType, tag.Value) { StringLength = tag.StringLength, AdsSymbol = string.IsNullOrWhiteSpace(tag.AdsSymbol) ? null : tag.AdsSymbol.Trim() };
        }

        return new(
            Address.Text.Trim(),
            ParseNumber(ClassicPort.Text, "Classic port", 0, ushort.MaxValue, AutomaticPort),
            ParseNumber(SymbolicPort.Text, "Symbolic port", 0, ushort.MaxValue, AutomaticPort),
            (ushort)ParseNumber(Pdu.Text, "PDU length", 0, MaximumPduLength, FamilyDefault),
            areas,
            tags)
        {
            DataSource = new SimulatorDataSourceSettings
            {
                Mode = DataSourceMode.SelectedIndex == 1 ? SimulatorDataSourceMode.BeckhoffAds : SimulatorDataSourceMode.Simulation,
                AmsNetId = AmsNetId.Text.Trim(),
                Port = ParseNumber(AdsPort.Text, "ADS port", 1, ushort.MaxValue),
                SubscriptionRoot = ReadSubscriptionRoot(),
            },
            Connection = _loadedConnection with
            {
                PlcType = ((SimulatorPlcProfile)PlcFamily.SelectedItem).PlcType,
                EnableClassic = EnableClassic.Checked,
                EnableSymbolic = EnableSymbolic.IsEnabled && EnableSymbolic.Checked,
                Rack = OptionalByte(Rack),
                Slot = OptionalByte(Slot),
                ClassicTsap = OptionalText(ClassicTsap),
                CpuName = OptionalText(CpuName),
                OrderCode = OptionalText(OrderCode),
            },
        };
    }

    /// <summary>Checks the listener address before saving or applying a draft.</summary>
    /// <exception cref="InvalidOperationException">The address is not a numeric IP address.</exception>
    private void ValidateAddress()
    {
        if (!System.Net.IPAddress.TryParse(Address.Text.Trim(), out _))
        {
            throw new InvalidOperationException("Listen address: choose 127.0.0.1 for local clients, 0.0.0.0 for all IPv4 interfaces, or enter a valid IP address.");
        }
    }

    /// <summary>Runs an operation and reports failures.</summary>
    /// <summary>Reads classic memory bytes.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void ReadMemory_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var path = $"api/memory?area={Uri.EscapeDataString(MemoryArea.Text.Trim())}&dbNumber={Number(MemoryDb)}&offset={Number(MemoryOffset)}&length={Number(MemoryLength)}";
        var value = await _client.GetFromJsonAsync<SimulatorMemoryValue>(Endpoint(path));
        MemoryHex.Text = value?.Hex ?? string.Empty;
        Feedback.Text = "Memory read completed.";
    });

    /// <summary>Writes classic memory bytes.</summary>
    /// <summary>Runs an operation and reports failures.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void WriteMemory_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var request = new SimulatorMemoryWrite(
            MemoryArea.Text.Trim(),
            ushort.Parse(MemoryDb.Text, CultureInfo.InvariantCulture),
            Number(MemoryOffset),
            MemoryHex.Text);
        using var response = await _client.PutAsJsonAsync(Endpoint("api/memory"), request);
        await EnsureSuccessAsync(response);
        Feedback.Text = "Memory bytes written.";
    });

    /// <summary>Reads a symbolic value.</summary>
    /// <summary>Runs an operation and reports failures.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void ReadTag_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        var endpoint = Endpoint($"api/tag?path={Uri.EscapeDataString(TagPath.Text.Trim())}");
        using var response = await _client.GetAsync(endpoint);
        await EnsureSuccessAsync(response);
        var tag = await response.Content.ReadFromJsonAsync<SimulatorTag>()
            ?? throw new InvalidOperationException("The service returned an empty symbol.");
        TagValue.Text = tag.Value;
        TagType.Text = $"Data type: {tag.DataType}";
        Feedback.Text = "Symbol value read completed.";
    });

    /// <summary>Runs an operation and reports failures.</summary>
    /// <summary>Writes a symbolic value.</summary>
    /// <param name="sender">The event source.</param>
    /// <param name="e">The event arguments.</param>
    private async void WriteTag_Click(object sender, RoutedEventArgs e) => await RunAsync(async () =>
    {
        using var response = await _client.PutAsJsonAsync(Endpoint("api/tag"), new SimulatorTagWrite(TagPath.Text.Trim(), TagValue.Text));
        await EnsureSuccessAsync(response);
        Feedback.Text = "Symbol value written.";
    });
}
