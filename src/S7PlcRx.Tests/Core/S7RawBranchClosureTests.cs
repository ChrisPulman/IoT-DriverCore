// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.Xml.Linq;
using IoT.Driver.Core;
using IoT.Driver.S7PlcRx.Advanced;
using IoT.Driver.S7PlcRx.Binding;
using IoT.Driver.S7PlcRx.Enterprise;
using IoT.Driver.S7PlcRx.Enums;
using IoT.Driver.S7PlcRx.LogicalTags;
using PlcClass = IoT.Driver.S7PlcRx.PlcTypes.Class;
using PlcString = IoT.Driver.S7PlcRx.PlcTypes.String;
using PlcStruct = IoT.Driver.S7PlcRx.PlcTypes.Struct;
using S7TypeConverter = IoT.Driver.S7PlcRx.Core.TypeConverter;
using TUnitAssert = TUnit.Assertions.Assert;

namespace IoT.Driver.S7PlcRx.Tests.Core;

/// <summary>Verifies deterministic S7 behavior and internal pure helpers.</summary>
public sealed class S7RawBranchClosureTests
{
    /// <summary>Defines a method with one parameter.</summary>
    private const int OneParameter = 1;

    /// <summary>Defines a method with two parameters.</summary>
    private const int TwoParameters = 2;

    /// <summary>Defines the fixture tag name.</summary>
    private const string TagName = "Value";

    /// <summary>Defines the fixture tag name with alternative casing.</summary>
    private const string LowercaseTagName = "value";

    /// <summary>Defines the fixture tag address.</summary>
    private const string TagAddress = "DB1.DBD0";

    /// <summary>Defines the fixture tag value.</summary>
    private const int TagValue = 42;

    /// <summary>Defines the representative element count.</summary>
    private const int ElementCount = 3;

    /// <summary>Defines the byte length for three word-sized elements.</summary>
    private const int ThreeWordByteLength = 6;

    /// <summary>Defines the byte length for three double-word-sized elements.</summary>
    private const int ThreeDoubleWordByteLength = 12;

    /// <summary>Defines the byte length for three long-real elements.</summary>
    private const int ThreeLongRealByteLength = 24;

    /// <summary>Defines a parsed XML length.</summary>
    private const int XmlLength = 4;

    /// <summary>Defines a parsed CSV length.</summary>
    private const int CsvLength = 2;

    /// <summary>Defines an array length large enough to use the shared byte pool.</summary>
    private const int PooledIntegerCount = 257;

    /// <summary>Defines the helper fixture variable name.</summary>
    private const string HelperVariable = "Helper";

    /// <summary>Defines a unique documentation-only endpoint for cache branch tests.</summary>
    private const string DocumentationEndpoint = "192.0.2.250";

    /// <summary>Defines a second helper tag name.</summary>
    private const string OtherVariable = "Other";

    /// <summary>Defines Boolean CSV fields without optional metadata.</summary>
    private static readonly string[] CsvBooleanFields = ["A", "B", "BOOL"];

    /// <summary>Defines CSV fields with an invalid length.</summary>
    private static readonly string[] InvalidCsvLengthFields = ["A", "B", "BOOL", "x"];

    /// <summary>Defines CSV fields with a quoted description.</summary>
    private static readonly string[] CsvDescriptionFields = ["A", "B", "BOOL", "1", "\"Description\""];

    /// <summary>Verifies tag validation and byte-length dispatch for every variable family.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddressingHelpers_ExerciseEveryValidationAndLengthBranchAsync()
    {
        var valid = new Tag(TagName, TagAddress, TagValue, typeof(int));
        var nullValue = new Tag(TagName, TagAddress, typeof(int)) { Value = null };
        var wrongDeclaredType = new Tag(TagName, TagAddress, TagValue, typeof(uint));
        var wrongRuntimeType = new Tag(TagName, TagAddress, TagValue.ToString(), typeof(int));

        await TUnitAssert.That(RxS7.TagValueIsValid<int>(null)).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<object>(valid)).IsTrue();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(wrongDeclaredType)).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(nullValue)).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(wrongRuntimeType)).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(valid)).IsTrue();

        await TUnitAssert.That(RxS7.TagValueIsValid<int>(null, null)).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(valid, "Other")).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<object>(valid, LowercaseTagName)).IsTrue();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(wrongDeclaredType, TagName)).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(wrongRuntimeType, TagName)).IsFalse();
        await TUnitAssert.That(RxS7.TagValueIsValid<int>(valid, LowercaseTagName)).IsTrue();

        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Bit, ElementCount)).IsEqualTo(ElementCount);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.String, ElementCount)).IsEqualTo(ElementCount);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Byte, 0)).IsEqualTo(OneParameter);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Byte, ElementCount)).IsEqualTo(ElementCount);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Word, ElementCount)).IsEqualTo(ThreeWordByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Timer, ElementCount)).IsEqualTo(ThreeWordByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Int, ElementCount)).IsEqualTo(ThreeWordByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Counter, ElementCount)).IsEqualTo(ThreeWordByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.DWord, ElementCount))
            .IsEqualTo(ThreeDoubleWordByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.DInt, ElementCount))
            .IsEqualTo(ThreeDoubleWordByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.Real, ElementCount))
            .IsEqualTo(ThreeDoubleWordByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength(VarType.LReal, ElementCount))
            .IsEqualTo(ThreeLongRealByteLength);
        await TUnitAssert.That(RxS7.VarTypeToByteLength((VarType)int.MaxValue, ElementCount)).IsEqualTo(0);
    }

    /// <summary>Verifies public structured conversion rejects unsupported nullable members.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task StructuredHelpers_RejectUnsupportedNullableMembersAsync()
    {
        await TUnitAssert.That(static () => PlcClass.GetClassSize(new NullableValueContainer()))
            .Throws<ArgumentException>();
        await TUnitAssert.That(static () => PlcClass.FromBytes(new NullableValueContainer(), [0]))
            .Throws<ArgumentException>();
        await TUnitAssert.That(static () => PlcStruct.FromBytes(typeof(int?), []))
            .Throws<ArgumentException>();
    }

    /// <summary>Verifies whitespace, disposal, and multi-variable response handling.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MultiVariableHelpers_ExerciseResidualGuardBranchesAsync()
    {
        await TUnitAssert.That(RxS7.HasNoText(null)).IsTrue();
        await TUnitAssert.That(RxS7.HasNoText(" \t")).IsTrue();
        await TUnitAssert.That(RxS7.HasNoText("value")).IsFalse();

        var semaphore = new SemaphoreSlim(OneParameter, OneParameter);
        semaphore.Dispose();
        RxS7.DisposeSemaphore(semaphore, "test");

        await TUnitAssert.That(RxS7.AreMultiVarWriteResultsSuccessful([], OneParameter)).IsFalse();
        await TUnitAssert.That(RxS7.AreMultiVarWriteResultsSuccessful([], 0)).IsTrue();
    }

    /// <summary>Verifies enterprise symbol-type and optional field parsing branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EnterpriseHelpers_ExerciseMappedFallbackAndOptionalFieldBranchesAsync()
    {
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetTagType("BOOL")).IsEqualTo(typeof(bool));
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetTagType("ARRAY[0..2] OF BYTE")).IsEqualTo(typeof(byte[]));
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetTagType("UDT")).IsEqualTo(typeof(object));

        var nullJsonTable = EnterpriseExtensions.TestAccess.ParseJsonSymbolTable("null");
        await TUnitAssert.That(nullJsonTable.Symbols.Count).IsEqualTo(0);

        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetXmlSymbolLength(XElement.Parse("<Symbol><Length>4</Length></Symbol>")))
            .IsEqualTo(XmlLength);
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetXmlSymbolLength(XElement.Parse("<Symbol />"))).IsEqualTo(OneParameter);
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetXmlSymbolLength(XElement.Parse("<Symbol><Length>x</Length></Symbol>")))
            .IsEqualTo(OneParameter);

        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetCsvSymbolLength(CsvBooleanFields))
            .IsEqualTo(OneParameter);
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetCsvSymbolLength(["A", "B", "BOOL", CsvLength.ToString()])).IsEqualTo(CsvLength);
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetCsvSymbolLength(InvalidCsvLengthFields))
            .IsEqualTo(OneParameter);

        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetCsvSymbolDescription(CsvBooleanFields))
            .IsEqualTo(string.Empty);
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetCsvSymbolDescription(CsvDescriptionFields)).IsEqualTo("Description");
    }

    /// <summary>Verifies mapped, runtime-resolved, missing, scalar, and array logical type branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LogicalTypeHelpers_ExerciseMappedRuntimeMissingAndArrayBranchesAsync()
    {
        await TUnitAssert.That(S7LogicalTagClient.ResolveScalarType("WORD", "WORD")).IsEqualTo(typeof(ushort));
        await TUnitAssert.That(S7LogicalTagClient.ResolveScalarType("GUID", "System.Guid")).IsEqualTo(typeof(Guid));
        await TUnitAssert.That(S7LogicalTagClient.ResolveScalarType("MISSING", "Missing.Type"))
            .IsEqualTo(typeof(object));

        await TUnitAssert.That(S7LogicalTagClient.ResolveType(new(HelperVariable, TagAddress, "System.Int32[]"))).IsEqualTo(typeof(int[]));
        await TUnitAssert.That(S7LogicalTagClient.ResolveType(new(HelperVariable, TagAddress, "Missing.Type[]"))).IsEqualTo(typeof(object));
    }

    /// <summary>Verifies binding guards, buffer pooling, and string conversion branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BindingAndConversionHelpers_ExerciseResidualGuardAndPoolingBranchesAsync()
    {
        var invalidName = static () => new S7TagDefinition(
            string.Empty,
            TagAddress,
            typeof(int),
            OneParameter,
            S7TagDirection.ReadWrite,
            OneParameter);
        var invalidAddress = static () => new S7TagDefinition(
            HelperVariable,
            string.Empty,
            typeof(int),
            OneParameter,
            S7TagDirection.ReadWrite,
            OneParameter);
        var invalidType = static () => new S7TagDefinition(
            HelperVariable,
            TagAddress,
            null!,
            OneParameter,
            S7TagDirection.ReadWrite,
            OneParameter);
        await TUnitAssert.That(invalidName).Throws<ArgumentNullException>();
        await TUnitAssert.That(invalidAddress).Throws<ArgumentNullException>();
        await TUnitAssert.That(invalidType).Throws<ArgumentNullException>();

        var writeOnly = new S7TagDefinition(
            HelperVariable,
            TagAddress,
            typeof(int),
            OneParameter,
            S7TagDirection.WriteOnly,
            OneParameter);
        var zeroInterval = new S7TagDefinition(
            HelperVariable,
            TagAddress,
            typeof(int),
            0,
            S7TagDirection.ReadWrite,
            OneParameter);
        var readOnly = new S7TagDefinition(
            HelperVariable,
            TagAddress,
            typeof(int),
            OneParameter,
            S7TagDirection.ReadOnly,
            OneParameter);
        await TUnitAssert.That(writeOnly.CanRead).IsFalse();
        await TUnitAssert.That(zeroInterval.CanRead).IsFalse();
        await TUnitAssert.That(readOnly.CanWrite).IsFalse();
    }

    /// <summary>Verifies pooled value conversion and empty string conversion branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConversionHelpers_ExercisePooledAndEmptyBranchesAsync()
    {
        var pooledValues = new int[PooledIntegerCount];
        for (var index = 0; index < pooledValues.Length; index++)
        {
            pooledValues[index] = TagValue;
        }

        var pooledBytes = S7TypeConverter.ToByteArray(pooledValues, BitConverter.GetBytes);
        await TUnitAssert.That(pooledBytes.Length).IsEqualTo(PooledIntegerCount * sizeof(int));
        await TUnitAssert.That(S7TypeConverter.ToByteArray<int>([], BitConverter.GetBytes).Length)
            .IsEqualTo(0);

        await TUnitAssert.That(PlcString.FromByteArray(null!, 0, 0)).IsEqualTo(string.Empty);
        await TUnitAssert.That(PlcString.FromSpan(ReadOnlySpan<byte>.Empty)).IsEqualTo(string.Empty);
        await TUnitAssert.That(PlcString.ToByteArray(null).Length).IsEqualTo(0);
        await TUnitAssert.That(PlcString.TryToSpan(null, Span<byte>.Empty, out var bytesWritten)).IsTrue();
        await TUnitAssert.That(bytesWritten).IsEqualTo(0);
    }

    /// <summary>Verifies advanced tag validation, database grouping, and recommendation branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AdvancedHelpers_ExerciseValidationGroupingAndRecommendationBranchesAsync()
    {
        var valid = new Tag(TagName, TagAddress, TagValue, typeof(int));
        await TUnitAssert.That(AdvancedExtensions.TestAccess.TagValueIsValid<int>(null)).IsFalse();
        await TUnitAssert.That(AdvancedExtensions.TestAccess.TagValueIsValid<object>(valid)).IsTrue();
        await TUnitAssert.That(AdvancedExtensions.TestAccess.TagValueIsValid<int>(new(TagName, TagAddress, TagValue, typeof(uint)))).IsFalse();
        await TUnitAssert.That(AdvancedExtensions.TestAccess.TagValueIsValid<int>(new(TagName, TagAddress, typeof(int)) { Value = null })).IsFalse();

        await TUnitAssert.That(AdvancedExtensions.TestAccess.ExtractDataBlockId("DB1")).IsEqualTo("SYSTEM");
        await TUnitAssert.That(AdvancedExtensions.TestAccess.ExtractDataBlockId(TagAddress)).IsEqualTo("DB1");

        var distribution = AdvancedExtensions.TestAccess.AnalyzeDataBlockDistribution((Tag[])
            [
                new Tag(TagAddress, typeof(int)),
                new Tag("DB1.DBD4", typeof(int)),
            ]);
        await TUnitAssert.That(distribution["DB1"]).IsEqualTo(TwoParameters);

        ConcurrentDictionary<string, int> middleRate = [];
        middleRate[HelperVariable] = ElementCount;
        _ = AdvancedExtensions.TestAccess.GeneratePerformanceRecommendations(middleRate, TimeSpan.FromMinutes(OneParameter));
        var emptyRecommendations = AdvancedExtensions.TestAccess.GeneratePerformanceRecommendations(
            (ConcurrentDictionary<string, int>)[],
            TimeSpan.FromMinutes(OneParameter));
        await TUnitAssert.That(emptyRecommendations.Count).IsEqualTo(0);
    }

    /// <summary>Verifies asynchronous cache, multi-variable, and symbol-table helper branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task AsyncAndEnterpriseHelpers_ExerciseCacheMultiVarAndSymbolBranchesAsync()
    {
        var valid = new Tag(TagName, TagAddress, TagValue, typeof(int));
        using var testPlc = new S7PlcRxAsyncExtensionsTests.TestPlc();
        testPlc.TagList.Add(valid);
        await TUnitAssert.That(AsyncExtensions.TestAccess.TryGetCurrentValue<object>(testPlc, TagName, out var currentValue)).IsTrue();
        await TUnitAssert.That(currentValue).IsEqualTo(TagValue);

        await TUnitAssert.That(AsyncExtensions.TestAccess.HasNoText(" \t")).IsTrue();
        await TUnitAssert.That(AsyncExtensions.TestAccess.HasNoText(HelperVariable)).IsFalse();

        using var disconnected = new RxS7(
            new(new(CpuType.S71500, DocumentationEndpoint, 0, OneParameter), new(OneParameter)));
        await TUnitAssert.That(AsyncExtensions.TestAccess.TryWriteMultiVar(
            disconnected,
            new Dictionary<string, int> { [HelperVariable] = TagValue })).IsFalse();

        await TUnitAssert.That(AsyncExtensions.TestAccess.TryReadMultiVar<int>(disconnected, [HelperVariable], out _)).IsFalse();

        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetSymbolTable(disconnected)).IsNull();
        _ = await EnterpriseExtensions.LoadSymbolTableAsync(
            disconnected,
            "\"Known\",\"DB1.DBD0\",\"DINT\"");
        await TUnitAssert.That(EnterpriseExtensions.TestAccess.GetSymbolTable(disconnected)).IsNotNull();
        await TUnitAssert.That(() => EnterpriseExtensions.TestAccess.GetRequiredSymbol(disconnected, "Unknown"))
            .Throws<ArgumentException>();
    }

    /// <summary>Verifies logical-client null guards, write fallback, and observation filtering.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task LogicalClient_ExercisesNullWriteAndObservationBranchesAsync()
    {
        using var testPlc = new S7PlcRxAsyncExtensionsTests.TestPlc();
        using var catalog = new LogicalTagCatalog();
        await TUnitAssert.That(() => new S7LogicalTagClient(null!, catalog)).Throws<ArgumentNullException>();
        await TUnitAssert.That(() => new S7LogicalTagClient(testPlc, null!)).Throws<ArgumentNullException>();

        var logicalTag = new LogicalTag(HelperVariable, TagAddress, "DINT");
        catalog.Upsert(logicalTag);
        using var client = new S7LogicalTagClient(testPlc, catalog);
        await TUnitAssert.That(() => client.RegisterTag(null!)).Throws<ArgumentNullException>();
        await TUnitAssert.That(async () => await client.InitializeStoreAsync(null!))
            .Throws<ArgumentNullException>();
        await TUnitAssert.That(async () => await client.WriteAsync(null!)).Throws<ArgumentNullException>();

        var observedCount = 0;
        using var subscription = ObserveMany(client, [HelperVariable]).Subscribe(_ => observedCount++);
        testPlc.ObserveAllSubject.OnNext(null);
        var unnamedTag = new Tag(TagAddress, typeof(int)) { Name = null };
        var otherTag = new Tag(OtherVariable, TagAddress, TagValue, typeof(int));
        var matchingTag = new Tag(HelperVariable, TagAddress, TagValue, typeof(int));
        testPlc.ObserveAllSubject.OnNext(unnamedTag);
        testPlc.ObserveAllSubject.OnNext(otherTag);
        testPlc.ObserveAllSubject.OnNext(matchingTag);
        await TUnitAssert.That(observedCount).IsEqualTo(OneParameter);

        using var disconnected = new RxS7(
            new(new(CpuType.S71500, DocumentationEndpoint, 0, OneParameter), new(OneParameter)));
        using var disconnectedCatalog = new LogicalTagCatalog();
        disconnectedCatalog.Upsert(logicalTag);
        using var disconnectedClient = new S7LogicalTagClient(disconnected, disconnectedCatalog);
        var writeResult = await disconnectedClient.WriteAsync(
            new(HelperVariable, TagValue, TimeProvider.System.GetUtcNow()));
        await TUnitAssert.That(writeResult.Succeeded).IsFalse();
    }

    /// <summary>Verifies residual RxS7 value, tag sequence, async cache, and multi-read branches.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task ValueSequenceAndAsyncHelpers_ExerciseResidualCompatibilityBranchesAsync()
    {
        using var disconnected = new RxS7(
            new(new(CpuType.S71500, DocumentationEndpoint, 0, OneParameter), new(OneParameter)));
        disconnected.Value(null, TagValue);
        disconnected.Value(HelperVariable, TagValue);
        var registered = (Tag)TagOperations
            .AddUpdateTagItem(disconnected, typeof(int), HelperVariable, TagAddress).Tag!;
        disconnected.Value<object>(HelperVariable, null);
        registered.Type = typeof(uint);
        disconnected.Value(HelperVariable, TagValue);
        disconnected.Value<object>(HelperVariable, TagValue);

        await TUnitAssert.That(TagOperations.CreateTagValueSequence(null)).IsNotNull();
        var missingNameTag = new Tag(TagAddress, typeof(int)) { Name = null, Value = TagValue };
        var missingValueTag = new Tag(TagName, TagAddress, typeof(int)) { Value = null };
        var populatedTag = new Tag(TagName, TagAddress, TagValue, typeof(int));
        await TUnitAssert.That(TagOperations.CreateTagValueSequence(missingNameTag)).IsNotNull();
        await TUnitAssert.That(TagOperations.CreateTagValueSequence(missingValueTag)).IsNotNull();
        await TUnitAssert.That(TagOperations.CreateTagValueSequence(populatedTag)).IsNotNull();

        using var testPlc = new S7PlcRxAsyncExtensionsTests.TestPlc();
        await TUnitAssert.That(AsyncExtensions.TestAccess.TryGetCurrentValue<int>(testPlc, HelperVariable, out _)).IsFalse();
        testPlc.TagList.Add(new(HelperVariable, TagAddress, typeof(int)) { Value = null });
        await TUnitAssert.That(AsyncExtensions.TestAccess.TryGetCurrentValue<int>(testPlc, HelperVariable, out _)).IsFalse();
        testPlc.TagList[HelperVariable]!.Value = TagValue.ToString();
        await TUnitAssert.That(AsyncExtensions.TestAccess.TryGetCurrentValue<int>(testPlc, HelperVariable, out _)).IsFalse();
        testPlc.TagList[HelperVariable]!.Value = TagValue;
        await TUnitAssert.That(AsyncExtensions.TestAccess.TryGetCurrentValue<int>(testPlc, HelperVariable, out _)).IsTrue();

        using var cancellation = new CancellationTokenSource();
        var deferred = await AsyncExtensions.ReadValueAsync<int>(
            testPlc,
            default,
            OtherVariable,
            cancellation.Token);
        await TUnitAssert.That(deferred).IsEqualTo(default(int));

        registered.Type = typeof(int);
        await TUnitAssert.That(AsyncExtensions.TestAccess.TryReadMultiVar<int>(disconnected, [HelperVariable], out _)).IsFalse();
    }

    /// <summary>Verifies the slow-changing-tag performance recommendation branch.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AdvancedRecommendations_ExerciseSlowChangingTagBranchAsync()
    {
        ConcurrentDictionary<string, int> slowChanges = [];
        slowChanges[HelperVariable] = 0;
        await TUnitAssert.That(AdvancedExtensions.TestAccess.GeneratePerformanceRecommendations(
            slowChanges,
            TimeSpan.FromMinutes(OneParameter)).Count).IsEqualTo(OneParameter);
    }

    /// <summary>Gets the synchronous observation contract.</summary>
    /// <param name="client">The client.</param>
    /// <param name="names">The names.</param>
    /// <returns>The observed values.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static IObservable<LogicalTagValue> ObserveMany(S7LogicalTagClient client, IReadOnlyCollection<string> names) => client.ObserveMany(names);

    /// <summary>Provides a nullable nested property that cannot be activated as an object.</summary>
    private sealed class NullableValueContainer
    {
        /// <summary>Gets or sets the nullable value.</summary>
        public int? Value { get; set; }
    }
}
