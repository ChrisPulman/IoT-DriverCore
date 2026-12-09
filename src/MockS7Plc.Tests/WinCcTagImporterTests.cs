// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Compression;
using System.Xml.Linq;
using IoT.Driver.S7PlcRx.Simulator.Import;

namespace IoT.Driver.MockS7Plc.Tests;

/// <summary>Exercises imports from a minimal WinCC workbook.</summary>
[System.Diagnostics.DebuggerDisplay("WinCC importer tests")]
public sealed class WinCcTagImporterTests
{
    /// <summary>Verifies mixed Siemens and OPC UA rows preserve native ADS paths and equivalent scalar types.</summary>
    /// <param name="exportedType">The OPC UA scalar name.</param>
    /// <param name="expectedType">The equivalent simulator scalar name.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("Boolean", "Bool")]
    [Arguments("Float", "Real")]
    [Arguments("Double", "LReal")]
    [Arguments("Int16", "Int")]
    [Arguments("UInt16", "UInt")]
    [Arguments("Int32", "DInt")]
    public async Task Read_MixedWorkbook_PreservesAdsSymbols(string exportedType, string expectedType)
    {
        const string symbol = "GlobalVariables.Rig.Actuator.Position";
        const int expectedTagCount = 2;
        await using var workbook = CreateAdsWorkbook(symbol, exportedType);
        var result = WinCcTagImporter.Read(workbook);
        await Assert.That(result.Tags.Length).IsEqualTo(expectedTagCount);
        await Assert.That(result.DuplicateCount).IsEqualTo(1);
        await Assert.That(result.Issues.Length).IsEqualTo(0);
        await Assert.That(result.Tags[0].Path).IsEqualTo(symbol);
        await Assert.That(result.Tags[0].AdsSymbol).IsEqualTo(symbol);
        await Assert.That(result.Tags[0].DataType).IsEqualTo(expectedType);
        await Assert.That(result.Tags[1].Path).IsEqualTo("Machine.Count");
        await Assert.That(result.Tags[1].AdsSymbol).IsNull();
    }

    /// <summary>Verifies unsupported ADS syntax receives a safe simulator path while retaining the exact ADS address.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_AdsMultidimensionalSymbol_PreservesExactSymbol()
    {
        const string symbol = "MAIN.Values[1,2]";
        await using var workbook = CreateAdsWorkbook(symbol, "Float");
        var result = WinCcTagImporter.Read(workbook);
        await Assert.That(result.Issues.Length).IsEqualTo(0);
        await Assert.That(result.Tags[0].AdsSymbol).IsEqualTo(symbol);
        await Assert.That(result.Tags[0].Path).IsEqualTo("MAIN.\"Values[1,2]\"");
        await Assert.That(WinCcTagImporter.GetPathKey(result.Tags[0].Path).Length).IsGreaterThan(0);
    }

    /// <summary>Verifies relationship resolution, PLC paths, duplicates, HMI-only rows, and declared values.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_WinCcWorkbook_ImportsUniquePlcTags()
    {
        const int expectedTagCount = 2;
        const int declaredStringLength = 32;
        await using var workbook = CreateWorkbook();
        var result = WinCcTagImporter.Read(workbook);

        await Assert.That(result.Tags.Length).IsEqualTo(expectedTagCount);
        await Assert.That(result.HmiOnlyCount).IsEqualTo(1);
        await Assert.That(result.DuplicateCount).IsEqualTo(1);
        await Assert.That(result.Issues.Length).IsEqualTo(0);
        await Assert.That(result.Tags[0].Path).IsEqualTo("Machine.Message");
        await Assert.That(result.Tags[0].DataType).IsEqualTo("String");
        await Assert.That(result.Tags[0].Value).IsEqualTo("Ready");
        await Assert.That(result.Tags[0].StringLength).IsEqualTo(declaredStringLength);
        await Assert.That(result.Tags[1].Path).IsEqualTo("Machine.Count");
        await Assert.That(result.Tags[1].DataType).IsEqualTo("DInt");
        await Assert.That(result.Tags[1].Value).IsEqualTo("42");
        await Assert.That(workbook.CanRead).IsTrue();
    }

    /// <summary>Creates a synthetic workbook containing both supported source formats.</summary>
    /// <param name="symbol">The exact ADS symbol.</param>
    /// <param name="type">The exported OPC UA scalar type.</param>
    /// <returns>The readable workbook stream.</returns>
    private static MemoryStream CreateAdsWorkbook(string symbol, string type)
    {
        var stream = CreateWorkbook();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Update, leaveOpen: true))
        {
            const string part = "xl/worksheets/exported-tags.xml";
            var entry = archive.GetEntry(part)!;
            XDocument document;
            using (var input = entry.Open())
            {
                document = XDocument.Load(input);
            }

            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var rows = new List<XElement>(document.Descendants(ns + "row"));
            rows[0].Add(CreateInlineCell(ns, "H1", "Address"));
            const int firstAdsRow = 1;
            const int lastAdsRow = 2;
            for (var rowIndex = firstAdsRow; rowIndex <= lastAdsRow; rowIndex++)
            {
                var row = rows[rowIndex];
                var number = (string)row.Attribute("r")!;
                foreach (var cell in row.Elements(ns + "c"))
                {
                    var column = ((string)cell.Attribute("r")!)[0];
                    var value = column switch
                    {
                        'C' or 'F' => "<No Value>",
                        'D' => type,
                        'E' => "Absolute access",
                        _ => null,
                    };
                    if (value is null)
                    {
                        continue;
                    }

                    cell.SetAttributeValue("t", "inlineStr");
                    cell.ReplaceNodes(new XElement(ns + "is", new XElement(ns + "t", value)));
                }

                row.Add(CreateInlineCell(ns, $"H{number}", $"ns=urn:BeckhoffAutomation:Ua:PLC1;s={symbol}"));
            }

            entry.Delete();
            WritePart(archive, part, document.ToString());
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>Creates an inline-text spreadsheet cell.</summary>
    /// <param name="ns">The spreadsheet namespace.</param>
    /// <param name="coordinate">The cell coordinate.</param>
    /// <param name="value">The cell text.</param>
    /// <returns>The encoded cell.</returns>
    private static XElement CreateInlineCell(XNamespace ns, string coordinate, string value) =>
        new(ns + "c", new XAttribute("r", coordinate), new XAttribute("t", "inlineStr"), new XElement(ns + "is", new XElement(ns + "t", value)));

    /// <summary>Creates a small archive with a relationship pointing to a nondefault worksheet path.</summary>
    /// <returns>The readable workbook stream.</returns>
    private static MemoryStream CreateWorkbook()
    {
        var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            WritePart(archive, "xl/workbook.xml", """
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                  <sheets><sheet name="Hmi Tags" sheetId="1" r:id="rId7" /></sheets>
                </workbook>
                """);
            WritePart(archive, "xl/_rels/workbook.xml.rels", """
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                  <Relationship Id="rId7" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/exported-tags.xml" />
                </Relationships>
                """);
            WritePart(archive, "xl/worksheets/exported-tags.xml", """
                <worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>
                  <row r="1"><c r="A1" t="inlineStr"><is><t>Name</t></is></c>
                    <c r="B1" t="inlineStr"><is><t>Connection</t></is></c>
                    <c r="C1" t="inlineStr"><is><t>PLC tag</t></is></c>
                    <c r="D1" t="inlineStr"><is><t>DataType</t></is></c>
                    <c r="E1" t="inlineStr"><is><t>Access Method</t></is></c>
                    <c r="F1" t="inlineStr"><is><t>Start value</t></is></c>
                    <c r="G1" t="inlineStr"><is><t>Length</t></is></c></row>
                  <row r="2"><c r="A2" t="inlineStr"><is><t>DisplayAlias</t></is></c>
                    <c r="B2" t="inlineStr"><is><t>PLC_1</t></is></c>
                    <c r="C2" t="inlineStr"><is><t>Machine.Message</t></is></c>
                    <c r="D2" t="inlineStr"><is><t>String</t></is></c>
                    <c r="E2" t="inlineStr"><is><t>Symbolic access</t></is></c>
                    <c r="F2" t="inlineStr"><is><t>Ready</t></is></c>
                    <c r="G2"><v>32</v></c></row>
                  <row r="3"><c r="A3" t="inlineStr"><is><t>DisplayAlias</t></is></c>
                    <c r="B3" t="inlineStr"><is><t>PLC_1</t></is></c>
                    <c r="C3" t="inlineStr"><is><t>Machine.Message</t></is></c>
                    <c r="D3" t="inlineStr"><is><t>String</t></is></c>
                    <c r="E3" t="inlineStr"><is><t>Symbolic access</t></is></c>
                    <c r="F3" t="inlineStr"><is><t>Ready</t></is></c>
                    <c r="G3"><v>32</v></c></row>
                  <row r="4"><c r="A4" t="inlineStr"><is><t>LocalOnly</t></is></c>
                    <c r="B4" t="inlineStr"><is><t>&lt;No Value&gt;</t></is></c></row>
                  <row r="5"><c r="A5" t="inlineStr"><is><t>CounterAlias</t></is></c>
                    <c r="B5" t="inlineStr"><is><t>PLC_1</t></is></c>
                    <c r="C5" t="inlineStr"><is><t>Machine.Count</t></is></c>
                    <c r="D5" t="inlineStr"><is><t>DInt</t></is></c>
                    <c r="E5" t="inlineStr"><is><t>Symbolic access</t></is></c>
                    <c r="F5"><v>42</v></c></row>
                </sheetData></worksheet>
                """);
        }

        stream.Position = 0;
        return stream;
    }

    /// <summary>Writes an XML part to the workbook archive.</summary>
    /// <param name="archive">The archive to populate.</param>
    /// <param name="name">The ZIP entry name.</param>
    /// <param name="content">The part XML.</param>
    private static void WritePart(ZipArchive archive, string name, string content)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open());
        writer.Write(content);
    }
}
