// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if !NETFRAMEWORK
using System.Diagnostics.CodeAnalysis;
#endif
using System.Text;
using TwinCAT.TypeSystem;
using LeanCodeGenerator = IoT.Driver.TwinCATRx.Core.CodeGenerator;
using ReactiveCodeGenerator = IoT.Driver.TwinCATRx.Core.Reactive.CodeGenerator;

namespace IoT.Driver.TwinCATRx.Tests.Core;

/// <summary>Exercises symbol graph traversal and C# emission without loading live ADS symbols.</summary>
public class SymbolGraphEmitterCoverageTests
{
    /// <summary>The number of members in the deterministic root structure.</summary>
    private const int ExpectedRootChildCount = 6;

    /// <summary>The nested member used to test traversal.</summary>
    private const string NestedMemberName = "Nested";

    /// <summary>Verifies complete graph emission in both Core package variants.</summary>
    /// <param name="reactive">Whether to use the System.Reactive package variant.</param>
    /// <returns>The test task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Symbol_Graph_Emits_All_Member_ShapesAsync(bool reactive)
    {
        var rootSymbol = CreateSymbolGraph();
        string source;
        if (reactive)
        {
            using var generator = new ReactiveCodeGenerator();
            using var rootNode = ReactiveCodeGenerator.CreateNewNode(rootSymbol);
            source = generator.CreateCSharpCodeString(rootNode, false, "Generated.Symbols");
        }
        else
        {
            using var generator = new LeanCodeGenerator();
            using var rootNode = LeanCodeGenerator.CreateNewNode(rootSymbol);
            source = generator.CreateCSharpCodeString(rootNode, false, "Generated.Symbols");
        }

        await TUnitAssert.That(source).Contains("namespace Generated.Symbols");
        await TUnitAssert.That(source).Contains("public class RootType");
        await TUnitAssert.That(source).Contains("public class NestedType");
        await TUnitAssert.That(source).Contains("[MarshalAs(UnmanagedType.I1)]");
        await TUnitAssert.That(source).Contains("public System.Boolean Enabled;");
        await TUnitAssert.That(source).Contains("[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 81)]");
        await TUnitAssert.That(source).Contains("public System.String Name;");
        await TUnitAssert.That(source).Contains("public NestedType Nested = new NestedType();");
        await TUnitAssert.That(source).Contains("ArraySubType = UnmanagedType.I2, SizeConst = 3");
        await TUnitAssert.That(source).Contains("public short[] Values = new short[3];");
        await TUnitAssert.That(source).Contains("public struct STRING_10_WRAPPER");
        await TUnitAssert.That(source).Contains("public STRING_10_WRAPPER[] Labels = new STRING_10_WRAPPER[2];");
        await TUnitAssert.That(source).Contains("public ItemType[] Items = new ItemType[2];");
        await TUnitAssert.That(source).Contains("public System.Int32 Value;");
    }

    /// <summary>Verifies graph creation and next-node traversal in both Core package variants.</summary>
    /// <param name="reactive">Whether to use the System.Reactive package variant.</param>
    /// <returns>The test task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Graph_Helpers_Create_And_Traverse_NodesAsync(bool reactive)
    {
        var rootSymbol = CreateSymbolGraph();
        if (reactive)
        {
            using var generator = new ReactiveCodeGenerator();
            using var root = ReactiveCodeGenerator.CreateNewNode(rootSymbol);
            await TUnitAssert.That(root.Text).IsEqualTo("Root");
            await TUnitAssert.That(root.Tag).IsSameReferenceAs(rootSymbol);
            await TUnitAssert.That(root.Nodes?.Count).IsEqualTo(ExpectedRootChildCount);
            await TUnitAssert.That(generator.FindNextNode(root)?.Text).IsEqualTo(NestedMemberName);
            _ = generator.CreateCSharpCodeString(root, true, "Generated.Traversal");
            await TUnitAssert.That(generator.FindNextNode(root)).IsNull();
        }
        else
        {
            using var generator = new LeanCodeGenerator();
            using var root = LeanCodeGenerator.CreateNewNode(rootSymbol);
            await TUnitAssert.That(root.Text).IsEqualTo("Root");
            await TUnitAssert.That(root.Tag).IsSameReferenceAs(rootSymbol);
            await TUnitAssert.That(root.Nodes?.Count).IsEqualTo(ExpectedRootChildCount);
            await TUnitAssert.That(generator.FindNextNode(root)?.Text).IsEqualTo(NestedMemberName);
            _ = generator.CreateCSharpCodeString(root, true, "Generated.Traversal");
            await TUnitAssert.That(generator.FindNextNode(root)).IsNull();
        }
    }

    /// <summary>Verifies malformed and empty array symbol branches in both package variants.</summary>
    /// <param name="reactive">Whether to use the System.Reactive package variant.</param>
    /// <returns>The test task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Array_Emitter_Rejects_Invalid_Symbol_ShapesAsync(bool reactive)
    {
        var wrapper = new StringBuilder();
        Func<ISymbol, StringBuilder, bool, string> createArray = reactive
            ? ReactiveCodeGenerator.CreateArrayOFStructure
            : LeanCodeGenerator.CreateArrayOFStructure;
        var notArray = createArray(new FakeSymbol("Value", "DINT", DataTypeCategory.Primitive), wrapper, false);
        var reversed = createArray(new FakeSymbol("Values", "ARRAY [4..1] OF INT", DataTypeCategory.Array), wrapper, false);
        var nameless = createArray(new FakeSymbol(" ", "ARRAY [0..1] OF INT", DataTypeCategory.Array), wrapper, false);

        await TUnitAssert.That(notArray).IsEmpty();
        await TUnitAssert.That(reversed).IsEmpty();
        await TUnitAssert.That(nameless).IsEmpty();
        await TUnitAssert.That(wrapper.ToString()).IsEmpty();
    }

    /// <summary>Creates a deterministic symbol tree with scalar, structure, and array members.</summary>
    /// <returns>The root symbol.</returns>
    private static FakeSymbol CreateSymbolGraph()
    {
        var nested = new FakeSymbol(
            NestedMemberName,
            "NestedType",
            DataTypeCategory.Struct,
            new FakeSymbol("Value", "DINT", DataTypeCategory.Primitive));
        return new(
            "Root",
            "RootType",
            DataTypeCategory.Struct,
            new FakeSymbol("Enabled", "BOOL", DataTypeCategory.Primitive),
            new FakeSymbol("Name", "STRING(80)", DataTypeCategory.String),
            nested,
            new FakeSymbol("Values", "ARRAY [1..3] OF INT", DataTypeCategory.Array),
            new FakeSymbol("Labels", "ARRAY [0..1] OF STRING(10)", DataTypeCategory.Array),
            new FakeSymbol("Items", "ARRAY [0..1] OF ItemType", DataTypeCategory.Array));
    }

    /// <summary>Minimal deterministic TwinCAT symbol.</summary>
    private sealed class FakeSymbol : ISymbol
    {
        /// <summary>The number of bits in a byte.</summary>
        private const int ByteBitSize = 8;

        /// <summary>Initializes a new instance of the <see cref="FakeSymbol"/> class.</summary>
        /// <param name="instanceName">The instance name.</param>
        /// <param name="typeName">The PLC type name.</param>
        /// <param name="category">The type category.</param>
        /// <param name="children">The child symbols.</param>
        public FakeSymbol(string instanceName, string typeName, DataTypeCategory category, params ISymbol[] children)
        {
            InstanceName = instanceName;
            InstancePath = instanceName;
            TypeName = typeName;
            Category = category;
            SubSymbols = new FakeSymbolCollection(children);
        }

        /// <inheritdoc/>
        public DataTypeCategory Category { get; }

        /// <inheritdoc/>
        public ISymbol? Parent => null;

        /// <inheritdoc/>
        public ISymbolCollection<ISymbol> SubSymbols { get; }

        /// <inheritdoc/>
        public bool IsContainerType => Category is DataTypeCategory.Struct or DataTypeCategory.Array;

        /// <inheritdoc/>
        public bool IsPrimitiveType => Category == DataTypeCategory.Primitive;

        /// <inheritdoc/>
        public bool IsPersistent => false;

        /// <inheritdoc/>
        public bool IsReadOnly => false;

        /// <inheritdoc/>
        public bool IsRecursive => false;

        /// <inheritdoc/>
        public IDataType DataType => null!;

        /// <inheritdoc/>
        public string TypeName { get; }

        /// <inheritdoc/>
        public string InstanceName { get; }

        /// <inheritdoc/>
        public string InstancePath { get; }

        /// <inheritdoc/>
        public bool IsStatic => false;

        /// <inheritdoc/>
        public bool IsReference => false;

        /// <inheritdoc/>
        public bool IsPointer => false;

        /// <inheritdoc/>
        public string Comment => string.Empty;

        /// <inheritdoc/>
        public bool IsProperty => false;

        /// <inheritdoc/>
        public ITypeAttributeCollection Attributes => null!;

        /// <inheritdoc/>
        public Encoding ValueEncoding => Encoding.UTF8;

        /// <inheritdoc/>
        public int Size => ByteSize;

        /// <inheritdoc/>
        public bool IsBitType => false;

        /// <inheritdoc/>
        public int BitSize => ByteBitSize;

        /// <inheritdoc/>
        public int ByteSize => 1;

        /// <inheritdoc/>
        public bool IsByteAligned => true;
    }

    /// <summary>List-backed implementation of the TwinCAT symbol collection marker.</summary>
    private sealed class FakeSymbolCollection : List<ISymbol>, ISymbolCollection<ISymbol>
    {
        /// <summary>Initializes a new instance of the <see cref="FakeSymbolCollection"/> class.</summary>
        /// <param name="symbols">The symbols to copy.</param>
        public FakeSymbolCollection(IEnumerable<ISymbol> symbols)
            : base(symbols)
        {
        }

        /// <inheritdoc/>
        /// <inheritdoc/>
        public InstanceCollectionMode Mode => InstanceCollectionMode.Names;

        /// <inheritdoc/>
        public ISymbol this[string instancePath] => GetInstance(instancePath);

        /// <inheritdoc/>
        public bool Contains(string instancePath)
        {
            foreach (var symbol in this)
            {
                if (symbol.InstancePath == instancePath)
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public bool ContainsName(string instanceName)
        {
            foreach (var symbol in this)
            {
                if (symbol.InstanceName == instanceName)
                {
                    return true;
                }
            }

            return false;
        }

        /// <inheritdoc/>
        public ISymbol GetInstance(string instancePath)
        {
            foreach (var symbol in this)
            {
                if (symbol.InstancePath == instancePath)
                {
                    return symbol;
                }
            }

            throw new KeyNotFoundException($"No symbol has instance path '{instancePath}'.");
        }

        /// <inheritdoc/>
        public IList<ISymbol> GetInstanceByName(string instanceName)
        {
            var symbols = new List<ISymbol>();
            foreach (var symbol in this)
            {
                if (symbol.InstanceName == instanceName)
                {
                    symbols.Add(symbol);
                }
            }

            return symbols;
        }

        /// <inheritdoc/>
#if NETFRAMEWORK
        public bool TryGetInstance(string instancePath, out ISymbol symbol)
#else
        public bool TryGetInstance(string instancePath, [NotNullWhen(true)] out ISymbol? symbol)
#endif
        {
            foreach (var candidate in this)
            {
                if (candidate.InstancePath != instancePath)
                {
                    continue;
                }

                symbol = candidate;
                return true;
            }

            symbol = null!;
            return false;
        }

        /// <inheritdoc/>
#if NETFRAMEWORK
        public bool TryGetInstanceByName(string instanceName, out IList<ISymbol> symbols)
#else
        public bool TryGetInstanceByName(string instanceName, [NotNullWhen(true)] out IList<ISymbol>? symbols)
#endif
        {
            symbols = GetInstanceByName(instanceName);
            return symbols.Count > 0;
        }
    }
}
