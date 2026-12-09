// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Net;

namespace IoT.Driver.S7PlcRx.Simulator;

/// <summary>Validates live data source settings without contacting a PLC.</summary>
internal static class SimulatorDataSources
{
    /// <summary>The number of bytes in an AMS Net ID.</summary>
    private const int AmsNetIdSize = 6;

    /// <summary>Validates the configured mode, endpoint, and mapped symbols.</summary>
    /// <param name="configuration">The simulator settings.</param>
    /// <param name="symbolicEnabled">Whether symbolic S7CommPlus is enabled.</param>
    /// <exception cref="ArgumentException">The selected data source cannot be configured.</exception>
    internal static void Validate(SimulatorConfiguration configuration, bool symbolicEnabled)
    {
        var source = configuration.DataSource;
        ArgumentNullException.ThrowIfNull(source);
        if (source.Mode == SimulatorDataSourceMode.Simulation)
        {
            return;
        }

        if (source.Mode != SimulatorDataSourceMode.BeckhoffAds)
        {
            throw new ArgumentException("Choose Simulation or Beckhoff ADS as the data source.", nameof(configuration));
        }

        if (!symbolicEnabled)
        {
            throw new ArgumentException("Enable symbolic S7CommPlus to publish the Beckhoff ADS tags.", nameof(configuration));
        }

        ValidateAdsEndpoint(source);
        ValidateMappings(configuration.Tags, source.SubscriptionRoot);
    }

    /// <summary>Checks for a complete path segment below a configured structure.</summary>
    /// <param name="path">The mapped ADS path.</param>
    /// <param name="root">The structure's ADS path.</param>
    /// <returns>Whether the path addresses a descendant of the structure.</returns>
    internal static bool IsDescendant(string? path, string root) =>
        path is not null && path.Length > root.Length && path[root.Length] == '.' && path.StartsWith(root, StringComparison.OrdinalIgnoreCase);

    /// <summary>Checks the AMS Net ID and port.</summary>
    /// <param name="source">The selected source.</param>
    /// <exception cref="ArgumentException">An ADS connection setting is invalid.</exception>
    private static void ValidateAdsEndpoint(SimulatorDataSourceSettings source)
    {
        var parts = source.AmsNetId?.Split('.');
        if (parts is not { Length: AmsNetIdSize } || Array.Exists(parts, static part => !byte.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out _)))
        {
            throw new ArgumentException("AMS Net ID must contain six numbers from 0 to 255, separated by dots.", nameof(source));
        }

        if (source.Port is < 1 or > IPEndPoint.MaxPort)
        {
            throw new ArgumentException("ADS port must be between 1 and 65535.", nameof(source));
        }
    }

    /// <summary>Rejects incomplete mappings and confirms that the live source has work to do.</summary>
    /// <param name="tags">The configured symbolic tags.</param>
    /// <param name="subscriptionRoot">The optional ADS structure to subscribe to.</param>
    /// <exception cref="ArgumentException">The configuration has no valid ADS mapping.</exception>
    private static void ValidateMappings(SimulatorTag[] tags, string subscriptionRoot)
    {
        var hasMapping = false;
        foreach (var tag in tags)
        {
            ArgumentNullException.ThrowIfNull(tag);
            if (tag.AdsSymbol is not { } symbol)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(symbol) || !symbol.AsSpan().Trim().SequenceEqual(symbol))
            {
                throw new ArgumentException($"Tag '{tag.Path}' has an invalid ADS symbol path.", nameof(tags));
            }

            hasMapping = true;
        }

        if (!hasMapping)
        {
            throw new ArgumentException("Import a Beckhoff OPC WinCC export or enter an ADS symbol for at least one tag.", nameof(tags));
        }

        if (!string.IsNullOrEmpty(subscriptionRoot) && !Array.Exists(tags, tag => IsDescendant(tag.AdsSymbol, subscriptionRoot)))
        {
            throw new ArgumentException("The ADS subscription structure must contain at least one mapped ADS tag.", nameof(subscriptionRoot));
        }
    }
}
