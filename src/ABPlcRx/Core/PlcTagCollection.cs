// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
#if REACTIVE_SHIM
using SignalFactory = ReactiveUI.Primitives.Reactive.Signals.Signal;
#else
using SignalFactory = ReactiveUI.Primitives.Signals.Signal;
#endif

#if REACTIVELIST_REACTIVE
namespace IoT.Driver.ABPlcRx.Reactive;
#else
namespace IoT.Driver.ABPlcRx;
#endif

/// <summary>Plc Tag Collection.</summary>
internal sealed class PlcTagCollection : IDisposable
{
    /// <summary>Synchronizes scan reads.</summary>
    private readonly Lock _lockScan = new();

    /// <summary>Publishes grouped read results.</summary>
    private readonly Signal<IEnumerable<PlcTagResult>> _readResultSubject = new();

    /// <summary>Subscription that drives periodic scans.</summary>
    private readonly IDisposable? _scanDisposable;

    /// <summary>Tags owned by this group.</summary>
    private readonly List<IPlcTag> _tags = [];

    /// <summary>Cached published read result stream.</summary>
    private IObservable<IEnumerable<PlcTagResult>>? _cachedReadResults;

    /// <summary>Tracks disposal state.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="PlcTagCollection"/> class.</summary>
    /// <param name="plc">The owning PLC.</param>
    /// <param name="scanInterval">The scan interval.</param>
    /// <param name="scanEnabled">The initial scan state installed before the timer subscribes.</param>
    internal PlcTagCollection(ABPlc plc, TimeSpan scanInterval, bool scanEnabled = true)
    {
        Plc = plc;
        ScanEnabled = scanEnabled;
        _scanDisposable = SignalFactory.Timer(TimeSpan.Zero, scanInterval).Subscribe(_ =>
        {
            if (!ScanEnabled || System.Threading.Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            lock (_lockScan)
            {
                if (!ScanEnabled || System.Threading.Volatile.Read(ref _disposed) != 0)
                {
                    return;
                }

                _readResultSubject.OnNext(Read());
            }
        });
    }

    /// <summary>Finalizes an instance of the <see cref="PlcTagCollection"/> class.</summary>
    ~PlcTagCollection()
    {
        Dispose(false);
    }

    /// <summary>Gets or sets a value indicating whether to read tags.</summary>
    /// <value>
    ///   <c>true</c> if enabled; otherwise, <c>false</c>.
    /// </value>
    internal bool ScanEnabled { get; set; } = true;

    /// <summary>Gets the read results.</summary>
    /// <value>
    /// The read results.
    /// </value>
    internal IObservable<IEnumerable<PlcTagResult>> ReadResults =>
        _cachedReadResults ??= _readResultSubject.Publish().RefCount();

    /// <summary>Gets tags.</summary>
    /// <returns>A Value.</returns>
    internal IReadOnlyList<IPlcTag> Tags
    {
        get
        {
            lock (_lockScan)
            {
                return Array.AsReadOnly(_tags.ToArray());
            }
        }
    }

    /// <summary>Gets controller.</summary>
    /// <value>
    /// The controller.
    /// </value>
    internal ABPlc Plc { get; }

    /// <summary>Clears all Tags from the group.</summary>
    internal void ClearTags()
    {
        lock (_lockScan)
        {
            _tags.Clear();
        }
    }

    /// <summary>Create Tag array.</summary>
    /// <typeparam name="TCustomType">Type to create.</typeparam>
    /// <param name="key">The key.</param>
    /// <param name="name">The textual name of the tag to access. The name is anything allowed by the protocol.
    /// E.g. myDataStruct.rotationTimer.ACC, myDINTArray[42] etc.</param>
    /// <param name="length">elements count: 1- single, n-array.</param>
    /// <returns>
    /// A Value.
    /// </returns>
    /// <exception cref="System.ArgumentException">
    /// Is not array!
    /// or
    /// Length > 0.
    /// </exception>
    internal IPlcTag<TCustomType> CreateTagArray<TCustomType>(string key, string name, int length)
        where TCustomType : IList
    {
        if (!typeof(TCustomType).IsArray)
        {
            throw new ArgumentException("Is not array!");
        }

        if (length <= 0)
        {
            throw new ArgumentException("Length > 0!");
        }

        var obj = TagHelper.CreateObject(default(TCustomType), length);
        var tag = new PlcTag<TCustomType>(Plc, key, name, DataLength.GetSizeObject(obj[0]), length);
        lock (_lockScan)
        {
            _tags.Add(tag);
        }

        return tag;
    }

    /// <summary>Create Tag custom Type Class.</summary>
    /// <typeparam name="TCustomType">Class to create.</typeparam>
    /// <param name="variable">The variable used by the end user.</param>
    /// <param name="tagName">The textual name of the tag to access. The name is anything allowed by the protocol.
    /// E.g. myDataStruct.rotationTimer.ACC, myDINTArray[42] etc.</param>
    /// <returns>
    /// A Value.
    /// </returns>
    internal IPlcTag<TCustomType> CreateTagType<TCustomType>(string variable, string tagName)
    {
        var tag = new PlcTag<TCustomType>(
            Plc,
            variable,
            tagName,
            DataLength.GetSizeObject(TagHelper.CreateObject(default(TCustomType), 1)));
        lock (_lockScan)
        {
            _tags.Add(tag);
        }

        return tag;
    }

    /// <summary>Create Tag using free definition.</summary>
    /// <typeparam name="TCustomType">The type of the custom type.</typeparam>
    /// <param name="variable">The key.</param>
    /// <param name="tagName">The textual name of the tag to access. The name is anything allowed by the protocol.
    /// E.g. myDataStruct.rotationTimer.ACC, myDINTArray[42] etc.</param>
    /// <param name="size">
    /// The size of an element in bytes. The tag is assumed to be composed of elements of the same size.
    /// For structure tags, use the total size of the structure.</param>
    /// <param name="length">elements count: 1- single, n-array.</param>
    /// <returns>
    /// A Value.
    /// </returns>
    internal IPlcTag<TCustomType> CreateTagType<TCustomType>(string variable, string tagName, int size, int length = 1)
    {
        var tag = new PlcTag<TCustomType>(Plc, variable, tagName, size, length);
        lock (_lockScan)
        {
            _tags.Add(tag);
        }

        return tag;
    }

    /// <summary>Releases the collection's managed and unmanaged resources.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void Dispose() => ((IDisposable)this).Dispose();

    /// <summary>Performs read of Group of Tags.</summary>
    /// <returns>A Value.</returns>
    internal IEnumerable<PlcTagResult> Read()
    {
        var tags = SnapshotTags();
        var results = new PlcTagResult[tags.Length];
        for (var index = 0; index < tags.Length; index++)
        {
            results[index] = tags[index].Read();
        }

        return results;
    }

    /// <summary>Remove tag.</summary>
    /// <param name="tag">The tag.</param>
    /// <exception cref="System.ArgumentException">Tag not exists in this collection.</exception>
    internal void RemoveTag(IPlcTag tag)
    {
        ArgumentExceptionHelper.ThrowIfNull(tag, nameof(tag));

        var removed = false;
        lock (_lockScan)
        {
            if (_tags.Contains(tag))
            {
                removed = _tags.Remove(tag);
            }
        }

        if (!removed)
        {
            throw new ArgumentException("Tag not exists in this collection!");
        }

        CheckDisposeTag(tag);
    }

    /// <summary>Performs write of Group of Tags.</summary>
    /// <returns>A Value.</returns>
    internal IEnumerable<PlcTagResult> Write()
    {
        var tags = SnapshotTags();
        var results = new PlcTagResult[tags.Length];
        for (var index = 0; index < tags.Length; index++)
        {
            results[index] = tags[index].Write();
        }

        return results;
    }

    /// <summary>Releases unmanaged and - optionally - managed resources.</summary>
    /// <param name="disposing">
    /// <c>true</c> to release both managed and unmanaged resources; otherwise, <c>false</c>.
    /// </param>
    private void Dispose(bool disposing)
    {
        if (System.Threading.Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        ScanEnabled = false;

        if (!disposing)
        {
            return;
        }

        _scanDisposable?.Dispose();

        lock (_lockScan)
        {
            _readResultSubject.Dispose();
            foreach (var tag in SnapshotTags())
            {
                _ = _tags.Remove(tag);
                CheckDisposeTag(tag);
            }
        }
    }

    /// <summary>Disposes a tag when it is no longer present in the PLC.</summary>
    /// <param name="tag">The tag to check.</param>
    private void CheckDisposeTag(IPlcTag tag)
    {
        // if not in Plc dispose
        foreach (var existingTag in Plc.Tags)
        {
            if (existingTag.Equals(tag))
            {
                return;
            }
        }

        tag.Dispose();
    }

    /// <summary>Creates a stable tag snapshot.</summary>
    /// <returns>The tag snapshot.</returns>
    private IPlcTag[] SnapshotTags()
    {
        lock (_lockScan)
        {
            return [.. _tags];
        }
    }

    void IDisposable.Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
