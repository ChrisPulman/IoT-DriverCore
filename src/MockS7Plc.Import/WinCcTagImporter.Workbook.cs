// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace IoT.Driver.S7PlcRx.Simulator.Import;

/// <summary>Reads WinCC workbook data.</summary>
public static partial class WinCcTagImporter
{
    /// <summary>Resolves and reads the exported worksheet.</summary>
    /// <param name="archive">The archive value.</param>
    /// <returns>The decoded or validated result.</returns>
    /// <exception cref="InvalidDataException">The workbook data is invalid.</exception>
    private static XElement[] ReadRows(ZipArchive archive)
    {
        var book = Load(archive, "xl/workbook.xml");
        XElement? sheet = null;
        foreach (var candidate in book.Descendants(Spreadsheet + "sheet"))
        {
            if ((string?)candidate.Attribute("name") != "Hmi Tags")
            {
                continue;
            }

            sheet = candidate;
            break;
        }

        if (sheet is null)
        {
            throw new InvalidDataException("Export the WinCC worksheet named 'Hmi Tags'.");
        }

        var part = ResolvePart(archive, (string?)sheet.Attribute(Relationships + "id"));
        var rows = new List<XElement>();
        foreach (var row in Load(archive, part).Descendants(Spreadsheet + "row"))
        {
            rows.Add(row);
        }

        const int MaximumRows = 100_001;
        if (rows.Count is 0 or > MaximumRows)
        {
            throw new InvalidDataException("The worksheet must contain a header and at most 100000 data rows.");
        }

        return rows.ToArray();
    }

    /// <summary>Resolves a local worksheet relationship.</summary>
    /// <param name="archive">The archive value.</param>
    /// <param name="id">The id value.</param>
    /// <returns>The decoded or validated result.</returns>
    /// <exception cref="InvalidDataException">The workbook data is invalid.</exception>
    private static string ResolvePart(ZipArchive archive, string? id)
    {
        var rels = Load(archive, "xl/_rels/workbook.xml.rels");
        foreach (var relation in rels.Root?.Elements() ?? [])
        {
            if ((string?)relation.Attribute("Id") != id)
            {
                continue;
            }

            if ((string?)relation.Attribute("TargetMode") == "External")
            {
                throw new InvalidDataException("External worksheet relationships are not supported.");
            }

            var target = (string?)relation.Attribute("Target") ?? throw new InvalidDataException("The worksheet target is missing.");
            return new Uri(new Uri("https://workbook.invalid/xl/workbook.xml"), target).AbsolutePath.TrimStart('/');
        }

        throw new InvalidDataException("The Hmi Tags worksheet relationship is missing.");
    }

    /// <summary>Reads shared cell text.</summary>
    /// <param name="archive">The archive value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static string[] ReadShared(ZipArchive archive)
    {
        if (archive.GetEntry("xl/sharedStrings.xml") is null)
        {
            return [];
        }

        var strings = new List<string>();
        foreach (var item in Load(archive, "xl/sharedStrings.xml").Descendants(Spreadsheet + "si"))
        {
            strings.Add(Text(item));
        }

        return strings.ToArray();
    }

    /// <summary>Combines plain and rich text runs.</summary>
    /// <param name="element">The element value.</param>
    /// <returns>The decoded or validated result.</returns>
    private static string Text(XElement element)
    {
        var builder = new StringBuilder();
        foreach (var text in element.Descendants(Spreadsheet + "t"))
        {
            _ = builder.Append(text.Value);
        }

        return builder.ToString();
    }

    /// <summary>Checks required column headers.</summary>
    /// <param name="row">The row value.</param>
    /// <param name="shared">The shared value.</param>
    /// <returns>The decoded or validated result.</returns>
    /// <exception cref="InvalidDataException">The workbook data is invalid.</exception>
    private static Dictionary<string, string> ReadHeaders(XElement row, string[] shared)
    {
        var headers = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var cell in Cells(row, shared))
        {
            if (!headers.TryAdd(cell.Value, cell.Key))
            {
                throw new InvalidDataException($"Duplicate column header '{cell.Value}'.");
            }
        }

        foreach (var required in new[] { "Name", ConnectionColumn, "PLC tag", "DataType", "Access Method", "Start value", "Length" })
        {
            if (!headers.ContainsKey(required))
            {
                throw new InvalidDataException($"Required WinCC column '{required}' is missing.");
            }
        }

        return headers;
    }
}
