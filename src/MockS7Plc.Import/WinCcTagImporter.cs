// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Linq;

namespace IoT.Driver.S7PlcRx.Simulator.Import;

/// <summary>Reads WinCC XLSX exports without modifying the workbook.</summary>
public static partial class WinCcTagImporter
{
    /// <summary>Names the connection column.</summary>
    private const string ConnectionColumn = "Connection";

    /// <summary>Limits XML part expansion.</summary>
    private const long MaximumPartBytes = 32 * 1024 * 1024;

    /// <summary>Spreadsheet namespace.</summary>
    private static readonly XNamespace Spreadsheet = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    /// <summary>Relationship namespace.</summary>
    private static readonly XNamespace Relationships = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    /// <summary>Reads supported tags from all exported PLC connections.</summary>
    /// <param name="workbook">The readable XLSX stream, left open after reading.</param>
    /// <returns>The imported tags and skipped-row diagnostics.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WinCcImportResult Read(Stream workbook) => Read(workbook, null);

    /// <summary>Reads supported symbolic PLC tags from the Hmi Tags worksheet.</summary>
    /// <param name="workbook">A readable, seekable XLSX stream, left open after reading.</param>
    /// <param name="connection">An optional exact connection name to select.</param>
    /// <returns>The tags and diagnostics for skipped rows.</returns>
    /// <exception cref="InvalidDataException">The workbook structure or size is invalid.</exception>
    public static WinCcImportResult Read(Stream workbook, string? connection)
    {
        ArgumentNullException.ThrowIfNull(workbook);
        using var archive = new ZipArchive(workbook, ZipArchiveMode.Read, leaveOpen: true);
        if (archive.Entries.Count > 1024)
        {
            throw new InvalidDataException("The workbook contains too many ZIP parts (maximum 1024).");
        }

        var rows = ReadRows(archive);
        var shared = ReadShared(archive);
        var headers = ReadHeaders(rows[0], shared);

        var tags = new List<SimulatorTag>();
        var issues = new List<WinCcImportIssue>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var hmiOnly = 0;
        var duplicates = 0;
        for (var rowIndex = 1; rowIndex < rows.Length; rowIndex++)
        {
            var row = rows[rowIndex];
            var outcome = ReadRow(row, shared, headers, connection, out var tag, out var issue);
            if (outcome == "hmi")
            {
                hmiOnly++;
            }

            if (issue is not null)
            {
                issues.Add(issue);
            }

            if (tag is not null)
            {
                if (seen.Add(GetPathKey(tag.Path)))
                {
                    tags.Add(tag);
                }
                else
                {
                    duplicates++;
                }
            }
        }

        return new(tags.ToArray(), hmiOnly, duplicates, issues.ToArray());
    }

    /// <summary>Recognizes absent exported values.</summary>
    /// <param name="value">The exported text.</param>
    /// <returns>The decoded or validated result.</returns>
    private static bool Missing(string value) => string.IsNullOrWhiteSpace(value) || value == "<No Value>";

    /// <summary>Loads bounded XML without external entities.</summary>
    /// <param name="archive">The archive value.</param>
    /// <param name="name">The name value.</param>
    /// <returns>The decoded or validated result.</returns>
    /// <exception cref="InvalidDataException">The workbook data is invalid.</exception>
    private static XDocument Load(ZipArchive archive, string name)
    {
        var entry = archive.GetEntry(name) ?? throw new InvalidDataException($"Workbook part '{name}' is missing.");
        if (entry.Length > MaximumPartBytes)
        {
            throw new InvalidDataException($"Workbook part '{name}' exceeds the 32 MiB limit.");
        }

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaximumPartBytes });
        return XDocument.Load(reader);
    }

    /// <summary>Decodes worksheet cells.</summary>
    /// <param name="row">The row value.</param>
    /// <param name="shared">The shared value.</param>
    /// <returns>The decoded or validated result.</returns>
    /// <exception cref="InvalidDataException">The workbook data is invalid.</exception>
    private static Dictionary<string, string> Cells(XElement row, string[] shared)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var cell in row.Elements(Spreadsheet + "c"))
        {
            var reference = (string?)cell.Attribute("r") ?? throw new InvalidDataException("A worksheet cell has no coordinate.");
            var columnLength = 0;
            while (columnLength < reference.Length && char.IsLetter(reference[columnLength]))
            {
                columnLength++;
            }

            var column = reference[..columnLength];
            var value = (string?)cell.Element(Spreadsheet + "v") ?? string.Empty;
            switch ((string?)cell.Attribute("t"))
            {
                case "s":
                {
                    if (!int.TryParse(value, CultureInfo.InvariantCulture, out var index) || index < 0 || index >= shared.Length)
                    {
                        throw new InvalidDataException($"Cell '{reference}' has an invalid shared-string index.");
                    }

                    value = shared[index];
                    break;
                }

                case "inlineStr":
                {
                    value = Text(cell);
                    break;
                }
            }

            result[column] = value;
        }

        return result;
    }

    /// <summary>Validates scalar values.</summary>
    /// <param name="type">The type value.</param>
    /// <param name="value">The exported text.</param>
    /// <param name="initial">The initial value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static bool TryValue(string type, string value, out string initial)
    {
        var absent = Missing(value);
        initial = value;
        if (absent)
        {
            initial = DefaultValue(type);
        }

        return ValidateSmall(type, initial) || ValidateLarge(type, initial);
    }

    /// <summary>Validates small scalar values.</summary>
    /// <param name="type">The type value.</param>
    /// <param name="initial">The initial value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static bool ValidateSmall(string type, string initial) => type switch
        {
            "Bool" => bool.TryParse(initial, out _),
            "SInt" => sbyte.TryParse(initial, CultureInfo.InvariantCulture, out _),
            "USInt" or "Byte" => byte.TryParse(initial, CultureInfo.InvariantCulture, out _),
            "Int" => short.TryParse(initial, CultureInfo.InvariantCulture, out _),
            "UInt" or "Word" => ushort.TryParse(initial, CultureInfo.InvariantCulture, out _),
            "DInt" => int.TryParse(initial, CultureInfo.InvariantCulture, out _),
            "UDInt" or "DWord" => uint.TryParse(initial, CultureInfo.InvariantCulture, out _),
            _ => false,
        };

    /// <summary>Validates wide scalar values.</summary>
    /// <param name="type">The type value.</param>
    /// <param name="initial">The initial value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static bool ValidateLarge(string type, string initial) => type switch
        {
            "LInt" => long.TryParse(initial, CultureInfo.InvariantCulture, out _),
            "ULInt" or "LWord" => ulong.TryParse(initial, CultureInfo.InvariantCulture, out _),
            "Real" => float.TryParse(initial, CultureInfo.InvariantCulture, out var real) && float.IsFinite(real),
            "LReal" => double.TryParse(initial, CultureInfo.InvariantCulture, out var longReal) && double.IsFinite(longReal),
            "String" or "WString" => true,
            _ => false,
        };
}
