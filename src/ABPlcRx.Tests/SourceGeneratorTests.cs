// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.CompilerServices;
using IoT.Driver.ABPlcRx.SourceGeneration;
using IoT.Driver.ABPlcRx.SourceGenerators;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Async;
using ReactiveUI.Primitives.Disposables;
using TUnit.Assertions;
using TUnit.Core;
using ReactiveAsyncContext = ReactiveUI.Primitives.Async.Reactive.AsyncContext;
using ReactiveIABPlcRx = IoT.Driver.ABPlcRx.Reactive.IABPlcRx;
using ReactiveLinqExtensions = ReactiveUI.Primitives.Reactive.LinqExtensions;
using ReactivePlcModelAttribute = IoT.Driver.ABPlcRx.Reactive.SourceGeneration.PlcModelAttribute;

namespace IoT.Driver.ABPlcRx.Tests;

/// <summary>Tests the PLC model source generator.</summary>
public sealed class SourceGeneratorTests
{
    /// <summary>Search pattern for managed assembly references.</summary>
    private const string DynamicLibraryPattern = "*.dll";

    /// <summary>Runs the source generator for a source snippet.</summary>
    /// <param name="source">The source text.</param>
    /// <param name="reactive">True to reference the reactive runtime surface.</param>
    /// <returns>The generator run result.</returns>
    internal static GeneratorRun RunGenerator(string source, bool reactive = false)
    {
        var compilation = CreateCompilation(source, reactive);
        var generator = new PlcModelGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [generator.AsSourceGenerator()],
            parseOptions: new(LanguageVersion.Preview));
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var diagnostics);

        return new(driver, outputCompilation, diagnostics);
    }

    /// <summary>Verifies generated models expose properties and observable streams.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorCreatesPropertiesAndObservableStreamsAsync()
    {
        const string source = """
            using IoT.Driver.ABPlcRx.SourceGeneration;

            namespace GeneratedSample;

            [PlcModel]
            [PlcTag(typeof(int), "Counter", "MyDINT")]
            [PlcTag(typeof(bool), "LightOn", "B3:3", Bit = 0)]
            [PlcTag(typeof(bool), "Ready", "MachineReady")]
            public partial class MachineTags
            {
            }
            """;

        var run = RunGenerator(source);
        await AssertNoErrorsAsync(run);
        var generatedSource = await GetGeneratedSourceAsync(run);

        await Assert.That(generatedSource).Contains("CounterObservable");
        await Assert.That(generatedSource).Contains("LightOnObservable");
        await Assert.That(generatedSource).Contains("LightOnObservableAsync");
        await Assert.That(generatedSource).Contains("ReadyObservable");
        await Assert.That(generatedSource).Contains("ReadyObservableAsync");
        await Assert.That(generatedSource).Contains("ReadCounterAsync");
        await Assert.That(generatedSource).Contains("WriteCounterAsync");
        await Assert.That(generatedSource).Contains("global::IoT.Driver.Core.ILogicalTagClient TagClient");
        await Assert.That(generatedSource).Contains("global::IoT.Driver.Core.LogicalTagMixins.ReadAsync");
        await Assert.That(generatedSource).Contains("global::IoT.Driver.Core.LogicalTagMixins.WriteAsync");
        await Assert.That(generatedSource).Contains("global::ReactiveUI.Primitives.Disposables.MultipleDisposable");
        await Assert.That(generatedSource).Contains("global::ReactiveUI.Primitives.Async.IObservableAsync<bool>");
        await Assert.That(generatedSource)
            .Contains("global::IoT.Driver.ABPlcRx.ObservableAsyncBridgeExtensions.ToAsyncObservable");
        await Assert.That(generatedSource)
            .Contains(
                "controller.AddUpdateTagItem<short>(@\"LightOn\", @\"B3:3\", @\"Default\", default(short))");
        await Assert.That(generatedSource)
            .Contains(
                "controller.AddUpdateTagItem<bool>(@\"Ready\", @\"MachineReady\", @\"Default\", default(bool))");
        await Assert.That(generatedSource).Contains("controller.Observe<bool>(@\"Ready\", default(bool), -1)");
    }

    /// <summary>Verifies generated models bind to the reactive package namespace.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorCreatesReactiveNamespaceModelsAsync()
    {
        const string source = """
            using IoT.Driver.ABPlcRx.Reactive.SourceGeneration;

            namespace GeneratedReactiveSample;

            [PlcModel]
            [PlcTag(typeof(int), "Counter", "MyDINT")]
            public partial class ReactiveMachineTags
            {
            }
            """;

        var run = RunGenerator(source, reactive: true);
        await AssertNoErrorsAsync(run);
        var generatedSource = await GetGeneratedSourceAsync(run);

        await Assert.That(generatedSource).Contains("using ReactiveUI.Primitives.Reactive;");
        await Assert.That(generatedSource).Contains("global::IoT.Driver.ABPlcRx.Reactive.IABPlcRx");
        await Assert.That(generatedSource)
            .Contains("global::IoT.Driver.ABPlcRx.Reactive.ObservableAsyncBridgeExtensions.ToAsyncObservable");
        await Assert.That(generatedSource)
            .Contains(
                "controller.AddUpdateTagItem<int>(@\"Counter\", @\"MyDINT\", @\"Default\", default(int))");
    }

    /// <summary>Verifies non-partial PLC models produce the expected diagnostic.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorReportsDiagnosticForNonPartialModelsAsync()
    {
        const string source = """
            using IoT.Driver.ABPlcRx.SourceGeneration;

            namespace GeneratedSample;

            [PlcModel]
            [PlcTag(typeof(int), "Counter", "MyDINT")]
            public class MachineTags
            {
            }
            """;

        var run = RunGenerator(source);
        var diagnostic = run.Diagnostics.Single(static diagnostic => diagnostic.Id == "ABPLCRXSG001");

        await Assert.That(diagnostic.Severity).IsEqualTo(DiagnosticSeverity.Error);
        await Assert.That(diagnostic.GetMessage()).Contains("MachineTags");
        await Assert.That(run.Driver.GetRunResult().GeneratedTrees.Length).IsEqualTo(0);
    }

    /// <summary>Verifies a model marker without tags does not emit source.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorSkipsModelsWithoutTagsAsync()
    {
        const string source = """
            using IoT.Driver.ABPlcRx.SourceGeneration;

            namespace GeneratedSample;

            [PlcModel]
            public partial class EmptyTags
            {
            }
            """;

        var run = RunGenerator(source);

        await AssertNoErrorsAsync(run);
        await Assert.That(run.Driver.GetRunResult().GeneratedTrees.Length).IsEqualTo(0);
    }

    /// <summary>Verifies unrelated attributed types are ignored.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorIgnoresUnrelatedAttributesAsync()
    {
        const string source = """
            namespace GeneratedSample;

            [System.AttributeUsage(System.AttributeTargets.Class)]
            public sealed class OtherAttribute : System.Attribute
            {
            }

            [Other]
            public partial class IgnoredTags
            {
            }
            """;

        var run = RunGenerator(source);

        await AssertNoErrorsAsync(run);
        await Assert.That(run.Driver.GetRunResult().GeneratedTrees.Length).IsEqualTo(0);
    }

    /// <summary>Verifies invalid ABPlcRx tag attributes are ignored without source output.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorIgnoresInvalidTagAttributesAsync()
    {
        const string source = """
            using IoT.Driver.ABPlcRx.SourceGeneration;

            namespace GeneratedSample;

            [PlcModel]
            [PlcTag(typeof(int), "", "N7:0")]
            public partial class InvalidClassTags
            {
                [PlcTag("")]
                public int InvalidProperty { get; private set; }
            }
            """;

        var run = RunGenerator(source);

        await AssertNoErrorsAsync(run);
        await Assert.That(run.Driver.GetRunResult().GeneratedTrees.Length).IsEqualTo(0);
    }

    /// <summary>Verifies attributes with matching names but unsupported namespaces are ignored.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorIgnoresUnsupportedAttributeNamespacesAsync()
    {
        const string source = """
            namespace Other
            {
                [System.AttributeUsage(System.AttributeTargets.Class)]
                public sealed class PlcModelAttribute : System.Attribute
                {
                }
            }

            namespace External.SourceGeneration
            {
                [System.AttributeUsage(System.AttributeTargets.Class)]
                public sealed class PlcModelAttribute : System.Attribute
                {
                }
            }

            namespace GeneratedSample
            {
                [Other.PlcModel]
                [External.SourceGeneration.PlcModel]
                public partial class IgnoredTags
                {
                }
            }
            """;

        var run = RunGenerator(source);

        await AssertNoErrorsAsync(run);
        await Assert.That(run.Driver.GetRunResult().GeneratedTrees.Length).IsEqualTo(0);
    }

    /// <summary>Verifies property tags, custom settings, and identifier sanitization are emitted correctly.</summary>
    /// <returns><see cref="Task"/> representing the test.</returns>
    [Test]
    internal async Task PlcModelGeneratorEmitsPropertyTagsAndCustomSettingsAsync()
    {
        const string source = """
            using IoT.Driver.ABPlcRx.SourceGeneration;

            namespace GeneratedSample;

            [PlcModel]
            [PlcTag(typeof(int), "1 Bad-Name", "Quoted\"Tag", Variable = "PLC Counter", Group = "Fast")]
            public partial class MachineTags
            {
                [PlcTag("ExistingTag", Variable = "External Counter", Group = "Slow", RegisterTag = false)]
                public int? ExternalCounter { get; private set; }
            }
            """;

        var run = RunGenerator(source);
        await AssertNoErrorsAsync(run);
        var generatedSource = await GetGeneratedSourceAsync(run);

        await Assert.That(generatedSource).Contains("public int _1_Bad_Name");
        await Assert.That(generatedSource)
            .Contains(
                "controller.AddUpdateTagItem<int>(@\"PLC Counter\", @\"Quoted\"\"Tag\", @\"Fast\", default(int))");
        await Assert.That(generatedSource).DoesNotContain("controller.AddUpdateTagItem<int>(@\"External Counter\"");
        await Assert.That(generatedSource).Contains(
            "controller.Observe<int>(@\"External Counter\", default(int), -1)");
        await Assert.That(generatedSource).Contains("_externalCounterObservable");
    }

    /// <summary>Asserts that a generator run produced no compile or generator errors.</summary>
    /// <param name="run">The generator run.</param>
    /// <returns><see cref="Task"/> representing the assertion.</returns>
    private static async Task AssertNoErrorsAsync(GeneratorRun run)
    {
        var generatorErrors = new List<Diagnostic>();
        foreach (var diagnostic in run.Diagnostics)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                generatorErrors.Add(diagnostic);
            }
        }

        var outputErrors = new List<Diagnostic>();
        foreach (var diagnostic in run.OutputCompilation.GetDiagnostics())
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                outputErrors.Add(diagnostic);
            }
        }

        await Assert.That(string.Join(Environment.NewLine, generatorErrors)).IsEqualTo(string.Empty);
        await Assert.That(string.Join(Environment.NewLine, outputErrors)).IsEqualTo(string.Empty);
    }

    /// <summary>Gets the generated source from a successful run.</summary>
    /// <param name="run">The generator run.</param>
    /// <returns>The generated source.</returns>
    private static async Task<string> GetGeneratedSourceAsync(GeneratorRun run)
    {
        var generatedTree = run.Driver
            .GetRunResult()
            .GeneratedTrees
            .Single(static tree => tree.FilePath.EndsWith(".ABPlcRx.g.cs", StringComparison.Ordinal));

        return (await generatedTree.GetTextAsync()).ToString();
    }

    /// <summary>Creates a compilation for source generator tests.</summary>
    /// <param name="source">The source text.</param>
    /// <param name="reactive">True to add explicit references to the reactive runtime surface.</param>
    /// <returns>The created compilation.</returns>
    private static CSharpCompilation CreateCompilation(string source, bool reactive)
    {
        var references = new List<MetadataReference>(GetFrameworkReferences())
        {
            MetadataReference.CreateFromFile(typeof(PlcModelAttribute).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IABPlcRx).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(RxVoid).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(LinqExtensions).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(MultipleDisposable).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(IObservableAsync<>).Assembly.Location),
        };

        if (reactive)
        {
            references.Add(MetadataReference.CreateFromFile(typeof(ReactivePlcModelAttribute).Assembly.Location));
            references.Add(MetadataReference.CreateFromFile(typeof(ReactiveIABPlcRx).Assembly.Location));
            references.Add(MetadataReference.CreateFromFile(typeof(ReactiveLinqExtensions).Assembly.Location));
            references.Add(MetadataReference.CreateFromFile(typeof(ReactiveAsyncContext).Assembly.Location));
        }

        return CSharpCompilation.Create(
            "GeneratedSample",
            [CSharpSyntaxTree.ParseText(source, new(LanguageVersion.Preview))],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
    }

    /// <summary>Gets trusted platform assembly references for Roslyn compilation.</summary>
    /// <returns>The metadata references.</returns>
    private static List<MetadataReference> GetFrameworkReferences()
    {
        var trustedPlatformAssemblies = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES");
        var frameworkReferences = new List<MetadataReference>();
        if (string.IsNullOrWhiteSpace(trustedPlatformAssemblies))
        {
            frameworkReferences.AddRange(GetNetFrameworkReferences());
        }
        else
        {
            foreach (var assemblyPath in trustedPlatformAssemblies!.Split(Path.PathSeparator))
            {
                if (File.Exists(assemblyPath))
                {
                    frameworkReferences.Add(CreateMetadataReference(assemblyPath));
                }
            }
        }

        frameworkReferences.AddRange(GetOutputAssemblyReferences());
        return frameworkReferences;
    }

    /// <summary>Gets the .NET Framework reference assemblies used by legacy Roslyn generator tests.</summary>
    /// <returns>The available framework metadata references.</returns>
    private static List<MetadataReference> GetNetFrameworkReferences()
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Reference Assemblies",
            "Microsoft",
            "Framework",
            ".NETFramework",
            "v4.8.1");
        if (!Directory.Exists(directory))
        {
            return [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)];
        }

        var frameworkReferences = new List<MetadataReference>();
        AddFrameworkReferences(directory, frameworkReferences);
        var facadeDirectory = Path.Combine(directory, "Facades");
        if (Directory.Exists(facadeDirectory))
        {
            AddFrameworkReferences(facadeDirectory, frameworkReferences);
        }

        return frameworkReferences;
    }

    /// <summary>Creates a metadata reference from an assembly path.</summary>
    /// <param name="path">The assembly path.</param>
    /// <returns>The metadata reference.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static PortableExecutableReference CreateMetadataReference(string path) => MetadataReference.CreateFromFile(path);

    /// <summary>Adds supported framework assembly metadata references from a directory.</summary>
    /// <param name="directory">The directory containing framework assemblies.</param>
    /// <param name="references">The collection to receive metadata references.</param>
    private static void AddFrameworkReferences(string directory, List<MetadataReference> references)
    {
        foreach (var assemblyPath in Directory.EnumerateFiles(directory, DynamicLibraryPattern))
        {
            var fileName = Path.GetFileName(assemblyPath);
            if (fileName is not "System.EnterpriseServices.Wrapper.dll" and not "System.EnterpriseServices.Thunk.dll")
            {
                references.Add(CreateMetadataReference(assemblyPath));
            }
        }
    }

    /// <summary>Gets copied package assemblies from the test output folder.</summary>
    /// <returns>The metadata references.</returns>
    private static List<MetadataReference> GetOutputAssemblyReferences()
    {
        var outputReferences = new List<MetadataReference>();
        foreach (var assemblyPath in Directory.EnumerateFiles(AppContext.BaseDirectory, DynamicLibraryPattern))
        {
            if (File.Exists(assemblyPath) && IsManagedAssembly(assemblyPath))
            {
                outputReferences.Add(CreateMetadataReference(assemblyPath));
            }
        }

        return outputReferences;
    }

    /// <summary>Determines whether a DLL is a managed assembly suitable for a Roslyn metadata reference.</summary>
    /// <param name="path">The DLL path to inspect.</param>
    /// <returns>True when the DLL contains managed metadata; otherwise, false.</returns>
    private static bool IsManagedAssembly(string path)
    {
        try
        {
            return AssemblyName.GetAssemblyName(path) is not null;
        }
        catch (BadImageFormatException)
        {
            return false;
        }
        catch (FileLoadException)
        {
            return false;
        }
    }

    /// <summary>Stores a generator execution result.</summary>
    /// <param name="Driver">The generator driver.</param>
    /// <param name="OutputCompilation">The output compilation.</param>
    /// <param name="Diagnostics">The generator diagnostics.</param>
    internal sealed record GeneratorRun(
        GeneratorDriver Driver,
        Compilation OutputCompilation,
        ImmutableArray<Diagnostic> Diagnostics);
}
