// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using IoT.Driver.Core;
using IoT.Driver.S7PlcRx.Symbolic;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Owns one certificate-pinned S7CommPlus connection.</summary>
/// <param name="options">The controller endpoint and certificate policy.</param>
internal sealed class ViewerSession(S7SymbolicConnectionOptions options) : IAsyncDisposable
{
    /// <summary>Cancels outstanding reads when the connection closes.</summary>
    private readonly CancellationTokenSource _lifetime = new();

    /// <summary>The symbolic protocol client.</summary>
    private readonly S7SymbolicClient _client = new(options);

    /// <summary>Gets the endpoint being monitored.</summary>
    internal string Endpoint => $"{options.Host}:{options.Port}";

    /// <summary>Gets the token cancelled when this connection closes.</summary>
    internal CancellationToken Token => _lifetime.Token;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _lifetime.CancelAsync();
        try
        {
            await _client.DisposeAsync();
        }
        finally
        {
            _lifetime.Dispose();
        }
    }

    /// <summary>Establishes the pinned connection and browses the tag table.</summary>
    /// <returns>The symbols ordered by path.</returns>
    internal async Task<TagRow[]> ConnectAsync()
    {
        var token = _lifetime.Token;
        await _client.ConnectAsync(token);
        var symbols = await _client.BrowseAsync(token);
        Array.Sort(symbols, static (first, second) => StringComparer.OrdinalIgnoreCase.Compare(first.Path, second.Path));
        return Array.ConvertAll(symbols, static symbol => new TagRow(symbol));
    }

    /// <summary>Refreshes the supplied rows in place.</summary>
    /// <param name="tags">The visible rows or the row being verified after a write.</param>
    /// <returns>The refresh operation.</returns>
    internal async Task ReadPageAsync(TagRow[] tags)
    {
        var token = _lifetime.Token;
        var scalars = Array.FindAll(tags, static tag => !tag.IsText);
        if (scalars.Length != 0)
        {
            var results = await _client.ReadManyAsync(Array.ConvertAll(scalars, static tag => tag.Path), token);
            for (var index = 0; index < scalars.Length; index++)
            {
                scalars[index].Update(results[index]);
            }
        }

        foreach (var tag in tags)
        {
            if (!tag.IsText)
            {
                continue;
            }

            try
            {
                tag.Update(await _client.ReadAsync(new LogicalTagKey<string>(tag.Path), token));
            }
            catch (S7SymbolicException exception) when (exception.ErrorCode != 0)
            {
                tag.SetUnavailable($"S7 error 0x{exception.ErrorCode:X}");
            }
        }
    }

    /// <summary>Sends one typed scalar write to the simulator.</summary>
    /// <param name="tag">The write target.</param>
    /// <param name="value">The parsed value.</param>
    /// <returns>The write acknowledgement.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task WriteAsync(TagRow tag, object value) => _client.WriteAsync(tag.Path, value, _lifetime.Token);
}
