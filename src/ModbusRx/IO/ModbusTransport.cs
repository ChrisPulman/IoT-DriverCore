// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.ExceptionServices;
using SystemTimeProvider = System.TimeProvider;
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Message;
using IoT.Driver.ModbusRx.Reactive.Utility;
#else
using IoT.Driver.ModbusRx.Message;
using IoT.Driver.ModbusRx.Utility;
#endif
#if REACTIVE_SHIM
using IoT.Driver.ModbusRx.Reactive.Unme.Common;
#else
using IoT.Driver.ModbusRx.Unme.Common;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.IO;
#else
namespace IoT.Driver.ModbusRx.IO;
#endif

/// <summary>Modbus transport. Abstraction - http://en.wikipedia.org/wiki/Bridge_Pattern.</summary>
[System.Diagnostics.DebuggerDisplay("ModbusTransport: {Retries}")]
public abstract class ModbusTransport : IDisposable
{
    /// <summary>Stores the sync Lock value.</summary>
    private readonly Lock _syncLock = new();

    /// <summary>Stores the wait To Retry Milliseconds value.</summary>
    private int _waitToRetryMilliseconds = Modbus.DefaultWaitToRetryMilliseconds;

    /// <summary>Stores the stream Resource value.</summary>
    private IStreamResource? _streamResource;

    /// <summary>Initializes a new instance of the <see cref="ModbusTransport"/> class.</summary>
    internal ModbusTransport()
    {
    }

    /// <summary>Initializes a new instance of the Modbus Transport class.</summary>
    /// <param name="streamResource">The stream Resource value.</param>
    internal ModbusTransport(IStreamResource streamResource)
    {
        Debug.Assert(streamResource is not null, "Argument streamResource cannot be null.");

        _streamResource = streamResource;
    }

    /// <summary>
    /// Gets or sets number of times to retry sending message after encountering a failure such as an IOException,
    /// TimeoutException, or a corrupt message.
    /// </summary>
    public int Retries { get; set; } = Modbus.DefaultRetries;

    /// <summary>
    /// Gets or sets whether a second reply is read when the first is behind the sequence number.
    /// request by less than this number.  For example, set this to 3, and if when sending request 5, response 3 is
    /// read, we will attempt to re-read responses.
    /// </summary>
    public uint RetryOnOldResponseThreshold { get; set; }

    /// <summary>Gets or sets whether a slave-busy exception consumes the retry count.</summary>
    public bool SlaveBusyUsesRetryCount { get; set; }

    /// <summary>
    /// Gets or sets the number of milliseconds the tranport will wait before retrying a message after receiving
    /// an ACKNOWLEGE or SLAVE DEVICE BUSY slave exception response.
    /// </summary>
    public int WaitToRetryMilliseconds
    {
        get => _waitToRetryMilliseconds;
        set
        {
            if (value < 0)
            {
                throw new ArgumentException(Resources.WaitRetryGreaterThanZero);
            }

            _waitToRetryMilliseconds = value;
        }
    }

    /// <summary>Gets or sets the read-operation timeout in milliseconds.</summary>
    public int ReadTimeout
    {
        get => StreamResource.ReadTimeout;
        set => StreamResource.ReadTimeout = value;
    }

    /// <summary>Gets or sets the write-operation timeout in milliseconds.</summary>
    public int WriteTimeout
    {
        get => StreamResource.WriteTimeout;
        set => StreamResource.WriteTimeout = value;
    }

    /// <summary>Gets the stream resource.</summary>
    internal IStreamResource StreamResource => _streamResource
        ?? throw new ObjectDisposedException(GetType().FullName);

    /// <summary>Gets or sets the time provider used by transport diagnostics.</summary>
    internal SystemTimeProvider TimeProvider { get; set; } = SystemTimeProvider.System;

    /// <summary>Frees, releases, or resets unmanaged resources.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Executes the Unicast Message operation.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="message">The message value.</param>
    /// <returns>The result.</returns>
    internal virtual T UnicastMessage<T>(IModbusMessage message)
        where T : IModbusMessage, new() =>
        UnicastMessage(message, static () => new T());

    /// <summary>Executes a unicast request using a composed response factory.</summary>
    /// <typeparam name="T">The response type.</typeparam>
    /// <param name="message">The request message.</param>
    /// <param name="responseFactory">Creates response messages for parsing.</param>
    /// <returns>The parsed response.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <c>responseFactory</c> is <see langword="null"/>.</exception>
    internal virtual T UnicastMessage<T>(IModbusMessage message, Func<T> responseFactory)
        where T : IModbusMessage, new()
    {
        var validatedResponseFactory = responseFactory
            ?? throw new ArgumentNullException(nameof(responseFactory));

        var attempt = 1;

        while (true)
        {
            try
            {
                var response = WriteAndReadResponse(message, validatedResponseFactory);
                ValidateResponse(message, response);
                return (T)response;
            }
            catch (SlaveException se) when (se.SlaveExceptionCode == Modbus.SlaveDeviceBusy)
            {
                if (SlaveBusyUsesRetryCount && attempt > Retries)
                {
                    throw;
                }

                attempt = RetryAfterSlaveBusy(attempt);
            }
            catch (Exception e) when (IsRetryableException(e))
            {
                var actualException = e is AggregateException ae ? ae.GetBaseException() : e;
                ModbusDiagnostics.Write(
                    $"{TimeProvider.GetLocalNow():HH':'mm':'ss'.'fff} {actualException.GetType().Name}, "
                    + $"{Retries - attempt + 1} retries remaining - {actualException}");

                if (attempt > Retries)
                {
                    throw;
                }

                attempt++;
            }

            static bool IsRetryableException(Exception exception)
            {
                var actualException = exception is AggregateException aggregateException
                    ? aggregateException.GetBaseException()
                    : exception;

                return actualException is FormatException or
                    NotSupportedException or
                    TimeoutException or
                    IOException;
            }
        }
    }

    /// <summary>Creates a response message from a frame.</summary>
    /// <typeparam name="T">The expected response type.</typeparam>
    /// <param name="frame">The frame task.</param>
    /// <param name="responseFactory">Creates the expected response message.</param>
    /// <returns>The parsed response message.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>responseFactory()</c> is <see langword="null"/>.</exception>
    internal virtual async Task<IModbusMessage> CreateResponseMessageAsync<T>(
        Task<byte[]> frame,
        Func<T> responseFactory)
        where T : IModbusMessage, new()
    {
        var lframe = await frame;
        var functionCode = lframe[1];

        // check for slave exception response else create message from frame
        return functionCode > Modbus.ExceptionOffset
            ? ModbusMessageFactory.CreateModbusMessage(new SlaveExceptionResponse(), lframe)
            : ModbusMessageFactory.CreateModbusMessage(
                responseFactory() ?? throw new InvalidOperationException("The response factory returned null."),
                lframe);
    }

    /// <summary>Executes the Create Response operation.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="frame">The frame value.</param>
    /// <param name="responseFactory">Creates the expected response message.</param>
    /// <returns>The result.</returns>
    internal virtual Task<IModbusMessage> CreateResponseAsync<T>(Task<byte[]> frame, Func<T> responseFactory)
        where T : IModbusMessage, new() =>
        CreateResponseMessageAsync(frame, responseFactory);

    /// <summary>Executes the Validate Response operation.</summary>
    /// <param name="request">The request value.</param>
    /// <param name="response">The response value.</param>
    /// <exception cref="IOException">Thrown when <c>request.FunctionCode != response.FunctionCode</c>.</exception>
    internal void ValidateResponse(IModbusMessage request, IModbusMessage response)
    {
        // always check the function code and slave address, regardless of transport protocol
        if (request.FunctionCode != response.FunctionCode)
        {
            var msg = $"Received response with unexpected Function Code. Expected {request.FunctionCode}, "
                      + $"received {response.FunctionCode}.";
            throw new IOException(msg);
        }

        if (request.SlaveAddress != response.SlaveAddress)
        {
            var msg = $"Response slave address does not match request. Expected {response.SlaveAddress}, "
                      + $"received {request.SlaveAddress}.";
            throw new IOException(msg);
        }

        (request as IModbusRequest)?.ValidateResponse(response);

        OnValidateResponse(request, response);
    }

    /// <summary>Checks whether another response should be read before processing the current response.</summary>
    /// <param name="request">The request value.</param>
    /// <param name="response">The response value.</param>
    /// <returns>The result.</returns>
    internal bool ShouldRetryResponse(IModbusMessage request, IModbusMessage response)
    {
        // These checks are enforced in ValidateRequest, we don't want to retry for these
        return request.FunctionCode == response.FunctionCode
            && request.SlaveAddress == response.SlaveAddress
            && OnShouldRetryResponse(request, response);
    }

    /// <summary>Provide hook to check whether receiving a response should be retried.</summary>
    /// <param name="request">The request value.</param>
    /// <param name="response">The response value.</param>
    /// <returns>The result.</returns>
    internal virtual bool OnShouldRetryResponse(IModbusMessage request, IModbusMessage response) => false;

    /// <summary>Provide hook to do transport level message validation.</summary>
    /// <param name="request">The request value.</param>
    /// <param name="response">The response value.</param>
    internal abstract void OnValidateResponse(IModbusMessage request, IModbusMessage response);

    /// <summary>Executes the Read Request operation.</summary>
    /// <returns>The result.</returns>
    internal abstract Task<byte[]> ReadRequestAsync();

    /// <summary>Executes the Read Response operation.</summary>
    /// <typeparam name="T">The T type.</typeparam>
    /// <param name="responseFactory">Creates the expected response message.</param>
    /// <returns>The result.</returns>
    internal abstract Task<IModbusMessage> ReadResponseAsync<T>(Func<T> responseFactory)
        where T : IModbusMessage, new();

    /// <summary>Executes the Build Message Frame operation.</summary>
    /// <param name="message">The message value.</param>
    /// <returns>The result.</returns>
    internal abstract byte[] BuildMessageFrame(IModbusMessage message);

    /// <summary>Executes the Write operation.</summary>
    /// <param name="message">The message value.</param>
    internal abstract void Write(IModbusMessage message);

    /// <summary>Bridges an asynchronous stream implementation to the legacy synchronous transport API.</summary>
    /// <typeparam name="T">The task result type.</typeparam>
    /// <param name="task">The task to complete.</param>
    /// <returns>The completed task result.</returns>
    /// <remarks>The continuation runs on the default scheduler, avoiding a captured caller context deadlock.</remarks>
    protected static T WaitForCompletion<T>(Task<T> task)
    {
        task = ModbusGuard.NotNull(task, nameof(task));

        T? result = default;
        ExceptionDispatchInfo? failure = null;
        using var completion = new ManualResetEventSlim();
        _ = CompleteAsync();
        completion.Wait();
        failure?.Throw();
        return result!;

        async Task CompleteAsync()
        {
            try
            {
                result = await task.ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                completion.Set();
            }
        }
    }

    /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
    /// <param name="disposing">
    ///     <c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only
    ///     unmanaged resources.
    /// </param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        DisposableUtility.Dispose(ref _streamResource);
    }

    /// <summary>Writes a message and reads the matching response.</summary>
    /// <typeparam name="T">The expected response type.</typeparam>
    /// <param name="message">The request message.</param>
    /// <param name="responseFactory">Creates response messages for parsing.</param>
    /// <returns>The response message.</returns>
    private IModbusMessage WriteAndReadResponse<T>(IModbusMessage message, Func<T> responseFactory)
        where T : IModbusMessage, new()
    {
        lock (_syncLock)
        {
            Write(message);
            return ReadResponseUntilReady(message, responseFactory);
        }
    }

    /// <summary>Reads responses until one is ready for validation.</summary>
    /// <typeparam name="T">The expected response type.</typeparam>
    /// <param name="message">The request message.</param>
    /// <param name="responseFactory">Creates response messages for parsing.</param>
    /// <returns>The response message.</returns>
    private IModbusMessage ReadResponseUntilReady<T>(IModbusMessage message, Func<T> responseFactory)
        where T : IModbusMessage, new()
    {
        while (true)
        {
            var response = WaitForCompletion(ReadResponseAsync(responseFactory));
            if (TryHandleAcknowledgeResponse(response) || ShouldRetryResponse(message, response))
            {
                continue;
            }

            return response;
        }
    }

    /// <summary>Handles an acknowledge exception response.</summary>
    /// <param name="response">The response message.</param>
    /// <returns>True when another response should be read.</returns>
    /// <exception cref="SlaveException">Thrown when <c>exceptionResponse.SlaveExceptionCode != Modbus.Acknowledge</c>.</exception>
    private bool TryHandleAcknowledgeResponse(IModbusMessage response)
    {
        if (response is not SlaveExceptionResponse exceptionResponse)
        {
            return false;
        }

        if (exceptionResponse.SlaveExceptionCode != Modbus.Acknowledge)
        {
            throw new SlaveException(exceptionResponse);
        }

        Debug.WriteLine($"ACK response received; retrying after {_waitToRetryMilliseconds} ms.");
        Thread.Sleep(WaitToRetryMilliseconds);
        return true;
    }

    /// <summary>Waits after a slave-busy response and returns the next attempt number.</summary>
    /// <param name="attempt">The current attempt number.</param>
    /// <returns>The next attempt number.</returns>
    private int RetryAfterSlaveBusy(int attempt)
    {
        Debug.WriteLine($"Slave-busy response received; retrying after {_waitToRetryMilliseconds} ms.");
        Thread.Sleep(WaitToRetryMilliseconds);
        return SlaveBusyUsesRetryCount ? attempt + 1 : attempt;
    }
}
