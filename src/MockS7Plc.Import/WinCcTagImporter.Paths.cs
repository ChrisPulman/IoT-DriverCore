// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;

namespace IoT.Driver.S7PlcRx.Simulator.Import;

/// <summary>Validates supported symbolic paths and compares equivalent spellings.</summary>
public static partial class WinCcTagImporter
{
    /// <summary>Returns an ordinal comparison key with decoded names and normalized indices.</summary>
    /// <param name="path">The symbolic path to compare.</param>
    /// <returns>A canonical key; quoted and unquoted equivalent names share a key.</returns>
    /// <exception cref="ArgumentException">The path syntax is invalid or unsupported.</exception>
    public static string GetPathKey(string path)
    {
        if (!TryPath(path, out var key, out _))
        {
            throw new ArgumentException("Use bounded symbolic paths with one integer array index per member and an unindexed root.", nameof(path));
        }

        return key;
    }

    /// <summary>Parses bounded paths with at most one index per member.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="key">The comparison key.</param>
    /// <param name="depth">The number of components.</param>
    /// <returns>Whether the syntax and shape are supported.</returns>
    private static bool TryPath(string path, out string key, out int depth)
    {
        const int MaximumPath = 4096;
        const int MaximumDepth = 64;
        key = string.Empty;
        depth = 0;
        if (string.IsNullOrWhiteSpace(path) || path.Length > MaximumPath || HasControl(path))
        {
            return false;
        }

        var position = 0;
        var builder = new StringBuilder();
        while (position < path.Length)
        {
            if (!ReadName(path, ref position, out var name) || !ReadIndex(path, ref position, depth, out var index))
            {
                return false;
            }

            _ = builder.Append(name.Length).Append(':').Append(name).Append(index).Append(';');
            depth++;
            if (depth > MaximumDepth || !ReadSeparator(path, ref position))
            {
                return false;
            }
        }

        key = builder.ToString();
        return true;
    }

    /// <summary>Consumes a separator unless the path has ended.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="position">The next character position.</param>
    /// <returns>Whether the separator is valid.</returns>
    private static bool ReadSeparator(string path, ref int position)
    {
        if (position == path.Length)
        {
            return true;
        }

        var character = path[position];
        position++;
        return character == '.' && position < path.Length;
    }

    /// <summary>Reads one optional signed array index.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="position">The next character position.</param>
    /// <param name="depth">The component depth.</param>
    /// <param name="index">The normalized coordinate.</param>
    /// <returns>Whether the coordinate is valid.</returns>
    private static bool ReadIndex(string path, ref int position, int depth, out string index)
    {
        index = string.Empty;
        if (position == path.Length || path[position] != '[')
        {
            return true;
        }

        var end = path.IndexOf(']', position);
        if (depth == 0 || end < 0 || !int.TryParse(path.AsSpan(position + 1, end - position - 1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var coordinate))
        {
            return false;
        }

        position = end + 1;
        index = $"[{coordinate.ToString(CultureInfo.InvariantCulture)}]";
        return true;
    }

    /// <summary>Reads a quoted or plain symbolic component.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="position">The next character position.</param>
    /// <param name="name">The decoded name.</param>
    /// <returns>Whether the component is valid.</returns>
    private static bool ReadName(string path, ref int position, out string name)
    {
        if (path[position] == '"')
        {
            return ReadQuoted(path, ref position, out name);
        }

        var start = position;
        while (position < path.Length && path[position] is not '.' and not '[')
        {
            if (path[position] is ']' or '"' || char.IsWhiteSpace(path[position]))
            {
                name = string.Empty;
                return false;
            }

            position++;
        }

        name = path[start..position];
        return name.Length != 0;
    }

    /// <summary>Reads doubled quote escaping inside a quoted name.</summary>
    /// <param name="path">The symbolic path.</param>
    /// <param name="position">The next character position.</param>
    /// <param name="name">The decoded name.</param>
    /// <returns>Whether the quote closes after a nonempty name.</returns>
    private static bool ReadQuoted(string path, ref int position, out string name)
    {
        position++;
        var builder = new StringBuilder();
        name = string.Empty;
        while (position < path.Length)
        {
            var character = path[position];
            position++;
            if (character != '"')
            {
                _ = builder.Append(character);
                continue;
            }

            if (position == path.Length || path[position] != '"')
            {
                name = builder.ToString();
                return name.Length != 0;
            }

            _ = builder.Append('"');
            position++;
        }

        return false;
    }
}
