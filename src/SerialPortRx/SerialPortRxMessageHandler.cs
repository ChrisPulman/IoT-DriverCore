// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.Serial.Reactive;
#else
namespace IoT.Driver.Serial;
#endif

/// <summary>Coordinates command requests and responses over a reactive serial port.</summary>
[DebuggerDisplay("IsOpen = {_port.IsOpen}, Pending = {_pending.Count}")]
public sealed class SerialPortRxMessageHandler : IDisposable
{
    /// <summary>The default request timeout when the port has no positive read timeout.</summary>
    private const int DefaultReadTimeoutMilliseconds = 3000;

    /// <summary>The minimum request timeout.</summary>
    private const int MinimumReadTimeoutMilliseconds = 100;

    /// <summary>The delay between polling iterations.</summary>
    private const int PollingDelayMilliseconds = 100;

    /// <summary>The error message used when the port is closed.</summary>
    private const string NotConnectedMessage = "Not connected.";

    /// <summary>Pending command requests awaiting response lines.</summary>
    private readonly ConcurrentQueue<PendingRequest> _pending = new();

    /// <summary>The serial port used to send commands and receive responses.</summary>
    private readonly ISerialPortRx _port;

    /// <summary>Subscriptions owned by the message handler.</summary>
    private readonly CompositeDisposable _disposables = [];

    /// <summary>Synchronizes request queue and polling state changes.</summary>
#if NET9_0_OR_GREATER || NETFRAMEWORK
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif

    /// <summary>Cancellation source for the active polling loop.</summary>
    private CancellationTokenSource? _pollingCts;

    /// <summary>The active polling task.</summary>
    private Task? _pollingTask;

    /// <summary>Initializes a new instance of the <see cref="SerialPortRxMessageHandler" /> class.</summary>
    /// <param name="port">The port.</param>
    /// <param name="errorLine">The error line.</param>
    public SerialPortRxMessageHandler(ISerialPortRx port, params string[]? errorLine)
    {
        ArgumentGuard.ThrowIfNull(port, nameof(port));

        _port = port;

        // Parse normal line responses and correlate with pending commands
        var lineSub = _port.Lines
            .Subscribe(line => OnLineReceived(line, errorLine));
        _disposables.Add(lineSub);
    }

    /// <summary>
    /// Gets or sets an optional prefix that the device may prepend to responses (e.g., "1").
    /// When set, echo detection and response normalization will account for it.
    /// </summary>
    public string? ResponsePrefix { get; set; }

    /// <summary>Gets or sets the polling task.</summary>
    /// <value>
    /// The polling task.
    /// </value>
    public Func<Task>? PollingTasks { get; set; }

    /// <summary>Gets the number of requests awaiting response lines.</summary>
    internal int PendingRequestCount => _pending.Count;

    /// <summary>Requests the asynchronous.</summary>
    /// <param name="cmd">The command.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    /// <exception cref="InvalidOperationException">Not connected.</exception>
    public async Task RequestAsync(string cmd)
    {
        if (!_port.IsOpen)
        {
            throw new InvalidOperationException(NotConnectedMessage);
        }

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        PendingRequest request = new(cmd, static _ => { }, tcs);
        RegisterPendingRequest(request);
        await SendCommandAsync(cmd).ConfigureAwait(false);

        var timeoutMs = Math.Max(
            MinimumReadTimeoutMilliseconds,
            _port.ReadTimeout > 0 ? _port.ReadTimeout : DefaultReadTimeoutMilliseconds);
        using var cts = new CancellationTokenSource(timeoutMs);
#if NETFRAMEWORK
        using var registration = cts.Token.Register(
            static state =>
            {
                var (completion, token) = ((TaskCompletionSource<bool>, CancellationToken))state!;
                _ = completion.TrySetCanceled(token);
            },
            (tcs, cts.Token));
#else
        await using var registration = cts.Token.UnsafeRegister(
            static state =>
            {
                var (completion, token) = ((TaskCompletionSource<bool>, CancellationToken))state!;
                _ = completion.TrySetCanceled(token);
            },
            (tcs, cts.Token));
#endif
        await tcs.Task.ConfigureAwait(false);
    }

    /// <summary>Requests the asynchronous.</summary>
    /// <param name="cmd">The command.</param>
    /// <param name="apply">The apply response action.</param>
    /// <returns>
    /// A <see cref="Task" /> representing the asynchronous operation.
    /// </returns>
    /// <exception cref="InvalidOperationException">Not connected.</exception>
    public async Task RequestAsync(string cmd, Action<string> apply)
    {
        if (!_port.IsOpen)
        {
            throw new InvalidOperationException(NotConnectedMessage);
        }

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        PendingRequest request = new(cmd, apply, tcs);
        RegisterPendingRequest(request);
        await SendCommandAsync(cmd).ConfigureAwait(false);

        // Respect read timeout if set, else default to 3000ms
        var timeoutMs = Math.Max(
            MinimumReadTimeoutMilliseconds,
            _port.ReadTimeout > 0 ? _port.ReadTimeout : DefaultReadTimeoutMilliseconds);
        using var cts = new CancellationTokenSource(timeoutMs);
#if NETFRAMEWORK
        using var registration = cts.Token.Register(
            static state =>
            {
                var (completion, token) = ((TaskCompletionSource<bool>, CancellationToken))state!;
                _ = completion.TrySetCanceled(token);
            },
            (tcs, cts.Token));
#else
        await using var registration = cts.Token.UnsafeRegister(
            static state =>
            {
                var (completion, token) = ((TaskCompletionSource<bool>, CancellationToken))state!;
                _ = completion.TrySetCanceled(token);
            },
            (tcs, cts.Token));
#endif
        await tcs.Task.ConfigureAwait(false);
    }

    /// <summary>Exectute With the polling stopped.</summary>
    /// <param name="action">The action.</param>
    /// <returns>
    /// A <see cref="Task" /> representing the asynchronous operation.
    /// </returns>
    public async Task WithPollingStoppedAsync(Func<Task>? action)
    {
        if (action is null)
        {
            return;
        }

        var wasPolling = _pollingTask is not null;
        if (wasPolling)
        {
            StopPolling();
        }

        try
        {
            await action();
        }
        finally
        {
            if (_port.IsOpen && wasPolling)
            {
                StartPolling();
            }
        }
    }

    /// <summary>Starts the polling.</summary>
    public void StartPolling()
    {
        StopPolling();
        _pollingCts = new();
        var token = _pollingCts.Token;
        _pollingTask = Task.Run(
            async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        if (PollingTasks is not null && _port.IsOpen)
                        {
                            await PollingTasks().ConfigureAwait(false);
                        }
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        CompletePendingWithException(ex);
                    }

                    await Task.Delay(PollingDelayMilliseconds, token).ConfigureAwait(false);
                }
            },
            token);
    }

    /// <summary>Stops the polling.</summary>
    public void StopPolling()
    {
        var cts = _pollingCts;
        _pollingCts = null;
        try
        {
            cts?.Cancel();
            _pollingTask?.Wait(TimeSpan.FromSeconds(1));
        }
        catch (AggregateException ex)
        {
            CompletePendingWithException(ex.Flatten());
        }
        finally
        {
            _pollingTask = null;
            cts?.Dispose();
        }
    }

    /// <summary>Sends the command asynchronous.</summary>
    /// <param name="fullCmd">The full command.</param>
    /// <returns>
    /// A <see cref="Task" /> representing the asynchronous operation.
    /// </returns>
    /// <exception cref="InvalidOperationException">Not connected.</exception>
    public Task SendCommandAsync(string fullCmd)
    {
        if (!_port.IsOpen)
        {
            throw new InvalidOperationException(NotConnectedMessage);
        }

        lock (_sync)
        {
            // Write command with terminator matching NewLine.
            _port.WriteLine(fullCmd);
        }

        return Task.CompletedTask;
    }

    /// <summary>Releases owned resources.</summary>
    public void Dispose()
    {
        StopPolling();
        _disposables.Dispose();
    }

    /// <summary>Queues a request for correlation with the next matching response.</summary>
    /// <param name="request">The request awaiting a response.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void RegisterPendingRequest(PendingRequest request) => _pending.Enqueue(request);

    /// <summary>Processes a received response line.</summary>
    /// <param name="response">The received response line.</param>
    /// <param name="errorLine">The configured error prefixes.</param>
    internal void OnLineReceived(string response, string[]? errorLine)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            return;
        }

        var trimmed = response.Trim();
        if (IsEchoLine(trimmed))
        {
            return;
        }

        if (TryCompleteError(trimmed, errorLine))
        {
            return;
        }

        CompleteNextPending(trimmed);
    }

    /// <summary>Determines whether a response matches a sent command echo.</summary>
    /// <param name="trimmed">The trimmed response line.</param>
    /// <param name="sent">The sent command text.</param>
    /// <returns><see langword="true"/> when the response matches the sent command.</returns>
    private static bool IsEchoMatch(string trimmed, string sent) =>
        string.Equals(trimmed, sent, StringComparison.OrdinalIgnoreCase)
        || (trimmed.Length >= sent.Length && trimmed.EndsWith(sent, StringComparison.OrdinalIgnoreCase));

    /// <summary>Determines whether a received line is an echo for the pending command.</summary>
    /// <param name="trimmed">The trimmed response line.</param>
    /// <returns><see langword="true"/> when the response is an echo line.</returns>
    private bool IsEchoLine(string trimmed)
    {
        if (!_pending.TryPeek(out var head))
        {
            return false;
        }

        if (head.Command?.Trim() is not { Length: > 0 } sent)
        {
            return false;
        }

        if (IsEchoMatch(trimmed, sent))
        {
            return true;
        }

        if (ResponsePrefix is not { Length: > 0 } prefix)
        {
            return false;
        }

        if (!sent.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var sentNoAxis = sent[prefix.Length..].TrimStart();
        return IsEchoMatch(trimmed, sentNoAxis);
    }

    /// <summary>Completes the next pending request as an error when the response matches an error prefix.</summary>
    /// <param name="trimmed">The trimmed response line.</param>
    /// <param name="errorLine">The configured error prefixes.</param>
    /// <returns><see langword="true"/> when an error response was handled.</returns>
    private bool TryCompleteError(string trimmed, string[]? errorLine)
    {
        foreach (var error in errorLine ?? [])
        {
            if (string.IsNullOrWhiteSpace(error) || !trimmed.StartsWith(error, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (_pending.TryDequeue(out var errPending))
            {
                _ = errPending.Completion.TrySetException(new InvalidOperationException(trimmed));
            }

            return true;
        }

        return false;
    }

    /// <summary>Applies a normal response to the next pending request.</summary>
    /// <param name="trimmed">The trimmed response line.</param>
    private void CompleteNextPending(string trimmed)
    {
        if (!_pending.TryDequeue(out var pending))
        {
            return;
        }

        try
        {
            var toApply = trimmed;
            var prefix = ResponsePrefix;
            if (prefix is { Length: > 0 } && toApply.StartsWith(prefix, StringComparison.Ordinal))
            {
                toApply = toApply[prefix.Length..].TrimStart();
            }

            pending.Apply(toApply);
        }
        catch (Exception ex)
        {
            _ = pending.Completion.TrySetException(ex);
            return;
        }

        _ = pending.Completion.TrySetResult(true);
    }

    /// <summary>Completes all pending requests with an exception.</summary>
    /// <param name="exception">The exception to publish to pending requests.</param>
    private void CompletePendingWithException(Exception exception)
    {
        while (_pending.TryDequeue(out var pending))
        {
            _ = pending.Completion.TrySetException(exception);
        }
    }
}
