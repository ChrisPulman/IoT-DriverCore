// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.Net.Sockets;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Adapts COTP data TPDUs to the byte stream used by TLS.</summary>
/// <param name="network">The connected network stream.</param>
internal sealed class CotpStream(NetworkStream network) : Stream
{
    /// <summary>The TPKT header size.</summary>
    private const int TpktHeaderSize = 4;

    /// <summary>The offset of the two-byte TPKT length.</summary>
    private const int LengthOffset = 2;

    /// <summary>The supported TPKT version.</summary>
    private const byte TpktVersion = 3;

    /// <summary>The COTP data header size.</summary>
    private const int CotpHeaderSize = 3;

    /// <summary>The COTP data length indicator.</summary>
    private const byte DataLengthIndicator = 2;

    /// <summary>The combined TPKT and COTP overhead.</summary>
    private const int PacketOverhead = TpktHeaderSize + CotpHeaderSize;

    /// <summary>The negotiated maximum TPDU payload.</summary>
    private const int MaximumPayload = 1021;

    /// <summary>The maximum inbound packet accepted by the simulator.</summary>
    private const int MaximumPacket = 16_384;

    /// <summary>The current unwrapped TPDU payload.</summary>
    private byte[] _buffer = [];

    /// <summary>The consumed byte offset within the current payload.</summary>
    private int _offset;

    /// <inheritdoc/>
    public override bool CanRead => true;

    /// <inheritdoc/>
    public override bool CanSeek => false;

    /// <inheritdoc/>
    public override bool CanWrite => true;

    /// <inheritdoc/>
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc/>
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    /// <inheritdoc/>
    public override void Flush() => network.Flush();

    /// <inheritdoc/>
    public override Task FlushAsync(CancellationToken cancellationToken) => network.FlushAsync(cancellationToken);

    /// <inheritdoc/>
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override void SetLength(long value) => throw new NotSupportedException();

    /// <inheritdoc/>
    public override int Read(byte[] buffer, int offset, int count) => ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    /// <inheritdoc/>
    public override void Write(byte[] buffer, int offset, int count) => WriteAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    /// <inheritdoc/>
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    /// <inheritdoc/>
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (buffer.IsEmpty)
        {
            return 0;
        }

        while (_offset == _buffer.Length)
        {
            var packet = await ReadPacketAsync(network, cancellationToken).ConfigureAwait(false);
            if (packet.Length < TpktHeaderSize || packet[0] != DataLengthIndicator || packet[1] != 0xf0 || (packet[LengthOffset] & 0x7f) != 0)
            {
                throw new InvalidDataException("Invalid COTP data TPDU.");
            }

            _buffer = packet[CotpHeaderSize..];
            _offset = 0;
        }

        var count = Math.Min(buffer.Length, _buffer.Length - _offset);
        _buffer.AsMemory(_offset, count).CopyTo(buffer);
        _offset += count;
        return count;
    }

    /// <inheritdoc/>
    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) => WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    /// <inheritdoc/>
    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        while (!buffer.IsEmpty)
        {
            var count = Math.Min(MaximumPayload, buffer.Length);
            var packet = new byte[count + PacketOverhead];
            packet[0] = TpktVersion;
            BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(LengthOffset), (ushort)packet.Length);
            packet[TpktHeaderSize] = DataLengthIndicator;
            packet[TpktHeaderSize + 1] = 0xf0;
            packet[PacketOverhead - 1] = 0x80;
            buffer[..count].CopyTo(packet.AsMemory(PacketOverhead));
            await network.WriteAsync(packet, cancellationToken).ConfigureAwait(false);
            buffer = buffer[count..];
        }
    }

    /// <summary>Reads and validates a bounded TPKT, returning its COTP payload.</summary>
    /// <param name="stream">The network input stream.</param>
    /// <param name="token">Cancellation for the packet read.</param>
    /// <returns>The complete packet payload.</returns>
    /// <exception cref="InvalidDataException">The TPKT header or length is invalid.</exception>
    internal static async Task<byte[]> ReadPacketAsync(Stream stream, CancellationToken token)
    {
        var header = new byte[TpktHeaderSize];
        await stream.ReadExactlyAsync(header, token).ConfigureAwait(false);
        var length = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(LengthOffset));
        if (header[0] != TpktVersion || header[1] != 0 || length < PacketOverhead || length > MaximumPacket)
        {
            throw new InvalidDataException("Invalid or oversized TPKT.");
        }

        var packet = new byte[length - TpktHeaderSize];
        await stream.ReadExactlyAsync(packet, token).ConfigureAwait(false);
        return packet;
    }
}
