// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using IoT.Driver.TwinCATRx.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace IoT.Driver.TwinCATRx.SourceGenerators.Tests;

/// <summary>Exercises deterministic source-generator inputs through the Roslyn generator driver.</summary>
public class TwinCatReactiveStreamGeneratorTests
{
    /// <summary>An empty input does not produce generated implementation sources.</summary>
    private const int EmptySourceCount = 0;

    /// <summary>One connection input produces one implementation source.</summary>
    private const int ConnectionSourceCount = 1;

    /// <summary>Verifies marker attributes are owned by the runtime packages rather than generator output.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Empty_Input_Does_Not_Emit_Runtime_Attribute_SurfacesAsync()
    {
        var result = RunGenerator(string.Empty);

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(result.GeneratedSources.Length).IsEqualTo(EmptySourceCount);
    }

    /// <summary>Verifies invalid stream and connection values are ignored without generator diagnostics.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Invalid_Attribute_Values_Are_Ignored_Without_DiagnosticsAsync()
    {
        const string source = """
            using IoT.Driver.TwinCATRx;

            [TwinCatReactiveStream("", typeof(int))]
            internal partial class EmptyStream;

            [TwinCatPlcConnection("address", 851)]
            internal partial class EmptyConnection
            {
                [DirectNotification("")]
                public int InvalidDirect { get; }

                [StructuredNotification("")]
                public int InvalidStructured { get; }

                [WriteOnly("")]
                public int InvalidWrite { get; }
            }
            """;

        var result = RunGenerator(source);

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(result.GeneratedSources.Length).IsEqualTo(ConnectionSourceCount);
        var generated = GetGeneratedSource(result, "TwinCatPlcConnection");
        await TUnitAssert.That(generated).Contains("internal partial class EmptyConnection");
        await TUnitAssert.That(generated).DoesNotContain("InvalidDirectObservable");
        await TUnitAssert.That(generated).DoesNotContain("InvalidStructuredObservable");
        await TUnitAssert.That(generated).DoesNotContain("WriteInvalidWrite");
    }

    /// <summary>Verifies lean legacy streams sanitize identifiers, honor explicit names, and escape literals.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Lean_Legacy_Stream_Emits_Sanitized_And_Escaped_BindingsAsync()
    {
        const string source = """
            using IoT.Driver.TwinCATRx;

            namespace Generator.Samples;

            [TwinCatReactiveStream("!!!", typeof(string))]
            [TwinCatReactiveStream("42 speed", typeof(int))]
            [TwinCatReactiveStream(
                "MAIN.Path\\Segment\"Quoted",
                typeof(double),
                Id = "id\\part\"quoted",
                PropertyName = "MotorSpeed",
                ObservableName = "MotorChanges")]
            public partial class LeanStreams;
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "Lean.TwinCatReactiveStream");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(generated).Contains("namespace Generator.Samples;");
        await TUnitAssert.That(generated).Contains("public string? Value");
        await TUnitAssert.That(generated).Contains("public int? Value42speed");
        await TUnitAssert.That(generated).Contains("public double? MotorSpeed");
        await TUnitAssert.That(generated).Contains("MotorChanges => _motorSpeedSubject;");
        await TUnitAssert.That(generated).Contains("MAIN.Path\\\\Segment\\\"Quoted");
        await TUnitAssert.That(generated).Contains("id\\\\part\\\"quoted");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.TwinCATRx.IRxTcAdsClient");
    }

    /// <summary>Verifies Reactive legacy bindings use the System.Reactive-compatible API aliases.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Reactive_Legacy_Stream_Uses_Reactive_Api_SurfaceAsync()
    {
        const string source = """
            [IoT.Driver.TwinCATRx.Reactive.TwinCatReactiveStream(".Reactive", typeof(long), Id = "reactive")]
            internal partial class ReactiveStreams;
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "Reactive.TwinCatReactiveStream");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(generated).DoesNotContain("namespace ");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.TwinCATRx.Reactive.IRxTcAdsClient");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.TwinCATRx.Reactive.ObservableBridgeExtensions");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.TwinCATRx.Reactive.TwinCatRxExtensions");
        await TUnitAssert.That(generated).Contains(
            "Observe<long>(client, \".Reactive\", \"reactive\", static value =>");
    }

    /// <summary>Verifies lean PLC connections emit direct, structured, write-only, and settings branches.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Lean_Connection_Emits_All_Property_VariantsAsync()
    {
        const string source = """
            using IoT.Driver.TwinCATRx;
            namespace Generator.Samples;

            [TwinCatPlcConnection("1.2.3.4.5.6", 851, SettingsId = "Line\"One")]
            public partial class LeanConnection
            {
                [DirectNotification(
                    ".Direct",
                    CycleTime = 25,
                    ArraySize = 3,
                    Id = "direct-id",
                    ObservableName = "DirectChanges",
                    CanWrite = false)]
                public int Direct { get; }
                [StructuredNotification(
                    ".Root",
                    "Nested.Value",
                    CycleTime = 50,
                    WriteAddress = ".Override",
                    Id = "structured-id")]
                public int Structured { get; }
                [StructuredNotification(".Root", MemberAddress = "Nested.Other")]
                public int StructuredNamed { get; }

                [WriteOnly(".Root.Nested.Command", ArraySize = 2, Id = "write-id")]
                public int Command { get; }

                [WriteOnly(".Separate")]
                public int Separate { get; }

                [DirectNotification(".Static")]
                public static int StaticValue { get; }
            }
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "Lean.TwinCatPlcConnection");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(generated).Contains("using CP.Collections;");
        await TUnitAssert.That(generated).Contains("using IoT.Driver.TwinCATRx.Core;");
        await TUnitAssert.That(generated).Contains("AdsAddress = \"1.2.3.4.5.6\"");
        await TUnitAssert.That(generated).Contains("Port = 851");
        await TUnitAssert.That(generated).Contains("SettingsId = \"Line\\\"One\"");
        await TUnitAssert.That(generated).Contains("TwinCatRxCoreExtensions.AddNotification");
        await TUnitAssert.That(generated).Contains("settings, \".Direct\", cycleTime: 25, arraySize: 3");
        await TUnitAssert.That(generated).Contains("settings, \".Root\", cycleTime: 50, arraySize: -1");
        await TUnitAssert.That(generated).Contains("TwinCatRxCoreExtensions.AddWriteVariable");
        await TUnitAssert.That(generated).Contains("settings, \".Root.Nested.Command\", arraySize: 2");
        await TUnitAssert.That(generated).Contains("DirectChanges => _directSubject;");
        await AssertStructuredObserveConverterAsync(generated);
        await TUnitAssert.That(generated).Contains("WriteCommand(int value)");
        await TUnitAssert.That(generated).Contains("AddTwinCatRxStructuredWrite");
        await TUnitAssert.That(generated).Contains("TryWriteTwinCatRxStructure");
        await AssertLogicalTagContractAsync(generated);
        await AssertUnsupportedGeneratedMembersAreAbsentAsync(generated);
    }

    /// <summary>Verifies duplicate addresses are registered once and write-only properties do not create notifications.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Connection_Uses_Unique_Registrations_And_WriteOnly_FallbacksAsync()
    {
        const string source = """
            using IoT.Driver.TwinCATRx;

            [TwinCatPlcConnection("duplicate-address", 854)]
            internal partial class RegistrationConnection
            {
                [DirectNotification(".Signal", CycleTime = 10, ArraySize = 4)]
                public int First { get; }

                [DirectNotification(".signal", CycleTime = 20)]
                public int Duplicate { get; }

                [WriteOnly(".Command", ArraySize = 2)]
                public int Command { get; }
            }
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "RegistrationConnection.Lean.TwinCatPlcConnection");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(CountOccurrences(generated, "AddNotification(settings, \".Signal\"")).IsEqualTo(1);
        await TUnitAssert.That(generated).DoesNotContain("AddNotification(settings, \".signal\"");
        await TUnitAssert.That(CountOccurrences(generated, "AddWriteVariable(settings, \".Command\"")).IsEqualTo(1);
        await TUnitAssert.That(generated).Contains("client.Read(\".Signal\", arrayLength: 4);");
        await TUnitAssert.That(generated).Contains("ReadDuplicateAsync");
        await TUnitAssert.That(generated).Contains("public void WriteCommand(int value)");
        await TUnitAssert.That(generated).Contains("AccessMode = global::IoT.Driver.Core.LogicalTagAccessMode.Write");
    }

    /// <summary>Verifies generated logical tags preserve explicit write addresses and access modes.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Connection_Emits_Write_Address_Metadata_And_ReadWrite_AccessAsync()
    {
        const string source = """
            using IoT.Driver.TwinCATRx;

            [TwinCatPlcConnection("metadata-address", 855)]
            internal partial class MetadataConnection
            {
                [DirectNotification(".ReadWrite", WriteAddress = ".WriteTarget")]
                public int ReadWrite { get; }

                [DirectNotification(".ReadOnly", CanWrite = false)]
                public int ReadOnly { get; }

                [StructuredNotification(".Structure", "Member")]
                public int Member { get; }

                [StructuredNotification(".NoMember")]
                public int NoMember { get; }
            }
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "MetadataConnection.Lean.TwinCatPlcConnection");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(generated).Contains("[\"WriteAddress\"] = \".WriteTarget\"");
        await TUnitAssert.That(generated).Contains(
            "AccessMode = global::IoT.Driver.Core.LogicalTagAccessMode.ReadWrite");
        await TUnitAssert.That(generated).Contains(
            "AccessMode = global::IoT.Driver.Core.LogicalTagAccessMode.Read");
        await TUnitAssert.That(generated).Contains("ReadWriteAsync");
        await TUnitAssert.That(generated).Contains("WriteReadWriteAsync");
        await TUnitAssert.That(generated).Contains("[\"StructureRoot\"] = \".Structure\"");
        await TUnitAssert.That(generated).Contains("[\"MemberAddress\"] = \"Member\"");
        await TUnitAssert.That(generated).Contains("Observe<int>(client, \".NoMember\"");
    }

    /// <summary>Verifies a write-only connection does not emit notification registration scaffolding.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task WriteOnly_Connection_Emits_No_Notification_RegistrationsAsync()
    {
        const string source = """
            using IoT.Driver.TwinCATRx;

            [TwinCatPlcConnection("write-only-address", 856)]
            internal partial class WriteOnlyConnection
            {
                [WriteOnly(".Command")]
                public bool Command { get; }
            }
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "WriteOnlyConnection.Lean.TwinCatPlcConnection");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(generated).DoesNotContain("AddNotification(settings");
        await TUnitAssert.That(generated).Contains("AddWriteVariable(settings, \".Command\", arraySize: -1)");
        await TUnitAssert.That(generated).Contains("public void WriteCommand(bool value)");
    }

    /// <summary>Verifies Reactive PLC connections consistently select Reactive aliases and generated members.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Reactive_Connection_Uses_Reactive_Api_SurfaceAsync()
    {
        const string source = """
            namespace Generator.ReactiveSamples
            {
                [IoT.Driver.TwinCATRx.Reactive.TwinCatPlcConnection("reactive-address", 852)]
                internal partial class ReactiveConnection
                {
                    [IoT.Driver.TwinCATRx.Reactive.DirectNotification(".Value", WriteAddress = ".WriteValue")]
                    public int Value { get; }

                    [IoT.Driver.TwinCATRx.Reactive.StructuredNotification(".Structure", "Nested.Value")]
                    public int NestedValue { get; }

                    [IoT.Driver.TwinCATRx.Reactive.WriteOnly(".Only")]
                    public string Only { get; }
                }
            }
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "Reactive.TwinCatPlcConnection");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(generated).Contains("using CP.Collections.Reactive;");
        await TUnitAssert.That(generated).Contains("using IoT.Driver.TwinCATRx.Core.Reactive;");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.TwinCATRx.Reactive.IRxTcAdsClient");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.TwinCATRx.Reactive.RxTcAdsClient");
        await TUnitAssert.That(generated).Contains("AdsAddress = \"reactive-address\"");
        await TUnitAssert.That(generated).Contains("Port = 852");
        await TUnitAssert.That(generated).Contains("SettingsId = \"ReactiveConnection\"");
        await TUnitAssert.That(generated).Contains("WriteValue(int value)");
        await TUnitAssert.That(generated).Contains("WriteOnly(string value)");
        await TUnitAssert.That(generated).Contains("ReadValue()");
        await TUnitAssert.That(generated).DoesNotContain("ReadNestedValue()");
        await TUnitAssert.That(generated).DoesNotContain("ReadOnly()");
    }

    /// <summary>Verifies edge-case names and addresses traverse deterministic fallback branches.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task Edge_Case_Names_And_Addresses_Use_FallbacksAsync()
    {
        const string source = """
            using IoT.Driver.TwinCATRx;

            [TwinCatReactiveStream(".BlankName", typeof(int), PropertyName = "", ObservableName = "")]
            internal partial class BlankNameStream;

            [TwinCatPlcConnection("edge", 853)]
            internal partial class EdgeConnection
            {
                [DirectNotification(".Direct", WriteAddress = " ", Id = "direct")]
                public int Direct { get; }

                [StructuredNotification(".Root.", "Member")]
                public int RootMember { get; }

                [StructuredNotification(".Other", ".Member")]
                public int OtherMember { get; }

                [WriteOnly(".Root.Child")]
                public int RootCommand { get; }

                public int Plain { get; }
            }

            internal partial class Container
            {
                [TwinCatReactiveStream(".Nested", typeof(byte))]
                private partial class NestedStream;
            }
            """;

        var result = RunGenerator(source);
        var generated = GetGeneratedSource(result, "EdgeConnection.Lean.TwinCatPlcConnection");

        await TUnitAssert.That(result.Diagnostics.Length).IsEqualTo(0);
        await TUnitAssert.That(generated).Contains("client.Write(\".Direct\", typedValue, id: \"direct\")");
        await TUnitAssert.That(generated)
            .Contains("AddTwinCatRxStructuredWrite(structuredWrites, \".Root.\", \"Member\", \".Root.Member\"");
        await TUnitAssert.That(generated)
            .Contains("AddTwinCatRxStructuredWrite(structuredWrites, \".Other\", \".Member\", \".Other.Member\"");
        await TUnitAssert.That(generated)
            .Contains("AddTwinCatRxStructuredWrite(structuredWrites, \".Root.\", \"Child\", \".Root.Child\"");
        await TUnitAssert.That(generated).DoesNotContain("PlainObservable");
        await TUnitAssert.That(GetGeneratedSource(result, "NestedStream.Lean.TwinCatReactiveStream"))
            .Contains("internal partial class NestedStream");
    }

    /// <summary>Runs the incremental generator against one deterministic source document.</summary>
    /// <param name="source">The source document.</param>
    /// <returns>The single generator result.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>!diagnostics.IsEmpty</c>.</exception>
    private static GeneratorRunResult RunGenerator(string source)
    {
        var parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
        var syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions);
        var compilation = CSharpCompilation.Create(
            "GeneratorTests",
            [syntaxTree],
            GetPlatformReferences(),
            new(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new TwinCatReactiveStreamGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out var diagnostics);
        var runResult = driver.GetRunResult();
        if (!diagnostics.IsEmpty)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, diagnostics));
        }

        return runResult.Results[0];
    }

    /// <summary>Verifies generated structured observations convert HashTableRx values explicitly.</summary>
    /// <param name="generated">The generated source to inspect.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertStructuredObserveConverterAsync(string generated)
    {
        const string expected = "TwinCatRxHashTableExtensions.Observe<int>(structure0, \"Nested.Value\", "
            + "static value => value is int typedValue ? typedValue : throw new InvalidCastException("
            + "\"Nested.Value produced an incompatible value.\"))";
        await TUnitAssert.That(generated).Contains(expected);
    }

    /// <summary>Verifies generated logical-tag members use the current core contract.</summary>
    /// <param name="generated">The generated source to inspect.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertLogicalTagContractAsync(string generated)
    {
        await TUnitAssert.That(generated).Contains("new global::IoT.Driver.Core.LogicalTagOptions");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.Core.LogicalTagMixins.ReadAsync<int>");
        await TUnitAssert.That(generated).Contains("global::IoT.Driver.Core.LogicalTagMixins.WriteAsync<int>");
        await TUnitAssert.That(generated).DoesNotContain("LogicalTagContractHelpers");
    }

    /// <summary>Verifies ignored and read-only inputs do not create unsupported generated members.</summary>
    /// <param name="generated">The generated source to inspect.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertUnsupportedGeneratedMembersAreAbsentAsync(string generated)
    {
        await TUnitAssert.That(generated).DoesNotContain("StaticValueObservable");
        await TUnitAssert.That(generated).DoesNotContain("WriteDirect(global::System.Int32 value)");
    }

    /// <summary>Gets the current runtime reference assemblies for an in-memory compilation.</summary>
    /// <returns>The metadata references.</returns>
    /// <exception cref="InvalidOperationException">Thrown when <c>(string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")</c> is <see langword="null"/>.</exception>
    private static ImmutableArray<MetadataReference> GetPlatformReferences()
    {
        var trustedAssemblies = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")
            ?? throw new InvalidOperationException("Trusted platform assemblies are unavailable.");
        var references = ImmutableArray.CreateBuilder<MetadataReference>();
        foreach (var path in trustedAssemblies.Split(Path.PathSeparator))
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        references.Add(MetadataReference.CreateFromFile(
            typeof(TwinCatReactiveStreamAttribute).Assembly.Location));
        references.Add(MetadataReference.CreateFromFile(
            typeof(global::IoT.Driver.TwinCATRx.Reactive.TwinCatReactiveStreamAttribute).Assembly.Location));

        return references.ToImmutable();
    }

    /// <summary>Gets the first generated source whose hint name contains a suffix.</summary>
    /// <param name="result">The generator result.</param>
    /// <param name="hintNamePart">The source hint-name fragment.</param>
    /// <returns>The generated source text.</returns>
    /// <exception cref="InvalidOperationException">No generated source matches the requested hint name.</exception>
    private static string GetGeneratedSource(in GeneratorRunResult result, string hintNamePart)
    {
        foreach (var source in result.GeneratedSources)
        {
            if (source.HintName.Contains(hintNamePart, StringComparison.Ordinal))
            {
                return source.SourceText.ToString();
            }
        }

        throw new InvalidOperationException($"Generated source containing '{hintNamePart}' was not found.");
    }

    /// <summary>Counts non-overlapping occurrences of a generated source fragment.</summary>
    /// <param name="source">The generated source.</param>
    /// <param name="fragment">The fragment to count.</param>
    /// <returns>The number of occurrences.</returns>
    private static int CountOccurrences(string source, string fragment)
    {
        var count = 0;
        for (var index = source.IndexOf(fragment, 0, StringComparison.Ordinal);
             index >= 0;
             index = source.IndexOf(fragment, index + fragment.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
