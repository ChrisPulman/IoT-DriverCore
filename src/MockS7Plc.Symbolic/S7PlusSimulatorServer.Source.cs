// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Symbolic;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Routes mapped scalar operations to an asynchronous value source.</summary>
public sealed partial class S7PlusSimulatorServer
{
    /// <summary>Reads a symbol from its configured source or the local store.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="cancellationToken">Cancellation for the read.</param>
    /// <returns>The declaration and detached current value.</returns>
    /// <exception cref="IOException">The source returns an incompatible scalar type.</exception>
    public async ValueTask<SimulatorSymbol> ReadSymbolAsync(string path, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Entry entry;
        lock (_gate)
        {
            entry = _entries[Canonical(path)];
            if (_symbolSource is null || string.IsNullOrWhiteSpace(entry.Symbol.AdsSymbol))
            {
                _ = Interlocked.Increment(ref _reads);
                return entry.Symbol with { Value = Clone(entry.Value) };
            }
        }

        var value = await _symbolSource.ReadAsync(entry.Symbol, cancellationToken).ConfigureAwait(false);
        if (value.DataType != entry.Symbol.Value.DataType || value.Flags != 0)
        {
            throw new IOException("The source returned a value with an incompatible scalar type.");
        }

        ValidateStringValue(value, entry.StringLength, entry.Symbol.IsNarrowString);
        var snapshot = Clone(value);
        _ = Interlocked.Increment(ref _reads);
        return entry.Symbol with { Value = snapshot };
    }

    /// <summary>Writes a symbol through its configured source or the local store.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="value">The replacement scalar.</param>
    /// <param name="cancellationToken">Cancellation for the write.</param>
    /// <returns>The write operation.</returns>
    public async ValueTask WriteAsync(string path, S7SymbolicValue value, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(value);
        Entry entry;
        S7SymbolicValue snapshot;
        lock (_gate)
        {
            entry = _entries[Canonical(path)];
            if (_symbolSource is null || string.IsNullOrWhiteSpace(entry.Symbol.AdsSymbol))
            {
                SetValue(entry, value);
                return;
            }

            ValidateWrite(entry, value);
            snapshot = Clone(value);
        }

        await _symbolSource.WriteAsync(entry.Symbol, snapshot, cancellationToken).ConfigureAwait(false);
        _ = Interlocked.Increment(ref _writes);
    }
}
