// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Xml.Linq;

namespace IoT.Driver.S7PlcRx.Simulator.Import;

/// <summary>Reads WinCC workbook data.</summary>
public static partial class WinCcTagImporter
{
    /// <summary>Classifies a row and validates its PLC definition.</summary>
    /// <param name="row">The row value.</param>
    /// <param name="shared">The shared value.</param>
    /// <param name="headers">The headers value.</param>
    /// <param name="connection">The connection value.</param>
    /// <param name="tag">The tag value.</param>
    /// <param name="issue">The issue value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static string ReadRow(XElement row, string[] shared, Dictionary<string, string> headers, string? connection, out SimulatorTag? tag, out WinCcImportIssue? issue)
    {
        tag = null;
        issue = null;
        var cells = Cells(row, shared);
        string Get(string name) => cells.GetValueOrDefault(headers[name], string.Empty);
        if (IsBlank(cells))
        {
            return "blank";
        }

        var rowConnection = Get(ConnectionColumn).Trim();
        if (Missing(rowConnection))
        {
            return "hmi";
        }

        if (connection is not null && !string.Equals(connection, rowConnection, StringComparison.Ordinal))
        {
            return "filtered";
        }

        var (path, access, type, adsSymbol) = ReadAddress(cells, headers);
        var message = ValidateDefinition(path, access, type, Get("Start value"), out var initial);
        if (message is not null)
        {
            issue = new((int?)row.Attribute("r") ?? 0, message);
            return "invalid";
        }

        if (!TryStringLength(type, Get("Length"), initial, out var length))
        {
            issue = new((int?)row.Attribute("r") ?? 0, "Set a valid PLC string capacity and ensure the start value fits it (STRING 1..254, WSTRING 1..4096).");
            return "invalid";
        }

        _ = TryPath(path, out _, out var depth);
        if (depth == 1)
        {
            path = $"WinCcGlobals.{path}";
        }

        tag = new(path, type, initial) { StringLength = length, AdsSymbol = adsSymbol };
        return "tag";
    }

    /// <summary>Resolves either Siemens symbolic columns or a Beckhoff OPC UA address.</summary>
    /// <param name="cells">The row cells.</param>
    /// <param name="headers">The exported column coordinates.</param>
    /// <returns>The path, access method, scalar type, and optional exact ADS symbol.</returns>
    private static (string Path, string Access, string Type, string? AdsSymbol) ReadAddress(Dictionary<string, string> cells, Dictionary<string, string> headers)
    {
        string Get(string name) => cells.GetValueOrDefault(headers[name], string.Empty);
        var symbol = ReadAdsSymbol(Get("PLC tag"), cells, headers);
        return symbol is null
            ? (Get("PLC tag").Trim(), Get("Access Method"), Get("DataType"), null)
            : (GetAdsPath(symbol), "Symbolic access", NormalizeAdsType(Get("DataType")), symbol);
    }

    /// <summary>Extracts an exact Beckhoff symbol when the Siemens PLC tag column is absent.</summary>
    /// <param name="plcTag">The Siemens symbolic path cell.</param>
    /// <param name="cells">The row cells.</param>
    /// <param name="headers">The exported column coordinates.</param>
    /// <returns>The exact ADS symbol, or null for other address formats.</returns>
    private static string? ReadAdsSymbol(string plcTag, Dictionary<string, string> cells, Dictionary<string, string> headers)
    {
        const string BeckhoffPrefix = "ns=urn:BeckhoffAutomation:Ua:PLC1;s=";
        if (!Missing(plcTag.Trim()) || !headers.TryGetValue("Address", out var addressColumn))
        {
            return null;
        }

        var address = cells.GetValueOrDefault(addressColumn, string.Empty);
        return address.StartsWith(BeckhoffPrefix, StringComparison.Ordinal) ? address[BeckhoffPrefix.Length..] : null;
    }

    /// <summary>Maps OPC UA scalar names to their equivalent PLC scalar types.</summary>
    /// <param name="type">The exported OPC UA type.</param>
    /// <returns>The equivalent simulator type or the unchanged unsupported type.</returns>
    private static string NormalizeAdsType(string type) => type switch
    {
        "Boolean" => "Bool",
        "Float" => "Real",
        "Double" => "LReal",
        "Int16" => "Int",
        "UInt16" => "UInt",
        "Int32" => "DInt",
        "UInt32" => "UDInt",
        "Int64" => "LInt",
        "UInt64" => "ULInt",
        _ => type,
    };

    /// <summary>Retains supported ADS paths and safely quotes other ADS symbol syntax.</summary>
    /// <param name="symbol">The exact ADS symbol from the OPC UA address.</param>
    /// <returns>A supported simulator symbolic path.</returns>
    private static string GetAdsPath(string symbol)
    {
        if (TryPath(symbol, out _, out _))
        {
            return symbol;
        }

        if (Missing(symbol) || HasControl(symbol))
        {
            return string.Empty;
        }

        var components = symbol.Split('.');
        for (var index = 0; index < components.Length; index++)
        {
            var component = components[index];
            var candidate = index == 0 ? component : $"Ads.{component}";
            if (!TryPath(candidate, out _, out _))
            {
                components[index] = $"\"{component.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
            }
        }

        return string.Join('.', components);
    }

    /// <summary>Checks whether the simulator can represent the definition.</summary>
    /// <param name="path">The path value.</param>
    /// <param name="access">The access value.</param>
    /// <param name="type">The type value.</param>
    /// <param name="value">The exported text.</param>
    /// <param name="initial">The initial value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static string? ValidateDefinition(string path, string access, string type, string value, out string initial)
    {
        initial = string.Empty;
        if (Missing(path) || HasControl(path))
        {
            return "Set a valid PLC tag symbolic path; the HMI label is not a PLC address.";
        }

        if (!string.Equals(access, "Symbolic access", StringComparison.OrdinalIgnoreCase))
        {
            return "Select symbolic access and export the PLC symbolic path; absolute addresses cannot be inferred.";
        }

        if (!TryPath(path, out _, out _))
        {
            return "Use a valid symbolic path with an unindexed root and at most one integer array index per member.";
        }

        return TryValue(type, value, out initial)
            ? null
            : $"PLC type '{type}' or start value is unsupported. Export a supported scalar type with a valid invariant start value.";
    }

    /// <summary>Recognizes empty worksheet rows.</summary>
    /// <param name="cells">The cells value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static bool IsBlank(Dictionary<string, string> cells)
    {
        foreach (var value in cells.Values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Rejects control characters in symbolic paths.</summary>
    /// <param name="path">The path value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static bool HasControl(string path)
    {
        foreach (var character in path)
        {
            if (char.IsControl(character))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates a scalar default without changing its PLC type.</summary>
    /// <param name="type">The type value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static string DefaultValue(string type) => type switch
    {
        "Bool" => "False",
        "String" or "WString" => string.Empty,
        _ => "0",
    };

    /// <summary>Preserves declared string capacity.</summary>
    /// <param name="type">The PLC scalar type.</param>
    /// <param name="text">The exported capacity.</param>
    /// <param name="initial">The initial text.</param>
    /// <param name="length">The validated capacity.</param>
    /// <returns>Whether the capacity and text are valid.</returns>
    private static bool TryStringLength(string type, string text, string initial, out int? length)
    {
        length = null;
        if (type is not "String" and not "WString")
        {
            return true;
        }

        const int MaximumString = 254;
        const int MaximumWideString = 4096;
        var maximum = type == "String" ? MaximumString : MaximumWideString;
        if (Missing(text))
        {
            return initial.Length <= maximum;
        }

        if (!int.TryParse(text, CultureInfo.InvariantCulture, out var parsed) || parsed < 1 || parsed > maximum)
        {
            return false;
        }

        length = parsed;
        return initial.Length <= parsed;
    }
}
