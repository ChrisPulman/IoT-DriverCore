// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Threading;
using System.Threading.Tasks;
#if REACTIVE_SHIM
using IoT.Driver.OmronPlcRx.Reactive.Core.Channels;
using IoT.Driver.OmronPlcRx.Reactive.Core.Requests;
using IoT.Driver.OmronPlcRx.Reactive.Core.Responses;
using IoT.Driver.OmronPlcRx.Reactive.Enums;
#else
using IoT.Driver.OmronPlcRx.Core.Channels;
using IoT.Driver.OmronPlcRx.Core.Requests;
using IoT.Driver.OmronPlcRx.Core.Responses;
using IoT.Driver.OmronPlcRx.Enums;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.OmronPlcRx.Reactive.Core;
#else
namespace IoT.Driver.OmronPlcRx.Core;
#endif

/// <summary>Contains Omron PLC connection validation and lifecycle helpers.</summary>
internal sealed partial class OmronPLCConnection
{
    /// <summary>Creates the configured transport channel.</summary>
    /// <param name="options">Transport options.</param>
    /// <returns>The configured channel.</returns>
    private static BaseChannel CreateChannel(OmronConnectionOptions options)
    {
        OmronArgumentGuards.ThrowIfNull(options, nameof(options));

        var remoteHost = OmronPLCConnectionMetadata.ValidateRemoteHost(options.RemoteHost);
        OmronPLCConnectionMetadata.ValidatePort(options.ConnectionMethod, options.Port);
        return options.ConnectionMethod switch
        {
            ConnectionMethod.Serial => new SerialHostLinkFinsChannel(
                options.SerialOptions ?? new OmronSerialOptions(remoteHost)),
            ConnectionMethod.UDP => new UDPChannel(remoteHost, options.Port),
            _ => new TCPChannel(remoteHost, options.Port),
        };
    }

    /// <summary>Gets a display name for a memory data type.</summary>
    /// <typeparam name="TEnum">The enum type.</typeparam>
    /// <param name="dataType">The data type value.</param>
    /// <returns>The data type display name, or an empty string for an unnamed value.</returns>
    private static string GetDataTypeName<TEnum>(TEnum dataType)
        where TEnum : struct, Enum
    {
#if NET6_0_OR_GREATER
        return Enum.GetName(dataType) ?? string.Empty;
#else
        return Enum.GetName(typeof(TEnum), dataType) ?? string.Empty;
#endif
    }

    /// <summary>Validates arguments for a bit write.</summary>
    /// <param name="values">Bit values to write.</param>
    /// <param name="address">Starting word address.</param>
    /// <param name="startBitIndex">Starting bit index.</param>
    /// <param name="dataType">Bit memory area.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <c>values.Length == 0</c>.</exception>
    /// <exception cref="ArgumentException">Thrown when <c>!ValidateBitDataType(dataType)</c>.</exception>
    private void ValidateBitWriteArguments(
        bool[] values,
        ushort address,
        byte startBitIndex,
        MemoryBitDataType dataType)
    {
        OmronArgumentGuards.ThrowIfNull(values, nameof(values));

        ThrowIfNotInitialized();
        OmronArgumentGuards.ThrowIfGreaterThan(startBitIndex, ProtocolConstants.Fifteen, nameof(startBitIndex));

        if (values.Length == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(values),
                "The Values Array cannot be Empty");
        }

        if (startBitIndex + values.Length > ProtocolConstants.Sixteen)
        {
            throw new ArgumentOutOfRangeException(
                nameof(values),
                "The Values Array Length was greater than the Maximum Allowed of 16 Bits");
        }

        if (!ValidateBitDataType(dataType))
        {
            throw new ArgumentException(
                DataTypeMessagePrefix
                    + GetDataTypeName(dataType)
                    + DataTypeMessageSuffix,
                nameof(dataType));
        }

        if (ValidateBitAddress(address, dataType))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(
            nameof(address),
            $"{MaximumAddressMessagePrefix}'{GetDataTypeName(dataType)}{DataTypeNameSuffix}");
    }

    /// <summary>Throws when the PLC connection has not been initialized.</summary>
    /// <exception cref="OmronPLCException">Thrown when <c>!_isInitialized</c>.</exception>
    private void ThrowIfNotInitialized()
    {
        lock (_isInitializedLock)
        {
            if (!_isInitialized)
            {
                throw new OmronPLCException(PlcMustBeInitializedMessage);
            }
        }
    }

    /// <summary>Creates a channel failure message for the configured remote endpoint.</summary>
    /// <param name="messagePrefix">The failure message prefix.</param>
    /// <param name="messageSuffix">The optional failure message suffix.</param>
    /// <returns>The composed channel failure message.</returns>
    private string CreateChannelMessage(string messagePrefix, string messageSuffix = "")
    {
        var remoteEndpoint = $"{RemoteHost}:{Port}";
        return $"{messagePrefix} '{remoteEndpoint}'{messageSuffix}";
    }

    /// <summary>Validates a bit memory address.</summary>
    /// <param name="address">Address to validate.</param>
    /// <param name="dataType">Bit memory area.</param>
    /// <returns>True when the address is valid.</returns>
    private bool ValidateBitAddress(ushort address, MemoryBitDataType dataType) =>
        dataType switch
        {
            MemoryBitDataType.DataMemory => address
                < (PlcType == PlcType.NX1P2
                    ? ProtocolConstants.SixteenThousand
                    : ProtocolConstants.ThirtyTwoThousandSevenHundredSixtyEight),
            MemoryBitDataType.CommonIO =>
                address < ProtocolConstants.SixThousandOneHundredFortyFour,
            MemoryBitDataType.Work => address < ProtocolConstants.FiveHundredTwelve,
            MemoryBitDataType.Holding =>
                address < ProtocolConstants.OneThousandFiveHundredThirtySix,
            MemoryBitDataType.Auxiliary => address
                < (PlcType == PlcType.CJ2
                    ? ProtocolConstants.ElevenThousandFiveHundredThirtySix
                    : ProtocolConstants.NineHundredSixty),
            _ => false,
        };

    /// <summary>Validates a bit memory area.</summary>
    /// <param name="dataType">Bit memory area.</param>
    /// <returns>True when the memory area is supported.</returns>
    private bool ValidateBitDataType(MemoryBitDataType dataType) =>
        dataType switch
        {
            MemoryBitDataType.DataMemory => PlcType != PlcType.CP1,
            MemoryBitDataType.CommonIO
            or MemoryBitDataType.Work
            or MemoryBitDataType.Holding => true,
            MemoryBitDataType.Auxiliary => !IsNSeries,
            _ => false,
        };

    /// <summary>Validates a word memory range.</summary>
    /// <param name="startAddress">Starting address.</param>
    /// <param name="length">Range length.</param>
    /// <param name="dataType">Word memory area.</param>
    /// <returns>True when the range is valid.</returns>
    private bool ValidateWordStartAddress(
        ushort startAddress,
        int length,
        MemoryWordDataType dataType) =>
        dataType switch
        {
            MemoryWordDataType.DataMemory => startAddress + (length - 1)
                < (PlcType == PlcType.NX1P2
                    ? ProtocolConstants.SixteenThousand
                    : ProtocolConstants.ThirtyTwoThousandSevenHundredSixtyEight),
            MemoryWordDataType.CommonIO => startAddress + (length - 1)
                < ProtocolConstants.SixThousandOneHundredFortyFour,
            MemoryWordDataType.Work =>
                startAddress + (length - 1) < ProtocolConstants.FiveHundredTwelve,
            MemoryWordDataType.Holding => startAddress + (length - 1)
                < ProtocolConstants.OneThousandFiveHundredThirtySix,
            MemoryWordDataType.Auxiliary => startAddress + (length - 1)
                < (PlcType == PlcType.CJ2
                    ? ProtocolConstants.ElevenThousandFiveHundredThirtySix
                    : ProtocolConstants.NineHundredSixty),
            _ => false,
        };

    /// <summary>Validates a word memory area.</summary>
    /// <param name="dataType">Word memory area.</param>
    /// <returns>True when the memory area is supported.</returns>
    private bool ValidateWordDataType(MemoryWordDataType dataType) =>
        dataType switch
        {
            MemoryWordDataType.DataMemory
            or MemoryWordDataType.CommonIO
            or MemoryWordDataType.Work
            or MemoryWordDataType.Holding => true,
            MemoryWordDataType.Auxiliary => !IsNSeries,
            _ => false,
        };

    /// <summary>Requests controller identity and version information.</summary>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>A task representing the operation.</returns>
    private async Task RequestControllerInformationAsync(CancellationToken cancellationToken)
    {
        var request = ReadCPUUnitDataRequest.CreateNew(this);
        var requestResult = await Channel
            .ProcessRequestAsync(request, Timeout, Retries, cancellationToken)
            .ConfigureAwait(false);
        var result = ReadCPUUnitDataResponse.ExtractData(requestResult.Response);
        if (!string.IsNullOrEmpty(result.ControllerModel))
        {
            ControllerModel = result.ControllerModel;
            PlcType = OmronPLCConnectionMetadata.GetPLCType(ControllerModel);
        }

        if (!(result.ControllerVersion?.Length > 0))
        {
            return;
        }

        ControllerVersion = result.ControllerVersion;
    }
}
