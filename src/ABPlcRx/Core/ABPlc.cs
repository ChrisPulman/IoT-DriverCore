// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;

#if REACTIVELIST_REACTIVE
namespace IoT.Driver.ABPlcRx.Reactive;
#else
namespace IoT.Driver.ABPlcRx;
#endif

/// <summary>Allen Bradley Plc.</summary>
internal sealed class ABPlc : IDisposable
{
    /// <summary>Tag groups keyed by group name.</summary>
    private readonly Dictionary<string, PlcTagCollection> _tagList = [];

    /// <summary>Tags keyed by caller variable name.</summary>
    private readonly Dictionary<string, IPlcTag> _tagsByVariable = [with(StringComparer.Ordinal)];

    /// <summary>Synchronizes access to tag state.</summary>
    private readonly Lock _syncRoot = new();

    /// <summary>Publishes tags added to this controller.</summary>
    private readonly Signal<IPlcTag> _tagsAdded = new();

    /// <summary>Publishes tags removed from this controller.</summary>
    private readonly Signal<IPlcTag> _tagsRemoved = new();

    /// <summary>Cached tag group snapshot.</summary>
    private ReadOnlyCollection<PlcTagCollection>? _cachedTagCollections;

    /// <summary>Reusable ping client.</summary>
    private Ping? _ping;

    /// <summary>Tracks disposal state.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="ABPlc"/> class.</summary>
    /// <param name="address">The IP address of the PLC.</param>
    /// <param name="plcType">Type of the PLC.</param>
    public ABPlc(string address, PlcType plcType)
        : this(address, plcType, null, LibPlcTagNative.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ABPlc" /> class.</summary>
    /// <param name="address">The IP address of the PLC.</param>
    /// <param name="plcType">Type of the PLC.</param>
    /// <param name="slot">Required for LGX, Optional for PLC/SLC/MLGX IOI path to access the PLC from the gateway.
    /// <para></para>Communication Port Type: 1- Backplane, 2- Control Net/Ethernet,
    /// DH+ Channel A, DH+ Channel B, 3- Serial.
    /// <para></para>Slot number where cpu is installed: 0,1..</param>
    /// <exception cref="System.ArgumentException">
    /// PortType and Slot must be specified for ControlLogix / CompactLogix processors.
    /// </exception>
    public ABPlc(string address, PlcType plcType, string? slot)
        : this(address, plcType, slot, LibPlcTagNative.Instance)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ABPlc" /> class.</summary>
    /// <param name="address">The IP address of the PLC.</param>
    /// <param name="plcType">Type of the PLC.</param>
    /// <param name="slot">The PLC slot path.</param>
    /// <param name="native">The native tag adapter.</param>
    /// <exception cref="ArgumentException">Thrown when <c>plcType == PlcType.LGX &amp;&amp; string.IsNullOrEmpty(slot)</c>.</exception>
    internal ABPlc(string address, PlcType plcType, string? slot, IPlcTagNative native)
    {
        if (plcType == PlcType.LGX && string.IsNullOrEmpty(slot))
        {
            throw new ArgumentException(
                "plcType and slot must be specified for ControlLogix / CompactLogix processors");
        }

        ArgumentExceptionHelper.ThrowIfNull(native, nameof(native));

        IPAddress = address;
        Slot = slot;
        PlcType = plcType;
        Native = native;
    }

    /// <summary>Finalizes an instance of the <see cref="ABPlc"/> class.</summary>
    ~ABPlc()
    {
        Dispose(false);
    }

    /// <summary>Gets or sets the optional destination for ping diagnostics; defaults to standard output.</summary>
    internal TextWriter? Output { get; set; }

    /// <summary>Gets or sets the time provider used to obtain timestamps for tag operations.</summary>
    internal TimeProvider TimeProvider { get; set; } = TimeProvider.System;

    /// <summary>Gets or sets a value indicating whether automatic Write when using value.</summary>
    internal bool AutoWriteValue { get; set; }

    /// <summary>Gets aB CPU models.</summary>
    internal PlcType PlcType { get; }

    /// <summary>
    /// Gets or sets optional allows the selection of varying levels of debugging output.
    /// 1 shows only the more urgent problems.
    /// 5 shows almost every action within the library and will generate a very large amount of output.
    /// Generally 3 or 4 is most useful when debugging.
    /// </summary>
    internal int DebugLevel { get; set; }

    /// <summary>Gets or sets a value indicating whether raise Exception on failed operation.</summary>
    internal bool FailOperationRaiseException { get; set; }

    /// <summary>Gets the Tag List.</summary>
    /// <returns>A Value.</returns>
    internal IReadOnlyList<PlcTagCollection> TagCollectionList
    {
        get
        {
            lock (_syncRoot)
            {
                if (_cachedTagCollections is not null)
                {
                    return _cachedTagCollections;
                }

                var collections = new List<PlcTagCollection>(_tagList.Count);
                collections.AddRange(_tagList.Values);

                _cachedTagCollections = collections.AsReadOnly();
                return _cachedTagCollections;
            }
        }
    }

    /// <summary>Gets observable of tags added to this controller.</summary>
    internal IObservable<IPlcTag> TagsAdded => _tagsAdded;

    /// <summary>Gets observable of tags removed from this controller.</summary>
    internal IObservable<IPlcTag> TagsRemoved => _tagsRemoved;

    /// <summary>Gets the gateway IP address used to access the PLC.</summary>
    internal string IPAddress { get; }

    /// <summary>Gets required for LGX, Optional for PLC/SLC/MLGX IOI path to access the PLC from the gateway.</summary>
    internal string? Slot { get; }

    /// <summary>Gets all Tags.</summary>
    /// <returns>A Value.</returns>
    internal IReadOnlyList<IPlcTag> Tags
    {
        get
        {
            // Snapshot to avoid holding lock during potential long operations downstream
            List<PlcTagCollection> groups;
            lock (_syncRoot)
            {
                groups = [.. _tagList.Values];
            }

            var tags = new List<IPlcTag>();
            foreach (var group in groups)
            {
                tags.AddRange(group.Tags);
            }

            return tags.AsReadOnly();
        }
    }

    /// <summary>Gets or sets communication timeout millisec.</summary>
    internal int Timeout { get; set; } = 5000;

    /// <summary>Gets the native tag adapter.</summary>
    internal IPlcTagNative Native { get; }

    /// <summary>Creates new TagList.</summary>
    /// <param name="name">The name.</param>
    /// <param name="scanInterval">The scan interval.</param>
    /// <param name="scanEnabled">The initial scan state.</param>
    /// <returns>
    /// A Value.
    /// </returns>
    internal PlcTagCollection CreateTagList(string name, TimeSpan scanInterval, bool scanEnabled = true)
    {
        var tags = new PlcTagCollection(this, scanInterval, scanEnabled);
        lock (_syncRoot)
        {
            _tagList.Add(name, tags);
            _cachedTagCollections = null; // invalidate cache
        }

        return tags;
    }

    /// <summary>Removes a tag group, disposing its resources and cleaning lookups.</summary>
    /// <param name="tagGroup">The tag group.</param>
    /// <returns>True if removed.</returns>
    internal bool RemoveTagGroup(string tagGroup)
    {
        PlcTagCollection? group;
        lock (_syncRoot)
        {
            if (!_tagList.TryGetValue(tagGroup, out group))
            {
                return false;
            }

            foreach (var tag in group.Tags)
            {
                _ = _tagsByVariable.Remove(tag.Variable);
                _tagsRemoved.OnNext(tag);
            }

            _ = _tagList.Remove(tagGroup);
            _cachedTagCollections = null;
        }

        // Dispose outside lock
        group.Dispose();
        return true;
    }

    /// <summary>Ping controller.</summary>
    /// <param name="echo">True echo result to standard output.</param>
    /// <returns>A Value.</returns>
    internal bool Ping(bool echo = false)
    {
        lock (_syncRoot)
        {
            _ping ??= new Ping();
            var reply = _ping.Send(IPAddress);
            if (echo)
            {
                var output = Output ?? Console.Out;
                output.WriteLine($"Address: {reply.Address}");
                output.WriteLine($"RoundTrip time: {reply.RoundtripTime}");
                output.WriteLine($"Time to live: {reply.Options?.Ttl}");
                output.WriteLine($"Don't fragment: {reply.Options?.DontFragment}");
                output.WriteLine($"Buffer size: {reply.Buffer?.Length}");
                output.WriteLine($"Status: {reply.Status}");
            }

            return reply.Status == IPStatus.Success;
        }
    }

    /// <summary>Ping controller asynchronously.</summary>
    /// <param name="echo">True echo result to standard output.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A Value.</returns>
    internal async Task<bool> PingAsync(bool echo = false, CancellationToken cancellationToken = default)
    {
#if NET11_0_OR_GREATER
        static Task WriteLineAsync(string value, CancellationToken token) => Console.Out.WriteLineAsync(value.AsMemory(), token);
#elif NET8_0_OR_GREATER
        static Task WriteLineAsync(string value, CancellationToken token) => Console.Out.WriteLineAsync(value.AsMemory(), token);
#else
        static Task WriteLineAsync(string value, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Console.Out.WriteLineAsync(value);
        }
#endif

        Ping? ping;
        lock (_syncRoot)
        {
            _ping ??= new Ping();
            ping = _ping;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var reply = await ping.SendPingAsync(IPAddress).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        if (echo)
        {
            await WriteLineAsync($"Address: {reply.Address}", cancellationToken).ConfigureAwait(false);
            await WriteLineAsync($"RoundTrip time: {reply.RoundtripTime}", cancellationToken).ConfigureAwait(false);
            await WriteLineAsync($"Time to live: {reply.Options?.Ttl}", cancellationToken).ConfigureAwait(false);
            await WriteLineAsync(
                $"Don't fragment: {reply.Options?.DontFragment}",
                cancellationToken).ConfigureAwait(false);
            await WriteLineAsync($"Buffer size: {reply.Buffer?.Length}", cancellationToken).ConfigureAwait(false);
            await WriteLineAsync($"Status: {reply.Status}", cancellationToken).ConfigureAwait(false);
        }

        return reply.Status == IPStatus.Success;
    }

    /// <summary>Gets the PLC tag.</summary>
    /// <param name="variable">The name.</param>
    /// <returns>A Tag.</returns>
    internal IPlcTag? GetPlcTag(string variable)
    {
        lock (_syncRoot)
        {
            if (_tagsByVariable.TryGetValue(variable, out var tag))
            {
                return tag;
            }
        }

        // Fallback lookup if not yet in the cache (should be rare)
        foreach (var candidate in Tags)
        {
            if (candidate.Variable == variable)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Tries to get the PLC tag by variable key.</summary>
    /// <param name="variable">The variable key.</param>
    /// <param name="tag">The resolved tag.</param>
    /// <returns>True when the tag is found; otherwise, false.</returns>
    internal bool TryGetPlcTag(string variable, out IPlcTag? tag)
    {
        lock (_syncRoot)
        {
            return _tagsByVariable.TryGetValue(variable, out tag);
        }
    }

    /// <summary>Determines whether [has tag group] [the specified tag group].</summary>
    /// <param name="tagGroup">The tag group.</param>
    /// <returns>
    ///   <c>true</c> if [has tag group] [the specified tag group]; otherwise, <c>false</c>.
    /// </returns>
    internal bool HasTagGroup(string tagGroup)
    {
        lock (_syncRoot)
        {
            return _tagList.ContainsKey(tagGroup);
        }
    }

    /// <summary>Gets the tag group.</summary>
    /// <param name="tagGroup">The tag group.</param>
    /// <returns>A Plc Tag Collection.</returns>
    internal PlcTagCollection GetTagGroup(string tagGroup)
    {
        lock (_syncRoot)
        {
            return _tagList[tagGroup];
        }
    }

    /// <summary>Adds the tag to group.</summary>
    /// <typeparam name="T">The tag type.</typeparam>
    /// <param name="variable">The key.</param>
    /// <param name="tagName">The name.</param>
    /// <param name="scanInterval">The scan interval.</param>
    /// <param name="tagGroup">The tag group.</param>
    /// <param name="scanEnabled">The scan state applied to the target group.</param>
    internal void AddTagToGroup<T>(
        string variable,
        string tagName,
        TimeSpan scanInterval,
        string tagGroup = "Default",
        bool scanEnabled = true)
    {
        IPlcTag? removedTag = null;
        IPlcTag tag;
        lock (_syncRoot)
        {
            if (_tagsByVariable.TryGetValue(variable, out removedTag))
            {
                PlcTagCollection? previousGroup = null;
                foreach (var candidate in _tagList.Values)
                {
                    foreach (var candidateTag in candidate.Tags)
                    {
                        if (!candidateTag.Equals(removedTag))
                        {
                            continue;
                        }

                        previousGroup = candidate;
                        break;
                    }

                    if (previousGroup is not null)
                    {
                        break;
                    }
                }

                previousGroup?.RemoveTag(removedTag);
                _ = _tagsByVariable.Remove(variable);
            }

            var group = _tagList.TryGetValue(tagGroup, out var existingGroup)
                ? existingGroup
                : CreateTagList(tagGroup, scanInterval, scanEnabled);
            group.ScanEnabled = scanEnabled;

            tag = group.CreateTagType<T>(variable, tagName);
            _tagsByVariable[variable] = tag; // fast future lookup
        }

        if (removedTag is not null)
        {
            _tagsRemoved.OnNext(removedTag);
        }

        _tagsAdded.OnNext(tag);
    }

    /// <summary>Removes a tag by variable name.</summary>
    /// <param name="variable">The variable name.</param>
    /// <returns>True when a tag was removed.</returns>
    internal bool RemoveTag(string variable)
    {
        IPlcTag? removedTag;
        lock (_syncRoot)
        {
            if (!_tagsByVariable.TryGetValue(variable, out removedTag))
            {
                return false;
            }

            PlcTagCollection? group = null;
            foreach (var candidate in _tagList.Values)
            {
                foreach (var candidateTag in candidate.Tags)
                {
                    if (!candidateTag.Equals(removedTag))
                    {
                        continue;
                    }

                    group = candidate;
                    break;
                }

                if (group is not null)
                {
                    break;
                }
            }

            group?.RemoveTag(removedTag);
            _ = _tagsByVariable.Remove(variable);
        }

        _tagsRemoved.OnNext(removedTag);
        return true;
    }

    /// <summary>Releases the PLC connection's managed and unmanaged resources.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Dispose() => ((IDisposable)this).Dispose();

    /// <summary>Bulk read across all groups.</summary>
    /// <returns>The read results.</returns>
    internal IReadOnlyList<PlcTagResult> ReadAll()
    {
        List<PlcTagCollection> groups;
        lock (_syncRoot)
        {
            groups = [.. _tagList.Values];
        }

        var resultCapacity = 0;
        foreach (var group in groups)
        {
            resultCapacity += group.Tags.Count;
        }

        var results = new List<PlcTagResult>(resultCapacity);
        foreach (var g in groups)
        {
            results.AddRange(g.Read());
        }

        return results;
    }

    /// <summary>Bulk write across all groups.</summary>
    /// <returns>The write results.</returns>
    internal IReadOnlyList<PlcTagResult> WriteAll()
    {
        List<PlcTagCollection> groups;
        lock (_syncRoot)
        {
            groups = [.. _tagList.Values];
        }

        var resultCapacity = 0;
        foreach (var group in groups)
        {
            resultCapacity += group.Tags.Count;
        }

        var results = new List<PlcTagResult>(resultCapacity);
        foreach (var g in groups)
        {
            results.AddRange(g.Write());
        }

        return results;
    }

    /// <summary>Async bulk read across all groups.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task producing the read results.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<IReadOnlyList<PlcTagResult>> ReadAllAsync(CancellationToken cancellationToken = default) =>
        Task.Run(ReadAll, cancellationToken);

    /// <summary>Async bulk write across all groups.</summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task producing the write results.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<IReadOnlyList<PlcTagResult>> WriteAllAsync(CancellationToken cancellationToken = default) =>
        Task.Run(WriteAll, cancellationToken);

    /// <summary>Reads selected tags using one asynchronous bulk dispatch.</summary>
    /// <param name="variables">The variables to read.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The read results in input order for variables that exist.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<IReadOnlyList<PlcTagResult>> ReadManyAsync(
        IReadOnlyCollection<string> variables,
        CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<PlcTagResult>>(
            () => OperateMany(variables, static tag => tag.Read()),
            cancellationToken);

    /// <summary>Writes selected tag values using one asynchronous bulk dispatch.</summary>
    /// <param name="values">Values keyed by variable name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The write results in enumeration order for variables that exist.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal Task<IReadOnlyList<PlcTagResult>> WriteManyAsync(
        IReadOnlyDictionary<string, object?> values,
        CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<PlcTagResult>>(
            () => OperateMany(
                values.Keys,
                tag =>
                {
                    var autoWriteValue = AutoWriteValue;
                    AutoWriteValue = false;
                    try
                    {
                        tag.Value = values[tag.Variable];
                        return tag.Write();
                    }
                    finally
                    {
                        AutoWriteValue = autoWriteValue;
                    }
                }),
            cancellationToken);

    /// <summary>Runs an operation for a stable snapshot of selected variables.</summary>
    /// <param name="variables">The variables to resolve.</param>
    /// <param name="operation">The operation to run.</param>
    /// <returns>The operation results.</returns>
    private PlcTagResult[] OperateMany(
        IEnumerable<string> variables,
        Func<IPlcTag, PlcTagResult> operation)
    {
        IPlcTag[] tags;
        lock (_syncRoot)
        {
            var resolvedTags = new List<IPlcTag>();
            foreach (var variable in variables)
            {
                if (_tagsByVariable.TryGetValue(variable, out var tag))
                {
                    resolvedTags.Add(tag);
                }
            }

            tags = [.. resolvedTags];
        }

        var results = new PlcTagResult[tags.Length];
        for (var index = 0; index < tags.Length; index++)
        {
            results[index] = operation(tags[index]);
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

        if (!disposing)
        {
            return;
        }

        foreach (var group in _tagList.Values)
        {
            group.Dispose();
        }

        _tagList.Clear();
        _tagsByVariable.Clear();
        _cachedTagCollections = null;
        _ping?.Dispose();

        _tagsAdded.OnCompleted();
        _tagsRemoved.OnCompleted();
        _tagsAdded.Dispose();
        _tagsRemoved.Dispose();
    }

    void IDisposable.Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
