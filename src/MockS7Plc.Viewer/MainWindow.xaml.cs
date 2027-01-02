// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows.Threading;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Hosts the ReactiveUI workspace in the CrissCross window.</summary>
[DebuggerDisplay("S7 Tag Viewer")]
public sealed partial class MainWindow : IAsyncDisposable
{
    /// <summary>The data context for the profile workspace.</summary>
    private readonly ViewerViewModel _viewModel = new();

    /// <summary>The initial profile load.</summary>
    private Task? _loading;

    /// <summary>Starts the asynchronous close sequence once.</summary>
    private int _closing;

    /// <summary>Whether the view model has completed its shutdown.</summary>
    private bool _canClose;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ValueTask DisposeAsync() => _viewModel.DisposeAsync();

    /// <inheritdoc />
    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        _loading ??= _viewModel.LoadAsync();
    }

    /// <inheritdoc />
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (e.Cancel || _canClose)
        {
            return;
        }

        e.Cancel = true;
        _ = CloseWorkspaceAsync();
    }

    /// <summary>Waits for the workspace to release sessions before closing the window.</summary>
    /// <returns>The workspace close operation.</returns>
    private async Task CloseWorkspaceAsync()
    {
        if (Interlocked.Exchange(ref _closing, 1) != 0)
        {
            return;
        }

        await (_loading ?? Task.CompletedTask);
        await DisposeAsync();
        _canClose = true;
        await Dispatcher.Yield(DispatcherPriority.Background);
        Close();
    }
}
