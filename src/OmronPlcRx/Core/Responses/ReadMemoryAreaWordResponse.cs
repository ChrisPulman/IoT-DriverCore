// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
using IoT.Driver.OmronPlcRx.Reactive.Core.Requests;
#else
using IoT.Driver.OmronPlcRx.Core.Requests;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.OmronPlcRx.Reactive.Core.Responses;
#else
namespace IoT.Driver.OmronPlcRx.Core.Responses;
#endif

/// <summary>Represents the r ea dm em or ya re aw or dr es po ns e type.</summary>
internal static class ReadMemoryAreaWordResponse
{
    /// <summary>Initializes a new instance of the <see cref="ExtractValues"/> class.</summary>
    /// <param name="request">The r eq ue st value.</param>
    /// <param name="response">The r es po ns e value.</param>
    /// <returns>The result produced by the operation.</returns>
    /// <exception cref="FINSException">Thrown when <c>data is null || data.Length &lt; request.Length * ProtocolConstants.Two</c>.</exception>
    internal static short[] ExtractValues(ReadMemoryAreaWordRequest request, FINSResponse response)
    {
        var data = response.Data;
        if (data is null || data.Length < request.Length * ProtocolConstants.Two)
        {
            var actual = data?.Length ?? 0;
            throw new FINSException(
                $"The Response Data Length of '{actual}' was too short - Expecting a Length of '{(request.Length * ProtocolConstants.Two)}'");
        }

        var values = new short[request.Length];

        for (int i = 0, w = 0; i < request.Length * ProtocolConstants.Two; i += ProtocolConstants.Two, w++)
        {
            // Data is big-endian per protocol, convert to host order (little-endian)
            values[w] = (short)((data[i] << 8) | data[i + 1]);
        }

        return values;
    }
}
