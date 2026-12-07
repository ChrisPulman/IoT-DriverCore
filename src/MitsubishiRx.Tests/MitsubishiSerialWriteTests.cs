// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Ports;
using System.Runtime.CompilerServices;
using System.Text;

#if REACTIVE_SHIM

namespace IoT.Driver.MitsubishiRx.Reactive.Tests;
#else

namespace IoT.Driver.MitsubishiRx.Tests;
#endif

/// <summary>Provides the MitsubishiSerialWriteTests type.</summary>
internal sealed class MitsubishiSerialWriteTests
{
    /// <summary>Stores the serial request timeout in seconds.</summary>
    private const int RequestTimeoutSeconds = 2;

    /// <summary>Executes the WriteWordsAsyncSerial1CFormat1EncodesExpectedRequest operation.</summary>
    /// <returns>The WriteWordsAsyncSerial1CFormat1EncodesExpectedRequest operation result.</returns>
    [Test]
    internal async Task WriteWordsAsyncSerial1CFormat1EncodesExpectedRequestAsync()
    {
        await using var transport = new FakeTransport(
            [BuildAsciiAckResponse(
                MitsubishiFrameType.OneC,
                MitsubishiSerialMessageFormat.Format1)]);
        var options = CreateSerialOptions(
            MitsubishiFrameType.OneC,
            CommunicationDataCode.Ascii,
            MitsubishiSerialMessageFormat.Format1);
        await using var client = new MitsubishiRx(options, transport, Scheduler.Immediate);

        var result = await client.WriteWordsAsync("D100", [ 0x1234, 0x5678], CancellationToken.None);

        await Assert.That(result.IsSucceed).IsTrue();
        await Assert.That(transport.Requests.Count).IsEqualTo(1);
        await Assert.That(Encoding.ASCII.GetString(transport.Requests[0].Payload))
            .IsEqualTo("\u000500FFWW0D01000212345678D5");
    }

    /// <summary>Executes the WriteWordsAsyncSerial3CFormat1EncodesExpectedRequest operation.</summary>
    /// <returns>The WriteWordsAsyncSerial3CFormat1EncodesExpectedRequest operation result.</returns>
    [Test]
    internal async Task WriteWordsAsyncSerial3CFormat1EncodesExpectedRequestAsync()
    {
        await using var transport = new FakeTransport(
            [BuildAsciiAckResponse(
                MitsubishiFrameType.ThreeC,
                MitsubishiSerialMessageFormat.Format1)]);
        var options = CreateSerialOptions(
            MitsubishiFrameType.ThreeC,
            CommunicationDataCode.Ascii,
            MitsubishiSerialMessageFormat.Format1);
        await using var client = new MitsubishiRx(options, transport, Scheduler.Immediate);

        var result = await client.WriteWordsAsync("D100", [ 0x1234, 0x5678], CancellationToken.None);

        await Assert.That(result.IsSucceed).IsTrue();
        await Assert.That(transport.Requests.Count).IsEqualTo(1);
        await Assert.That(Encoding.ASCII.GetString(transport.Requests[0].Payload))
            .IsEqualTo("\u0005F90000FF0014010000000064D*000212345678AF");
    }

    /// <summary>Executes the WriteWordsAsyncSerial4CFormat5EncodesExpectedRequest operation.</summary>
    /// <returns>The WriteWordsAsyncSerial4CFormat5EncodesExpectedRequest operation result.</returns>
    [Test]
    internal async Task WriteWordsAsyncSerial4CFormat5EncodesExpectedRequestAsync()
    {
        await using var transport = new FakeTransport([BuildBinaryAckResponse()]);
        var options = CreateSerialOptions(
            MitsubishiFrameType.FourC,
            CommunicationDataCode.Binary,
            MitsubishiSerialMessageFormat.Format5);
        await using var client = new MitsubishiRx(options, transport, Scheduler.Immediate);

        var result = await client.WriteWordsAsync("D100", [ 0x1234, 0x5678], CancellationToken.None);

        await Assert.That(result.IsSucceed).IsTrue();
        await Assert.That(transport.Requests.Count).IsEqualTo(1);
        await Assert.That(Convert.ToHexString(transport.Requests[0].Payload))
            .IsEqualTo("10021600F80000FFFF03000001140000640000A802003412785610033436");
    }

    /// <summary>Executes the CreateSerialOptions operation.</summary>
    /// <param name="frameType">The frameType parameter.</param>
    /// <param name="dataCode">The dataCode parameter.</param>
    /// <param name="messageFormat">The messageFormat parameter.</param>
    /// <returns>The CreateSerialOptions operation result.</returns>
    private static MitsubishiClientOptions CreateSerialOptions(
        MitsubishiFrameType frameType,
        CommunicationDataCode dataCode,
        MitsubishiSerialMessageFormat messageFormat) =>
        new(
            Host: "COM3",
            Port: 0,
            FrameType: frameType,
            DataCode: dataCode,
            TransportKind: MitsubishiTransportKind.Serial,
            Timeout: TimeSpan.FromSeconds(RequestTimeoutSeconds),
            CpuType: CpuType.Fx5,
            Serial: new MitsubishiSerialOptions(
                PortName: "COM3",
                BaudRate: 9600,
                DataBits: 7,
                Parity: Parity.Even,
                StopBits: StopBits.One,
                Handshake: Handshake.None,
                MessageFormat: messageFormat));

    /// <summary>Executes the BuildAsciiAckResponse operation.</summary>
    /// <param name="frameType">The frameType parameter.</param>
    /// <param name="format">The format parameter.</param>
    /// <returns>The BuildAsciiAckResponse operation result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the requested operation or input is unsupported or invalid.</exception>
    private static byte[] BuildAsciiAckResponse(MitsubishiFrameType frameType, MitsubishiSerialMessageFormat format)
    {
        var body = frameType switch
        {
            MitsubishiFrameType.OneC => "\u000600FF",
            MitsubishiFrameType.ThreeC => "\u0006F90000FF",
            MitsubishiFrameType.FourC => "\u0006F80000FF03FF00",
            _ => throw new ArgumentOutOfRangeException(nameof(frameType)),
        };

        var checksum = ComputeChecksum(body);
        return format switch
        {
            MitsubishiSerialMessageFormat.Format1 => Encoding.ASCII.GetBytes(string.Concat(body, checksum)),
            MitsubishiSerialMessageFormat.Format4 => Encoding.ASCII.GetBytes($"\r\n{body}{checksum}\r\n"),
            _ => throw new ArgumentOutOfRangeException(nameof(format)),
        };
    }

    /// <summary>Executes the BuildBinaryAckResponse operation.</summary>
    /// <returns>The BuildBinaryAckResponse operation result.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte[] BuildBinaryAckResponse() =>
        Convert.FromHexString("10020C00F80000FFFF030000FFFF000010034137");

    /// <summary>Executes the ComputeChecksum operation.</summary>
    /// <param name="body">The body parameter.</param>
    /// <returns>The ComputeChecksum operation result.</returns>
    private static string ComputeChecksum(string body)
    {
        var sum = 0;
        foreach (var value in Encoding.ASCII.GetBytes(body))
        {
            sum += value;
        }

        return (sum & 0xFF).ToString("X2");
    }
}
