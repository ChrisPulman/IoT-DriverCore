// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using ReactiveUI.Builder;

namespace IoT.Driver.MockS7Plc.Desktop;

/// <summary>The simulator desktop application.</summary>
[System.Diagnostics.DebuggerDisplay("App: {ToString(),nq}")]
public partial class App : Application
{
    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        _ = RxAppBuilder.CreateReactiveUIBuilder().WithWpf().BuildApp();
        base.OnStartup(e);
    }
}
