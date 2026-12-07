// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

#if REACTIVE_SHIM
namespace IoT.Driver.ModbusRx.Reactive.IO;
#else
namespace IoT.Driver.ModbusRx.IO;
#endif

/// <summary>Provides Stream Resource Utility functionality.</summary>
internal static class StreamResourceUtility
{
    /// <summary>Executes the Read Line Async operation.</summary>
    /// <param name="stream">The stream value.</param>
    /// <returns>The result.</returns>
    /// <exception cref="TimeoutException">Thrown when <c>stream.ReadTimeout &gt; 0</c>.</exception>
    /// <exception cref="IOException">Thrown when <c>await stream.ReadAsync(singleByteBuffer, 0, 1) == 0</c>.</exception>
    internal static async Task<string> ReadLineAsync(IStreamResource stream)
    {
        var result = new StringBuilder();
        var singleByteBuffer = new byte[1];
        var singleCharBuffer = new char[1];

        do
        {
            if (await stream.ReadAsync(singleByteBuffer, 0, 1) == 0)
            {
                if (stream.ReadTimeout > 0)
                {
                    throw new TimeoutException("The stream timed out before a complete line was received.");
                }

                throw new IOException("The stream ended before a complete line was received.");
            }

            _ = Encoding.UTF8.GetChars(singleByteBuffer, 0, 1, singleCharBuffer, 0);
            _ = result.Append(singleCharBuffer[0]);
        }
        while (!result.ToString().EndsWith(Modbus.NewLine, StringComparison.Ordinal));

        return result.ToString(0, result.Length - Modbus.NewLine.Length);
    }
}
