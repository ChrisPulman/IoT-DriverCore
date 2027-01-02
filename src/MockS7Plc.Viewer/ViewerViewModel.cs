// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using ReactiveUI;
using ReactiveUI.Primitives;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Owns independent PLC sessions and their persisted connection settings.</summary>
internal sealed class ViewerViewModel : ReactiveObject, IAsyncDisposable
{
    /// <summary>The saved profile location.</summary>
    private readonly string _profilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MockS7Plc", "Viewer", "connections.json");

    /// <summary>The independently running sessions.</summary>
    private readonly ObservableCollection<PlcConnectionViewModel> _connections = [];

    /// <summary>The single initial load operation.</summary>
    private Task? _loadTask;

    /// <summary>The single shutdown operation.</summary>
    private Task? _disposeTask;

    /// <summary>The active manual save, if any.</summary>
    private Task _save = Task.CompletedTask;

    /// <summary>The release of the most recently removed profile.</summary>
    private Task _remove = Task.CompletedTask;

    /// <summary>Prevents replacing profiles that could not be read.</summary>
    private bool _canSave = true;

    /// <summary>Initializes a new instance of the <see cref="ViewerViewModel"/> class.</summary>
    public ViewerViewModel()
    {
        Connections = new(_connections);
        var canEdit = this.WhenAnyValue(static model => model.IsReady);
        AddConnection = ReactiveCommand.Create(AddDefaultConnection, canEdit);
        RemoveConnection = ReactiveCommand.CreateFromTask(
            () => _remove = RemoveSelectedAsync(),
            this.WhenAnyValue(static model => model.IsReady, static model => model.SelectedConnection, static (ready, selected) => ready && selected is not null));
        SaveProfiles = ReactiveCommand.CreateFromTask(() => _save = SaveProfilesAsync(), canEdit);
    }

    /// <summary>Gets the available independent PLC sessions.</summary>
    public ReadOnlyObservableCollection<PlcConnectionViewModel> Connections { get; }

    /// <summary>Gets or sets the displayed session without changing its connection.</summary>
    public PlcConnectionViewModel? SelectedConnection
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets the command to create a session.</summary>
    public ReactiveCommand<RxVoid, RxVoid> AddConnection { get; }

    /// <summary>Gets the command to dispose the selected session.</summary>
    public ReactiveCommand<RxVoid, RxVoid> RemoveConnection { get; }

    /// <summary>Gets the command to persist all connection settings.</summary>
    public ReactiveCommand<RxVoid, RxVoid> SaveProfiles { get; }

    /// <summary>Gets the profile storage status.</summary>
    public string ProfileStatus
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Loading connection profiles…";

    /// <summary>Gets whether profile editing is available.</summary>
    public bool IsReady
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <inheritdoc/>
    public ValueTask DisposeAsync() => new(_disposeTask ??= DisposeCoreAsync());

    /// <summary>Loads stored settings once, without automatically connecting.</summary>
    /// <returns>The profile load operation.</returns>
    internal Task LoadAsync() => _loadTask ??= LoadCoreAsync();

    /// <summary>Creates a uniquely named disconnected session.</summary>
    private void AddDefaultConnection()
    {
        var number = 1;
        while (ContainsName($"PLC {number}"))
        {
            number++;
        }

        var connection = new PlcConnectionViewModel(new($"PLC {number}", "127.0.0.1", "1103", string.Empty));
        _connections.Add(connection);
        SelectedConnection = connection;
    }

    /// <summary>Checks whether a generated connection name is already in use.</summary>
    /// <param name="name">The proposed name.</param>
    /// <returns>Whether a profile already uses the name.</returns>
    private bool ContainsName(string name)
    {
        foreach (var connection in _connections)
        {
            if (string.Equals(connection.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Reads profiles while preserving an unreadable source file.</summary>
    /// <returns>The profile load operation.</returns>
    private async Task LoadCoreAsync()
    {
        try
        {
            await using var stream = File.OpenRead(_profilePath);
            var profiles = await JsonSerializer.DeserializeAsync<PlcProfile?[]>(stream);
            if (profiles is null)
            {
                ReportLoadError("The profile document must contain an array.");
                return;
            }

            foreach (var profile in profiles)
            {
                if (profile is not null)
                {
                    _connections.Add(new(profile.Normalize(_connections.Count + 1)));
                }
            }

            SelectedConnection = _connections.Count == 0 ? null : _connections[0];
            ProfileStatus = $"Loaded {_connections.Count} connection profiles.";
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            AddDefaultConnection();
            ProfileStatus = "Default connection ready. Save profiles to keep your settings.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            ReportLoadError(exception.Message);
        }
        finally
        {
            IsReady = _disposeTask is null;
        }
    }

    /// <summary>Lets the user connect while protecting unreadable saved settings.</summary>
    /// <param name="error">The reason settings could not be read.</param>
    private void ReportLoadError(string error)
    {
        _canSave = false;
        AddDefaultConnection();
        ProfileStatus = $"Profiles could not be loaded. The existing file will be preserved. {error}";
    }

    /// <summary>Removes and disposes only the selected session.</summary>
    /// <returns>The removed session's shutdown operation.</returns>
    private async Task RemoveSelectedAsync()
    {
        if (SelectedConnection is not { } connection)
        {
            return;
        }

        var index = _connections.IndexOf(connection);
        _ = _connections.Remove(connection);
        SelectedConnection = _connections.Count == 0 ? null : _connections[Math.Clamp(index, 0, _connections.Count - 1)];
        await DisposeConnectionAsync(connection);
    }

    /// <summary>Atomically replaces the saved connection profiles.</summary>
    /// <returns>The profile save operation.</returns>
    private async Task SaveProfilesAsync()
    {
        if (!_canSave)
        {
            return;
        }

        string? temporaryPath = null;
        try
        {
            var profiles = new PlcProfile[_connections.Count];
            for (var index = 0; index < profiles.Length; index++)
            {
                profiles[index] = _connections[index].CaptureProfile();
            }

            _ = Directory.CreateDirectory(Path.GetDirectoryName(_profilePath)!);
            temporaryPath = $"{_profilePath}.{Guid.NewGuid():N}.tmp";
            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer.SerializeAsync(stream, profiles);
                await stream.FlushAsync();
            }

            File.Move(temporaryPath, _profilePath, true);
            temporaryPath = null;
            ProfileStatus = $"Saved {profiles.Length} connection profiles.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            ProfileStatus = $"Profiles could not be saved: {exception.Message}";
        }
        finally
        {
            if (temporaryPath is not null)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    ProfileStatus += $" Temporary file cleanup failed: {exception.Message}";
                }
            }
        }
    }

    /// <summary>Saves settings before disposing every session independently.</summary>
    /// <returns>The workspace shutdown operation.</returns>
    private async Task DisposeCoreAsync()
    {
        IsReady = false;
        await LoadAsync();
        IsReady = false;
        await _remove;
        await _save;
        await SaveProfilesAsync();
        foreach (var connection in _connections)
        {
            await DisposeConnectionAsync(connection);
        }

        AddConnection.Dispose();
        RemoveConnection.Dispose();
        SaveProfiles.Dispose();
    }

    /// <summary>Releases one session while allowing the remaining sessions to close.</summary>
    /// <param name="connection">The session to release.</param>
    /// <returns>The session shutdown operation.</returns>
    private async Task DisposeConnectionAsync(PlcConnectionViewModel connection)
    {
        try
        {
            await connection.DisposeAsync();
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or OperationCanceledException)
        {
            ProfileStatus = $"Could not fully close {connection.Name}: {exception.Message}";
        }
    }
}
