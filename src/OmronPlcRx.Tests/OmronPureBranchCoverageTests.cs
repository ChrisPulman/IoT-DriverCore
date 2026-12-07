// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using IoT.Driver.OmronPlcRx.Core;
using IoT.Driver.OmronPlcRx.Core.Converters;
using IoT.Driver.OmronPlcRx.Core.Requests;
using IoT.Driver.OmronPlcRx.Core.Responses;
using IoT.Driver.OmronPlcRx.Enums;
using TUnit.Core;

namespace IoT.Driver.OmronPlcRx.Tests;

/// <summary>Exercises deterministic response and conversion guard branches without device I/O.</summary>
public sealed class OmronPureBranchCoverageTests
{
    /// <summary>Gets the loopback address used for in-memory protocol requests.</summary>
    private const string LoopbackAddress = "127.0.0.1";

    /// <summary>Gets the local FINS node identifier.</summary>
    private const byte LocalNode = 1;

    /// <summary>Gets the remote FINS node identifier.</summary>
    private const byte RemoteNode = 2;

    /// <summary>Gets the service identifier attached to test requests.</summary>
    private const byte ServiceIdentifier = 3;

    /// <summary>Gets a known but unmapped FINS main response code.</summary>
    private const byte KnownMainResponseCode = 1;

    /// <summary>Gets an unmapped FINS sub response code.</summary>
    private const byte UnmappedSubResponseCode = 2;

    /// <summary>Gets an unknown FINS main response code.</summary>
    private const byte UnknownMainResponseCode = 0x7E;

    /// <summary>Gets the expected single-word memory read length.</summary>
    private const int WordLength = 1;

    /// <summary>Gets a negative value with both BCD digits populated.</summary>
    private const short NegativeBcdValue = -12;

    /// <summary>Verifies BCD conversion validates internal byte length limits and encodes negative values.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task BcdConverter_ValidatesBoundsAndNegativeDigitsAsync()
    {
        var zeroLengthException = CaptureArgumentException(static () => ConvertBcdBytes([]));
        var oversizedLengthException = CaptureArgumentException(static () => ConvertBcdBytes([0, 0, 0, 0, 0]));

        await Assert.That(zeroLengthException).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(oversizedLengthException).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(Convert.ToHexString(BCDConverter.GetBCDBytes(NegativeBcdValue))).IsEqualTo("1200");
    }

    /// <summary>Verifies pure response parsers reject a empty response data payload consistently.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ResponseExtractors_RejectEmptyPayloadsAsync()
    {
        using var connection = CreateConnection();
        var bitRequest = ReadMemoryAreaBitRequest.CreateNew(
            connection,
            address: 0,
            startBitIndex: 0,
            length: WordLength,
            MemoryBitDataType.CommonIO);
        var wordRequest = ReadMemoryAreaWordRequest.CreateNew(
            connection,
            startAddress: 0,
            length: WordLength,
            MemoryWordDataType.DataMemory);
        var clockRequest = ReadClockRequest.CreateNew(connection);
        var cycleTimeRequest = ReadCycleTimeRequest.CreateNew(connection);

        await Assert.That(CaptureFinsException(() => ReadMemoryAreaBitResponse.ExtractValues(bitRequest, CreateEmptyDataResponse(bitRequest))))
            .IsNotNull();
        await Assert.That(CaptureFinsException(() => ReadMemoryAreaWordResponse.ExtractValues(wordRequest, CreateEmptyDataResponse(wordRequest))))
            .IsNotNull();
        await Assert.That(CaptureFinsException(() => ReadClockResponse.ExtractClock(CreateEmptyDataResponse(clockRequest))))
            .IsNotNull();
        await Assert.That(CaptureFinsException(() => ReadCycleTimeResponse.ExtractCycleTime(CreateEmptyDataResponse(cycleTimeRequest))))
            .IsNotNull();
        await Assert.That(CaptureFinsException(() => ReadCPUUnitDataResponse.ExtractData(CreateEmptyDataResponse(clockRequest))))
            .IsNotNull();
    }

    /// <summary>Verifies CPU data extraction rejects an empty payload and preserves its FINS error contract.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task CpuUnitDataResponse_RejectsEmptyPayloadAsync()
    {
        using var connection = CreateConnection();
        var request = ReadClockRequest.CreateNew(connection);

        var exception = CaptureFinsException(() => ReadCPUUnitDataResponse.ExtractData(CreateResponse(request, [])));

        await Assert.That(exception.Message).Contains("0");
    }

    /// <summary>Verifies generic NJ, NX, and NY model prefixes resolve to the N-series type.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task ConnectionMetadata_ClassifiesGenericNSeriesPrefixesAsync()
    {
        await Assert.That(OmronPLCConnectionMetadata.GetPLCType("NJ999")).IsEqualTo(PlcType.NJ_NX_NY_Series);
        await Assert.That(OmronPLCConnectionMetadata.GetPLCType("NX999")).IsEqualTo(PlcType.NJ_NX_NY_Series);
        await Assert.That(OmronPLCConnectionMetadata.GetPLCType("NY999")).IsEqualTo(PlcType.NJ_NX_NY_Series);
    }

    /// <summary>Verifies FINS response errors use both known and unknown default messages.</summary>
    /// <returns>A task that represents the asynchronous test.</returns>
    [Test]
    public async Task FinsResponse_UsesKnownAndUnknownDefaultErrorMessagesAsync()
    {
        using var connection = CreateConnection();
        var request = ReadClockRequest.CreateNew(connection);

        var knownException = CaptureFinsException(
            () => CreateResponse(request, [], KnownMainResponseCode, UnmappedSubResponseCode));
        var unknownException = CaptureFinsException(
            () => CreateResponse(request, [], UnknownMainResponseCode, UnmappedSubResponseCode));

        await Assert.That(knownException.Message).Contains("Local Node Error");
        await Assert.That(unknownException.Message).Contains("Unknown Error");
    }

    /// <summary>Creates an in-memory UDP connection without opening a socket.</summary>
    /// <returns>The connection.</returns>
    private static OmronPLCConnection CreateConnection() =>
        new(new OmronConnectionOptions(LocalNode, RemoteNode, ConnectionMethod.UDP, LoopbackAddress));

    /// <summary>Creates a FINS response with an empty wire payload.</summary>
    /// <param name="request">The source FINS request.</param>
    /// <returns>A response with an empty data payload.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static FINSResponse CreateEmptyDataResponse(FINSRequest request) => CreateResponse(request, []);

    /// <summary>Creates a FINS response with the selected response codes.</summary>
    /// <param name="request">The source FINS request.</param>
    /// <param name="data">The response payload.</param>
    /// <param name="mainResponseCode">The FINS main response code.</param>
    /// <param name="subResponseCode">The FINS sub response code.</param>
    /// <returns>The parsed FINS response.</returns>
    private static FINSResponse CreateResponse(
        FINSRequest request,
        byte[] data,
        byte mainResponseCode = 0,
        byte subResponseCode = 0)
    {
        _ = request.BuildMessage(ServiceIdentifier);
        var messageLength = FINSResponse.HeaderLength + FINSResponse.CommandLength + FINSResponse.ResponseCodeLength + data.Length;
        var message = new byte[messageLength];
        message[FINSResponse.HeaderLength - 1] = request.ServiceID;
        message[FINSResponse.HeaderLength] = request.FunctionCode;
        message[FINSResponse.HeaderLength + 1] = request.SubFunctionCode;
        message[FINSResponse.HeaderLength + FINSResponse.CommandLength] = mainResponseCode;
        message[FINSResponse.HeaderLength + FINSResponse.CommandLength + 1] = subResponseCode;
        Array.Copy(data, 0, message, FINSResponse.HeaderLength + FINSResponse.CommandLength + FINSResponse.ResponseCodeLength, data.Length);
        return FINSResponse.CreateNew(message, request);
    }

    /// <summary>Invokes the BCD byte decoder's internal length validation routine.</summary>
    /// <param name="bytes">The BCD input bytes.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static void ConvertBcdBytes(byte[] bytes) => _ = BCDConverter.ConvertToBinaryBytes(bytes);

    /// <summary>Captures an argument validation exception.</summary>
    /// <param name="action">The action that is expected to throw.</param>
    /// <returns>The argument exception.</returns>
    /// <exception cref="InvalidOperationException">The expected operation did not throw InvalidOperationException.</exception>
    private static ArgumentOutOfRangeException CaptureArgumentException(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return exception;
        }

        throw new InvalidOperationException("Expected the action to throw.");
    }

    /// <summary>Captures an expected FINS exception.</summary>
    /// <param name="action">The action that is expected to throw.</param>
    /// <returns>The captured exception.</returns>
    /// <exception cref="InvalidOperationException">The expected operation did not throw InvalidOperationException.</exception>
    private static FINSException CaptureFinsException(Action action)
    {
        try
        {
            action();
        }
        catch (FINSException exception)
        {
            return exception;
        }

        throw new InvalidOperationException("Expected a FINS exception.");
    }
}
