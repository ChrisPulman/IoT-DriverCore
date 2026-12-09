// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using IoT.Driver.S7PlcRx.Mock;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Converts PLC profile settings to listener configuration.</summary>
internal static class SimulatorConnections
{
    /// <summary>The maximum classic rack number.</summary>
    private const byte MaximumRack = 7;

    /// <summary>The maximum classic slot number.</summary>
    private const byte MaximumSlot = 31;

    /// <summary>The number of low TSAP bits occupied by the slot.</summary>
    private const int SlotBits = 5;

    /// <summary>The hexadecimal width of a classic destination TSAP.</summary>
    private const int TsapLength = 4;

    /// <summary>The CPU module identity width in the classic SZL response.</summary>
    private const int CpuNameLength = 32;

    /// <summary>The order-code width in the classic SZL response.</summary>
    private const int OrderCodeLength = 20;

    /// <summary>Determines whether to start S7CommPlus for the configured device.</summary>
    /// <param name="connection">The configured protocols.</param>
    /// <param name="profile">The selected PLC profile.</param>
    /// <returns>Whether the symbolic listener is enabled.</returns>
    /// <exception cref="ArgumentException">The protocol selection is incompatible with the profile.</exception>
    internal static bool EnableSymbolic(SimulatorConnectionSettings connection, SimulatorPlcProfile profile)
    {
        var enabled = connection.EnableSymbolic ?? profile.SupportsSymbolic;
        if (enabled && !profile.SupportsSymbolic)
        {
            throw new ArgumentException($"{profile.Name} uses the classic S7 listener in this simulator.", nameof(connection));
        }

        if (!connection.EnableClassic && !enabled)
        {
            throw new ArgumentException("Enable at least one PLC listener.", nameof(connection));
        }

        return enabled;
    }

    /// <summary>Creates a managed classic S7 server with the specified CPU identity and connection settings.</summary>
    /// <param name="configuration">The simulator configuration.</param>
    /// <param name="profile">The selected PLC profile.</param>
    /// <param name="memory">The classic memory store.</param>
    /// <returns>The configured server.</returns>
    internal static ManagedS7Server CreateClassicServer(
        SimulatorConfiguration configuration,
        SimulatorPlcProfile profile,
        ManagedS7Memory memory)
    {
        var connection = configuration.Connection;
        var identity = new S7CpuIdentity(
            ReadIdentity(connection.CpuName, profile.Name, CpuNameLength),
            ReadIdentity(connection.OrderCode, profile.DefaultOrderCode, OrderCodeLength));
        var destination = ParseTsap(connection.ClassicTsap);
        var rackSlot = ParseRackSlot(connection, profile);
        var pduLength = configuration.PduLength == 0 ? profile.DefaultPduLength : configuration.PduLength;
        return new(memory) { Identity = identity, PduLength = pduLength, DestinationTsap = destination, RackSlot = rackSlot };
    }

    /// <summary>Reads an optional exact destination TSAP.</summary>
    /// <param name="value">The hexadecimal input.</param>
    /// <returns>The destination TSAP, or null to use rack and slot matching.</returns>
    /// <exception cref="ArgumentException">The input does not contain four hexadecimal digits.</exception>
    private static ushort? ParseTsap(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = value.AsSpan().Trim();
        if (text.Length != TsapLength || !ushort.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var tsap))
        {
            throw new ArgumentException("Enter exactly four hexadecimal digits for the classic destination TSAP.", nameof(value));
        }

        return tsap;
    }

    /// <summary>Encodes the optional rack and slot check for the classic connection.</summary>
    /// <param name="connection">The requested connection settings.</param>
    /// <param name="profile">The selected PLC profile.</param>
    /// <returns>The encoded rack and slot byte, or null to accept any location.</returns>
    /// <exception cref="ArgumentException">Either requested number is out of range.</exception>
    private static byte? ParseRackSlot(SimulatorConnectionSettings connection, SimulatorPlcProfile profile)
    {
        if (connection.Rack is null && connection.Slot is null)
        {
            return null;
        }

        var rack = connection.Rack ?? profile.DefaultRack;
        var slot = connection.Slot ?? profile.DefaultSlot;
        if (rack > MaximumRack || slot > MaximumSlot)
        {
            throw new ArgumentException("Choose a classic rack from 0 through 7 and a slot from 0 through 31.", nameof(connection));
        }

        return (byte)((rack << SlotBits) | slot);
    }

    /// <summary>Validates the printable ASCII identity returned to classic clients.</summary>
    /// <param name="value">The custom CPU identity field.</param>
    /// <param name="fallback">The profile default.</param>
    /// <param name="maximumLength">The available SZL field width.</param>
    /// <returns>The configured field text.</returns>
    /// <exception cref="ArgumentException">The identity exceeds the field width or contains non-ASCII text.</exception>
    private static string ReadIdentity(string? value, string fallback, int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        var text = value.Trim();
        if (text.Length > maximumLength || text.AsSpan().IndexOfAnyExceptInRange(' ', '~') >= 0)
        {
            throw new ArgumentException($"Use at most {maximumLength} printable ASCII characters for the CPU name or order code.", nameof(value));
        }

        return text;
    }
}
