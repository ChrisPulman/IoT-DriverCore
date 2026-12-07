// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace IoT.Driver.Core;

/// <summary>Encodes and decodes tag metadata as a URL-encoded query string.</summary>
internal static class MetadataCodec
{
    /// <summary>Encodes <paramref name="metadata"/> as a URL-encoded ampersand-separated key=value string.</summary>
    /// <param name="metadata">The metadata dictionary to encode.</param>
    /// <returns>The encoded string, or an empty string when the dictionary is empty.</returns>
    internal static string Encode(IReadOnlyDictionary<string, string> metadata)
    {
        var ordered = new List<KeyValuePair<string, string>>(metadata.Count);
        ordered.AddRange(metadata);

        ordered.Sort(static (left, right) => StringComparer.Ordinal.Compare(left.Key, right.Key));
        var encoded = new StringBuilder();
        for (var index = 0; index < ordered.Count; index++)
        {
            if (index > 0)
            {
                _ = encoded.Append('&');
            }

            var item = ordered[index];
            _ = encoded.Append(Uri.EscapeDataString(item.Key));
            _ = encoded.Append('=');
            _ = encoded.Append(Uri.EscapeDataString(item.Value));
        }

        return encoded.ToString();
    }

    /// <summary>Decodes a URL-encoded key=value pair string into a metadata dictionary.</summary>
    /// <param name="value">The encoded string to decode.</param>
    /// <returns>A read-only dictionary containing the decoded metadata entries.</returns>
    /// <exception cref="FormatException">Thrown when <c>separator &lt; 1</c>.</exception>
    internal static IReadOnlyDictionary<string, string> Decode(string value)
    {
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);

        if (string.IsNullOrEmpty(value))
        {
            return metadata;
        }

        foreach (var pair in value.Split('&'))
        {
            var separator = pair.IndexOf('=');

            if (separator < 1)
            {
                throw new FormatException("Metadata must contain URL-escaped key=value pairs.");
            }

            var key = Uri.UnescapeDataString(pair[..separator]);
            var itemValue = Uri.UnescapeDataString(pair[(separator + 1)..]);
            metadata.Add(LogicalTag.Required(key, nameof(value)), itemValue);
        }

        return metadata;
    }
}
