// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using ConsoleTools;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace IoT.Driver.ABPlcRx.TestApp;

/// <summary>Console sample application entry point.</summary>
internal static class Program
{
    /// <summary>Sample PLC polling interval in milliseconds.</summary>
    private const int PollIntervalMilliseconds = 500;

    /// <summary>Logical variable name used by the sample.</summary>
    private const string SampleVariableName = "Variable1";

    /// <summary>Tracks sample application subscriptions.</summary>
    private static MultipleDisposable _disposables = new();

    /// <summary>Gets or sets the sample application's output destination.</summary>
    internal static TextWriter Output { get; set; } = Console.Out;

    /// <summary>Runs the sample application.</summary>
    /// <param name="args">Command-line arguments.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static void Main(string[] args) =>
        new ConsoleMenu(args, level: 0)
           .Add(nameof(MicroLogix), MicroLogix)
           .Add("Close", ConsoleMenu.Close)
           .Configure(static config =>
           {
               config.Title = "MicroLogix ABPlcRx Example";
               config.EnableWriteTitle = true;
               config.WriteHeaderAction = static () => Output.WriteLine("Please select a mode:");
           })
           .Show();

    /// <summary>Runs the MicroLogix sample.</summary>
    private static void MicroLogix()
    {
        _disposables.Add(Signal.Timer(TimeSpan.FromSeconds(1)).Subscribe(initialTick =>
        {
            // Create PLC
            var microLogix = new ABPlcRx(
                PlcType.SLC,
                "172.16.17.4",
                TimeSpan.FromMilliseconds(PollIntervalMilliseconds));
            _disposables.Add(microLogix);

            // Disable Auto Write NOTE: defaults to true.
            microLogix.AutoWriteValue = false;

            // Add tags to PLC - Variable can be any name and is used as a Key for further functions.
            //                 - TagName can be any valid AB tag relevant to the PLC Type connectedz.
            //                 - A short reads a 16-bit Boolean array; choose a bit for Boolean access.
            //                 - TagGroup groups tags for collective reads and writes.
            microLogix.AddUpdateTagItem<short>(SampleVariableName, "B3:3", "Default", default);

            // Subscribe to tag updates.
            _disposables.Add(
                microLogix.Observe<bool>(SampleVariableName, default, 0)
                    .Subscribe(static value => Output.WriteLine($"B3:3/0 = {value}")));

            _disposables.Add(Signal.Timer(TimeSpan.Zero, TimeSpan.FromSeconds(1)).Subscribe(writeTick =>
            {
                // Update tag value (will be sent to PLC)
                var current = !microLogix.GetValue(SampleVariableName, default(bool), 0);
                microLogix.Value(SampleVariableName, current, 0);

                // Write all tags to PLC.
                if (!microLogix.AutoWriteValue)
                {
                    GC.KeepAlive(microLogix.Write());
                }

                Output.WriteLine($"Written {current} to PLC B3:3/0");
            }));
        }));
        WaitForExit();
    }

    /// <summary>Waits for the user to exit the sample.</summary>
    /// <param name="message">Optional message to print.</param>
    /// <param name="clear">True to clear the console before waiting.</param>
    private static void WaitForExit(string? message = null, bool clear = true)
    {
        if (clear)
        {
            Console.Clear();
        }

        if (message is not null)
        {
            Output.WriteLine(message);
        }

        Output.WriteLine("Press 'Escape' or 'E' to exit.");
        Output.WriteLine();

        while (Console.ReadKey(true).Key is not (ConsoleKey.Escape or ConsoleKey.E))
        {
            Thread.Sleep(1);
        }

        _disposables.Dispose();
        _disposables = new();
    }
}
