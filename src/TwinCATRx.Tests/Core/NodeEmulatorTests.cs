// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.TwinCATRx.Core;

namespace IoT.Driver.TwinCATRx.Tests.Core;

/// <summary>Tests node cleanup and concurrent disposal.</summary>
public class NodeEmulatorTests
{
    /// <summary>Bounds the time allowed for the first disposal to start.</summary>
    private const int DisposalStartTimeoutSeconds = 10;

    /// <summary>Dispose clears Nodes and Tag.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Dispose_Clears_StateAsync()
    {
        var node = new NodeEmulator { Tag = new() };
        node.Dispose();
        await TUnitAssert.That(node.Nodes).IsNull();
        await TUnitAssert.That(node.Tag).IsNull();
    }

    /// <summary>A second caller cannot enter child disposal while cleanup is in progress.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Dispose_Concurrent_Call_Disposes_Child_OnceAsync()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var child = new BlockingNode(entered, release);
        var node = new NodeEmulator();
        _ = node.Nodes!.Add(child);
        var first = Task.Run(node.Dispose);
        try
        {
            await TUnitAssert.That(entered.Wait(TimeSpan.FromSeconds(DisposalStartTimeoutSeconds))).IsTrue();
            node.Dispose();
            await TUnitAssert.That(child.DisposeCount).IsEqualTo(1);
        }
        finally
        {
            release.Set();
            await first;
        }

        await TUnitAssert.That(node.Nodes).IsNull();
    }

    /// <summary>A child that holds the first caller inside disposal.</summary>
    /// <param name="entered">Signals that disposal has started.</param>
    /// <param name="release">Permits disposal to finish.</param>
    private sealed class BlockingNode(ManualResetEventSlim entered, ManualResetEventSlim release) : INodeEmulator
    {
        /// <summary>Counts disposal entries.</summary>
        private int _disposeCount;

        /// <summary>Gets the number of disposal entries.</summary>
        public int DisposeCount => Volatile.Read(ref _disposeCount);

        /// <inheritdoc/>
        public HashSet<INodeEmulator>? Nodes => null;

        /// <inheritdoc/>
        public object? Tag { get; set; }

        /// <inheritdoc/>
        public string Text { get; set; } = string.Empty;

        /// <inheritdoc/>
        public void Dispose()
        {
            var count = Interlocked.Increment(ref _disposeCount);
            entered.Set();
            if (count == 1)
            {
                release.Wait();
            }
        }
    }
}
