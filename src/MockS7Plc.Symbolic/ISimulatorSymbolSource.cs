// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Symbolic;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Provides asynchronous values for mapped simulator symbols.</summary>
public interface ISimulatorSymbolSource
{
    /// <summary>Reads the mapped symbol value.</summary>
    /// <param name="symbol">The configured symbol declaration.</param>
    /// <param name="cancellationToken">Cancellation for the backend operation.</param>
    /// <returns>The current value with the declared scalar type.</returns>
    ValueTask<S7SymbolicValue> ReadAsync(SimulatorSymbol symbol, CancellationToken cancellationToken);

    /// <summary>Writes the mapped symbol value.</summary>
    /// <param name="symbol">The configured symbol declaration.</param>
    /// <param name="value">The validated replacement scalar value.</param>
    /// <param name="cancellationToken">Cancellation for the backend operation.</param>
    /// <returns>The backend write operation.</returns>
    ValueTask WriteAsync(SimulatorSymbol symbol, S7SymbolicValue value, CancellationToken cancellationToken);
}
