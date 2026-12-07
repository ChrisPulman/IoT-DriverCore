// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;

namespace IoT.Driver.OmronPlcRx.Dashboard;

/// <summary>Main dashboard window.</summary>
[System.Diagnostics.DebuggerDisplay("MainWindow: {ToString(),nq}")]
public partial class MainWindow : Window
{
    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
    public MainWindow() => InitializeComponent();
}
