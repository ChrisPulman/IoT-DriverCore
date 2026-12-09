// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Builds shared array schemas and addresses only declared elements.</summary>
public sealed partial class S7PlusSimulatorServer
{
    /// <summary>The maximum dense metadata span for a declared array.</summary>
    private const int MaximumArraySpan = 65_536;

    /// <summary>Validates an array span and merges its declared element schemas.</summary>
    /// <param name="node">The array member.</param>
    /// <exception cref="ArgumentException">The array shape or span is invalid.</exception>
    private static void PrepareArray(Node node)
    {
        if (node.Elements.Count == 0)
        {
            return;
        }

        var lower = int.MaxValue;
        var upper = int.MinValue;
        foreach (var coordinate in node.Elements.Keys)
        {
            lower = Math.Min(lower, coordinate);
            upper = Math.Max(upper, coordinate);
        }

        node.LowerBound = lower;
        node.ArrayLength = checked((uint)((long)upper - lower + 1));
        if (node.Entry is not null || node.Children.Count != 0 || node.ArrayLength > MaximumArraySpan)
        {
            throw new ArgumentException("Array declarations must have a consistent shape and a bounded span.");
        }

        var shape = new Node(node.Name);
        foreach (var element in node.Elements.Values)
        {
            MergeShape(shape, element);
        }

        node.ElementShape = shape;
    }

    /// <summary>Merges compatible element declarations into a shared schema.</summary>
    /// <param name="shape">The shared schema.</param>
    /// <param name="source">A declared element.</param>
    /// <exception cref="ArgumentException">An element mixes scalar and structure declarations.</exception>
    private static void MergeShape(Node shape, Node source)
    {
        MergeScalar(shape, source);

        foreach (var child in source.Children.Values)
        {
            if (shape.Entry is not null)
            {
                throw new ArgumentException("An array element cannot be both a scalar and a structure.");
            }

            ref var target = ref CollectionsMarshal.GetValueRefOrAddDefault(shape.Children, child.Name, out _);
            target ??= new(child.Name);

            MergeShape(target, child);
        }

        foreach (var element in source.Elements)
        {
            if (!shape.Elements.TryGetValue(element.Key, out var target))
            {
                target = new(source.Name);
                shape.Elements.Add(element.Key, target);
            }

            MergeShape(target, element.Value);
        }
    }

    /// <summary>Validates scalar array element compatibility.</summary>
    /// <param name="shape">The shared schema.</param>
    /// <param name="source">The configured element.</param>
    /// <exception cref="ArgumentException">The element types differ.</exception>
    private static void MergeScalar(Node shape, Node source)
    {
        if (source.Entry is not { } entry)
        {
            return;
        }

        var existing = shape.Entry;
        var incompatible = existing is not null && (SoftType(existing) != SoftType(entry)
            || existing.StringLength != entry.StringLength || existing.Symbol.IsReadOnly != entry.Symbol.IsReadOnly);
        if (shape.Children.Count != 0 || incompatible)
        {
            throw new ArgumentException("Array elements must have compatible scalar declarations.");
        }

        shape.Entry ??= entry;
    }

    /// <summary>Maps configured leaves through the shared metadata schema.</summary>
    /// <param name="actual">The configured subtree.</param>
    /// <param name="shape">The shared metadata subtree.</param>
    /// <param name="area">The native data block area.</param>
    /// <param name="prefix">The native identifier prefix.</param>
    /// <exception cref="ArgumentException">A scalar also contains members.</exception>
    private void AssignAddresses(Node actual, Node shape, uint area, uint[] prefix)
    {
        if (actual.Entry is { } entry)
        {
            if (actual.Children.Count != 0 || actual.Elements.Count != 0)
            {
                throw new ArgumentException("A scalar cannot also contain nested members.");
            }

            entry.Address = new(area, WireDbSubArea, prefix);
            _addresses.Add(AddressKey(entry.Address), entry);
        }

        foreach (var child in actual.Children.Values)
        {
            var member = shape.Children[child.Name];
            AssignAddresses(child, member, area, [.. prefix, member.LocalId]);
        }

        foreach (var element in actual.Elements)
        {
            var offset = checked((uint)((long)element.Key - shape.LowerBound));
            var elementShape = shape.ElementShape!;
            uint[] ids = elementShape.Entry is null ? [.. prefix, offset, 1] : [.. prefix, offset];
            AssignAddresses(element.Value, elementShape, area, ids);
        }
    }
}
