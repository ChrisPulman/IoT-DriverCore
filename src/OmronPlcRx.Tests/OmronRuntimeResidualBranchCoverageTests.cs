// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.Core;
using IoT.Driver.OmronPlcRx.Core;
using IoT.Driver.OmronPlcRx.Core.Channels;
using IoT.Driver.OmronPlcRx.Core.Requests;
using IoT.Driver.OmronPlcRx.Core.Responses;
using IoT.Driver.OmronPlcRx.Core.Results;
using IoT.Driver.OmronPlcRx.Enums;
using IoT.Driver.OmronPlcRx.Tags;
using TUnit.Core;
using OmronTcpClient = IoT.Driver.OmronPlcRx.Core.TcpClient;

namespace IoT.Driver.OmronPlcRx.Tests;

/// <summary>Closes reachable defensive and lifecycle branches in the Omron runtime.</summary>
public sealed class OmronRuntimeResidualBranchCoverageTests
{
    /// <summary>Gets the local FINS node identifier.</summary>
    private const byte LocalNode = 1;

    /// <summary>Gets the remote FINS node identifier.</summary>
    private const byte RemoteNode = 2;

    /// <summary>Gets the test transport port.</summary>
    private const int TestPort = 9600;

    /// <summary>Gets the deterministic remote host.</summary>
    private const string RemoteHost = "127.0.0.1";

    /// <summary>Gets the deterministic request timeout.</summary>
    private const int TimeoutMilliseconds = 100;

    /// <summary>Gets the Boolean word tag name.</summary>
    private const string BooleanWordTag = "BooleanWord";

    /// <summary>Stores the Unix epoch in a form supported by every target framework.</summary>
    private static readonly DateTimeOffset Epoch = DateTimeOffset.FromUnixTimeSeconds(0);

    /// <summary>Verifies logical client guards and no-store behavior.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LogicalClient_CoversDefensiveBranchesAsync()
    {
        await AssertThrowsAsync<ArgumentNullException>(
            static () => Task.Run(static () => _ = new OmronLogicalTagClient(null!)));

        using var fake = new FakeOmronPlcRx();
        await AssertThrowsAsync<ArgumentNullException>(
            () => Task.Run(
                () => _ = new OmronLogicalTagClient(
                    fake,
                    (ILogicalTagCatalog)null!)));
        using var client = new OmronLogicalTagClient(fake);
        await AssertThrowsAsync<ArgumentNullException>(
            () => Task.Run(
                () => _ = client.CreateTag((PlcTag<int>)null!)));
        await AssertThrowsAsync<ArgumentNullException>(
            () => Task.Run(() => client.RegisterTag(null!)));
        await AssertThrowsAsync<InvalidOperationException>(
            () => client.InitializeStoreAsync(CancellationToken.None));
    }

    /// <summary>Verifies empty native batches and defensive batch-result completion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LogicalClient_CoversEmptyBatchBranchesAsync()
    {
        var channel = new ResidualTestChannel();
        using var connection = CreateConnection(channel.Channel);
        using var driver = new OmronPlcRx(
            connection,
            TimeSpan.FromMilliseconds(TimeoutMilliseconds),
            false);
        using var batchClient = new OmronLogicalTagClient(driver);
        var reads = await batchClient.ReadManyAsync(
            ["MissingReadOne", "MissingReadTwo"],
            CancellationToken.None);
        var writes = await batchClient.WriteManyAsync(
        [
            new LogicalTagValue("MissingWriteOne", 1, Epoch),
            new LogicalTagValue("MissingWriteTwo", RemoteNode, Epoch),
        ],
            CancellationToken.None);

        var pendingResults = new TagOperationResult<LogicalTagValue>?[1];
        var completed = OmronLogicalTagClient.CompleteResults(pendingResults);
        var fallbackResults = new TagOperationResult<LogicalTagValue>?[1];
        var fallbackBatchItems = new List<OmronLogicalBatchItem> { new(0, "Fallback", "D0", typeof(short), null), };
        batchClient.ApplyBatchResults(
            [new OmronLogicalBatchResult(0, false, null, null)],
            fallbackBatchItems,
            fallbackResults,
            null);
        await AssertBatchOperationsFailedAsync(reads, writes);
        await Assert.That(completed[0].Succeeded).IsFalse();
        await Assert.That(fallbackResults[0]!.Error).Contains("grouped FINS operation failed");
    }

    /// <summary>Verifies base-channel contention and request-identifier rollover.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BaseChannel_CoversContentionAndRolloverBranchesAsync()
    {
        var channel = new ResidualTestChannel();
        using var connection = CreateConnection(channel.Channel);
        var request = ReadClockRequest.CreateNew(connection);
        channel.BlockNextSend();
        var firstRequest = channel.Channel.ProcessRequestAsync(
            ReadClockRequest.CreateNew(connection),
            TimeoutMilliseconds,
            0,
            CancellationToken.None);
        await channel.SendStarted;
        var pendingWait = channel.Channel.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None);
        await Assert.That(pendingWait.IsCompleted).IsFalse();
        channel.ReleaseSend();
        await firstRequest;
        await pendingWait;
        for (var index = 2; index < byte.MaxValue; index++)
        {
            await channel.Channel.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None);
        }

        await channel.Channel.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None);
        var rolledOver = request.ServiceID;
        await channel.Channel.ProcessRequestAsync(request, TimeoutMilliseconds, 0, CancellationToken.None);
        var incremented = request.ServiceID;
        await Assert.That(rolledOver).IsEqualTo(byte.MinValue);
        await Assert.That(incremented).IsEqualTo((byte)1);
    }

    /// <summary>Verifies base-channel retry exhaustion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BaseChannel_CoversRetryExhaustionAsync()
    {
        var channel = new ResidualTestChannel();
        using var connection = CreateConnection(channel.Channel);
        var request = ReadClockRequest.CreateNew(connection);
        await AssertThrowsAsync<OmronPLCException>(
            () => channel.Channel.ProcessRequestAsync(
                request,
                TimeoutMilliseconds,
                -1,
                CancellationToken.None));
    }

    /// <summary>Verifies word-based Boolean reads.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Driver_CoversWordBooleanReadAsync()
    {
        var channel = new ResidualTestChannel();
        channel.SetResponseData([0, 1]);
        using var connection = CreateConnection(channel.Channel);
        using var driver = new OmronPlcRx(
            connection,
            TimeSpan.FromMilliseconds(TimeoutMilliseconds),
            false);
        driver.AddUpdateTagItem(new PlcTag<bool>(BooleanWordTag, "D10"));

        var value = await driver.ReadValueAsync(
            new LogicalTagKey<bool>(BooleanWordTag),
            CancellationToken.None);

        await Assert.That(value).IsTrue();
    }

    /// <summary>Verifies nested-operation and socket-client constructor guards.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TransportAndBatchAdapters_CoverConstructorGuardsAsync()
    {
        await AssertThrowsAsync<ArgumentNullException>(
            static () => Task.Run(static () => _ = new OmronPlcRx.ConnectionMemoryAreaOperations(null!)));
        await AssertThrowsAsync<ArgumentNullException>(
            static () => Task.Run(
                static () => _ = new OmronTcpClient(null!)));
    }

    /// <summary>Verifies all batch operations completed with failed results.</summary>
    /// <param name="reads">The read results to verify.</param>
    /// <param name="writes">The write results to verify.</param>
    /// <returns>A task representing the assertions.</returns>
    private static async Task AssertBatchOperationsFailedAsync(
        IEnumerable<TagOperationResult<LogicalTagValue>> reads,
        IEnumerable<TagOperationResult<LogicalTagValue>> writes)
    {
        var allReadsFailed = true;
        foreach (var result in reads)
        {
            if (!result.Succeeded)
            {
                continue;
            }

            allReadsFailed = false;
            break;
        }

        var allWritesFailed = true;
        foreach (var result in writes)
        {
            if (!result.Succeeded)
            {
                continue;
            }

            allWritesFailed = false;
            break;
        }

        await Assert.That(allReadsFailed).IsTrue();
        await Assert.That(allWritesFailed).IsTrue();
    }

    /// <summary>Creates a deterministic initialized FINS connection.</summary>
    /// <param name="channel">Injected deterministic channel.</param>
    /// <returns>The connection.</returns>
    private static OmronPLCConnection CreateConnection(BaseChannel channel) =>
        new(
            new OmronConnectionOptions(
                LocalNode,
                RemoteNode,
                ConnectionMethod.UDP,
                RemoteHost) { Port = TestPort, Timeout = TimeoutMilliseconds, Retries = 0, },
            channel,
            PlcType.CJ2,
            "CJ2M",
            "1.0",
            true);

    /// <summary>Captures and verifies an asynchronous exception.</summary>
    /// <typeparam name="TException">Expected exception type.</typeparam>
    /// <param name="action">Action to invoke.</param>
    /// <returns>A task representing the assertion.</returns>
    private static async Task AssertThrowsAsync<TException>(Func<Task> action)
        where TException : Exception =>
        await Assert.That(action).Throws<TException>();

    /// <summary>Provides a portable deterministic FINS channel for every declared test target.</summary>
    private sealed class ResidualTestChannel
    {
        /// <summary>Gets the FINS service identifier offset.</summary>
        private const int ServiceIdOffset = 9;

        /// <summary>Gets the TCP command-code offset.</summary>
        private const int TcpCommandCodeOffset = 11;

        /// <summary>Gets the FINS function-code offset.</summary>
        private const int FinsFunctionCodeOffset = 10;

        /// <summary>Signals that the blocked send callback has started.</summary>
        private readonly TaskCompletionSource<bool> _sendStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Stores the last request sent through the channel.</summary>
        private byte[] _lastSent = [];

        /// <summary>Stores deterministic response payload bytes.</summary>
        private byte[] _responseData = [];

        /// <summary>Stores the optional gate for the next send.</summary>
        private TaskCompletionSource<bool>? _sendGate;

        /// <summary>Initializes a new instance of the <see cref="ResidualTestChannel"/> class.</summary>
        internal ResidualTestChannel() =>
            Channel = new(
                OmronRuntimeResidualBranchCoverageTests.RemoteHost,
                TestPort,
                static (_, _) => Task.CompletedTask,
                static (_, _) => Task.CompletedTask,
                SendMessageAsync,
                ReceiveMessageAsync,
                static (_, _) => Task.CompletedTask);

        /// <summary>Gets the composed deterministic transport.</summary>
        internal ComposedChannel Channel { get; }

        /// <summary>Gets the notification that the blocked send started.</summary>
        internal Task SendStarted => _sendStarted.Task;

        /// <summary>Blocks the next send while it owns the channel gate.</summary>
        internal void BlockNextSend() => _sendGate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Allows the blocked send to complete.</summary>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        internal void ReleaseSend() => _sendGate!.SetResult(true);

        /// <summary>Copies the payload to return with the next response.</summary>
        /// <param name="responseData">Response payload bytes.</param>
        internal void SetResponseData(byte[] responseData) =>
            _responseData = (byte[])responseData.Clone();

        /// <summary>Captures a request and waits when contention is being tested.</summary>
        /// <param name="message">Request bytes.</param>
        /// <param name="timeout">Request timeout.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The request byte and packet counts.</returns>
        private async Task<SendMessageResult> SendMessageAsync(
            ReadOnlyMemory<byte> message,
            int timeout,
            CancellationToken cancellationToken)
        {
            var gate = _sendGate;
            if (gate is not null)
            {
                _ = _sendStarted.TrySetResult(true);
                await gate.Task.ConfigureAwait(false);
                _sendGate = null;
            }

            _lastSent = message.ToArray();
            return new SendMessageResult { Bytes = _lastSent.Length, Packets = 1, };
        }

        /// <summary>Creates a valid deterministic response.</summary>
        /// <param name="timeout">Request timeout.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>The response bytes and packet counts.</returns>
        private Task<ReceiveMessageResult> ReceiveMessageAsync(
            int timeout,
            CancellationToken cancellationToken)
        {
            var response = new byte[
                FINSResponse.HeaderLength
                + FINSResponse.CommandLength
                + FINSResponse.ResponseCodeLength
                + _responseData.Length];
            response[ServiceIdOffset] = _lastSent[ServiceIdOffset];
            response[FinsFunctionCodeOffset] = _lastSent[FinsFunctionCodeOffset];
            response[TcpCommandCodeOffset] = _lastSent[TcpCommandCodeOffset];
            Array.Copy(
                _responseData,
                0,
                response,
                FINSResponse.HeaderLength
                    + FINSResponse.CommandLength
                    + FINSResponse.ResponseCodeLength,
                _responseData.Length);
            return Task.FromResult(
                new ReceiveMessageResult { Bytes = response.Length, Packets = 1, Message = response, });
        }
    }
}
