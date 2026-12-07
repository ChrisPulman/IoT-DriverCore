// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net;
using System.Net.Sockets;
using IoT.Driver.S7PlcRx.Mock;
using IoT.Driver.S7PlcRx.Tests.Testing;
using TUnitAssert = TUnit.Assertions.Assert;

namespace IoT.Driver.S7PlcRx.Tests.Advanced;

/// <summary>Exercises deterministic raw mock-server protocol and native-wrapper edge cases.</summary>
[NotInParallel]
public sealed class S7MockRawBranchCoverageTests
{
    /// <summary>The expected successful native mock-server result.</summary>
    private const int SuccessResult = 0;

    /// <summary>The deterministic native mock-server area size.</summary>
    private const int NativeAreaSize = 4;

    /// <summary>Verifies raw managed-server response builders cover short-frame and classifier edges.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManagedServer_RawFrames_ShouldClassifyAndBuildShortRequestsAsync()
    {
        await TUnitAssert.That(static () => new ManagedS7Server(null!)).Throws<ArgumentNullException>();

        using var server = new ManagedS7Server();
        await TUnitAssert.That(ManagedS7Server.Classify([0, 0, 0, 0, 0, 0xe0])).IsEqualTo(S7ServerOperation.Connect);
        await TUnitAssert.That(ManagedS7Server.Classify(new byte[5])).IsEqualTo(S7ServerOperation.Any);
        await TUnitAssert.That(ManagedS7Server.Classify(new byte[18])).IsEqualTo(S7ServerOperation.Any);
        var szlRequest = new byte[18];
        szlRequest[7] = 0x32;
        szlRequest[8] = 0x07;
        await TUnitAssert.That(ManagedS7Server.Classify(szlRequest)).IsEqualTo(S7ServerOperation.Szl);
        var shortRequest = new byte[18];
        await TUnitAssert.That(server.BuildSetupResponse(shortRequest).Length).IsGreaterThan(0);
        await TUnitAssert.That(server.BuildReadResponse(shortRequest, 0xff).Length).IsGreaterThan(0);
        await TUnitAssert.That(server.BuildWriteResponse(shortRequest, 0xff).Length).IsGreaterThan(0);
        await TUnitAssert.That(ManagedS7Server.BuildSzlResponse(shortRequest, 0xff).Length).IsGreaterThan(0);
        ManagedS7Server.CopyPduReference(new byte[12], new byte[13]);
        ManagedS7Server.CopyPduReference(new byte[13], new byte[12]);
        ManagedS7Server.CopyPduReference(new byte[13], new byte[13]);
    }

    /// <summary>Verifies lifecycle states and accept-loop cancellation remain deterministic without a real PLC.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ManagedServer_RawLifecycleStates_ShouldDrainAndRejectStoppedClientsAsync()
    {
        using var server = new ManagedS7Server();
        server.Start(MockServer.Localhost, 0);
        server.Stop();
        await TUnitAssert.That(server.IsRunning).IsFalse();

        var cancelledListener = new TcpListener(IPAddress.Loopback, 0);
        using (var cancellation = new CancellationTokenSource())
        {
            try
            {
                cancelledListener.Start();
                await AsyncCompatibility.CancelAsync(cancellation);
                await server.AcceptLoopAsync(cancelledListener, cancellation.Token);
            }
            finally
            {
                cancelledListener.Stop();
            }
        }

        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var endpoint = (IPEndPoint)listener.LocalEndpoint;
        var rejectedClient = new TcpClient();
        try
        {
            var accepting = server.AcceptLoopAsync(listener, CancellationToken.None);
            await rejectedClient.ConnectAsync(MockServer.Localhost, endpoint.Port);
            await accepting;
            await TUnitAssert.That(server.ClientsCount).IsEqualTo(0);
        }
        finally
        {
            rejectedClient.Dispose();
            listener.Stop();
        }
    }

    /// <summary>Verifies managed wrapper normalization and callback APIs do not require native hardware.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MockServer_ManagedRawSurface_ShouldNormalizeAreasAndCallbacksAsync()
    {
        var server = new MockServer { DefaultDb1Size = 0, DefaultPeSize = 0, DefaultPaSize = 0, DefaultMkSize = 0, DefaultCtSize = 0, DefaultTmSize = 0, };
        SrvCallback callback = static (nint _, ref USrvEvent _, int _) => { };
        SrvRwAreaCallback areaCallback = static (nint _, int _, int _, ref S7Tag _, ref RwBuffer _) => SuccessResult;

        try
        {
            await TUnitAssert.That(server.Start()).IsEqualTo(SuccessResult);
            await TUnitAssert.That(server.DefaultDb1Size).IsEqualTo(1);
            await TUnitAssert.That(server.DefaultPeSize).IsEqualTo(1);
            await TUnitAssert.That(server.DefaultPaSize).IsEqualTo(1);
            await TUnitAssert.That(server.DefaultMkSize).IsEqualTo(1);
            await TUnitAssert.That(server.DefaultCtSize).IsEqualTo(1);
            await TUnitAssert.That(server.DefaultTmSize).IsEqualTo(1);
            await TUnitAssert.That(server.SetEventsCallBack(callback, 0)).IsEqualTo(SuccessResult);
            await TUnitAssert.That(server.SetReadEventsCallBack(callback, 0)).IsEqualTo(SuccessResult);
            await TUnitAssert.That(server.SetRwAreaCallBack(areaCallback, 0)).IsEqualTo(SuccessResult);
            await TUnitAssert.That(server.Stop()).IsEqualTo(SuccessResult);
        }
        finally
        {
            server.Dispose();
            server.Dispose();
            GC.KeepAlive(callback);
            GC.KeepAlive(areaCallback);
        }
    }

    /// <summary>Verifies native helper guards and bounded Snap7 wrapper calls use only the bundled mock library.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MockServer_NativeRawSurface_ShouldExerciseBundledInteropEdgesAsync()
    {
        await TUnitAssert.That(NativeMethods.GetNullTerminatedString([0x41, 0])).IsEqualTo("A");
        await TUnitAssert.That(NativeMethods.GetNullTerminatedString([0x41, 0x42])).IsEqualTo("AB");
        await TUnitAssert.That(static () => NativeMethods.Srv_StartTo(0, null!)).Throws<ArgumentNullException>();
        using var server = new MockServer(S7ServerBackend.Snap7);
        var area = new byte[NativeAreaSize];
        var callbacks = RegisterNativeCallbacks(server);
        var serverEvent = default(USrvEvent);

        server.LogMask = uint.MaxValue;
        server.EventMask = uint.MaxValue;
        await TUnitAssert.That(server.LogMask).IsEqualTo(uint.MaxValue);
        await TUnitAssert.That(server.EventMask).IsEqualTo(uint.MaxValue);
        await TUnitAssert.That(server.RegisterArea(MockServer.SrvAreaDB, 1, area, area.Length))
            .IsEqualTo(SuccessResult);
        await TUnitAssert.That(callbacks.EventsResult).IsEqualTo(SuccessResult);
        await TUnitAssert.That(callbacks.ReadEventsResult).IsEqualTo(SuccessResult);
        await TUnitAssert.That(callbacks.AreaResult).IsEqualTo(SuccessResult);
        await TUnitAssert.That(server.LockArea(MockServer.SrvAreaDB, 1)).IsEqualTo(SuccessResult);
        await TUnitAssert.That(server.UnlockArea(MockServer.SrvAreaDB, 1)).IsEqualTo(SuccessResult);
        _ = server.PickEvent(ref serverEvent);
        await TUnitAssert.That(server.ClearEvents()).IsEqualTo(SuccessResult);
        await TUnitAssert.That(server.UnregisterArea(MockServer.SrvAreaDB, 1)).IsEqualTo(SuccessResult);

        await TUnitAssert.That(server.RetainsCallbacks(callbacks.Callback, callbacks.AreaCallback)).IsTrue();
        GC.KeepAlive(server);
    }

    /// <summary>Registers native callbacks and returns their registration results.</summary>
    /// <param name="server">The native server receiving the callbacks.</param>
    /// <returns>The callbacks and their registration results.</returns>
    private static (
        SrvCallback Callback,
        SrvRwAreaCallback AreaCallback,
        int EventsResult,
        int ReadEventsResult,
        int AreaResult) RegisterNativeCallbacks(MockServer server)
    {
        var callbackState = new object();
        var areaCallbackState = new object();
        SrvCallback callback = (nint _, ref USrvEvent _, int _) => GC.KeepAlive(callbackState);
        SrvRwAreaCallback areaCallback = (nint _, int _, int _, ref S7Tag _, ref RwBuffer _) =>
        {
            GC.KeepAlive(areaCallbackState);
            return SuccessResult;
        };

        return (
            callback,
            areaCallback,
            server.SetEventsCallBack(callback, 0),
            server.SetReadEventsCallBack(callback, 0),
            server.SetRwAreaCallBack(areaCallback, 0));
    }
}
