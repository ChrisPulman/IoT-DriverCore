// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using IoT.Driver.S7PlcRx.Symbolic;
using ReactiveUI;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>Tracks browsing, filtering, and writes for one PLC profile.</summary>
internal sealed partial class PlcConnectionViewModel
{
    /// <summary>The maximum number of tag samples refreshed together.</summary>
    private const int PageSize = 32;

    /// <summary>The current symbol catalog.</summary>
    private TagRow[] _allTags = [];

    /// <summary>The symbols matching this profile's search.</summary>
    private TagRow[] _matchingTags = [];

    /// <summary>The zero-based page index.</summary>
    private int _page;

    /// <summary>Gets or sets the path filter for this PLC.</summary>
    public string SearchText
    {
        get => field;
        set
        {
            if (string.Equals(field, value, StringComparison.Ordinal))
            {
                return;
            }

            _ = this.RaiseAndSetIfChanged(ref field, value);
            if (IsConnected)
            {
                ApplyFilter();
            }
        }
    } = string.Empty;

    /// <summary>Gets this connection's visible symbols.</summary>
    public TagRow[] VisibleTags
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Gets or sets the selected tag for this connection.</summary>
    public TagRow? SelectedTag
    {
        get => field;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            _ = this.RaiseAndSetIfChanged(ref field, value);
            WriteValue = string.Empty;
            WriteStatus = string.Empty;
            UpdateTagControls();
        }
    }

    /// <summary>Gets the current page indication.</summary>
    public string PageText
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "No pages";

    /// <summary>Gets the exact path and current availability of the selected tag.</summary>
    public string SelectedTagDescription
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "No tag selected";

    /// <summary>Gets or sets the proposed write value.</summary>
    public string WriteValue
    {
        get => field;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets the most recent write or validation feedback.</summary>
    public string WriteStatus
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = string.Empty;

    /// <summary>Gets whether the selected tag can be written.</summary>
    public bool CanEditWrite
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets whether there is an earlier page.</summary>
    public bool CanShowPreviousPage
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets whether there is a later page.</summary>
    public bool CanShowNextPage
    {
        get => field;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Rebuilds the matching tag list and returns to the first page.</summary>
    private void ApplyFilter()
    {
        var filter = SearchText.Trim();
        _matchingTags = Array.FindAll(_allTags, tag => tag.Path.Contains(filter, StringComparison.OrdinalIgnoreCase));
        _page = 0;
        Summary = $"{_matchingTags.Length:N0} of {_allTags.Length:N0} tags";
        ShowPage();
    }

    /// <summary>Moves the rows and poller to the preceding page.</summary>
    private void ShowPreviousPage()
    {
        _page--;
        ShowPage();
    }

    /// <summary>Moves the rows and poller to the following page.</summary>
    private void ShowNextPage()
    {
        _page++;
        ShowPage();
    }

    /// <summary>Replaces the visible page and invalidates old samples.</summary>
    private void ShowPage()
    {
        var start = _page * PageSize;
        var page = _matchingTags[start..Math.Min(start + PageSize, _matchingTags.Length)];
        foreach (var tag in page)
        {
            tag.SetUnavailable("Waiting");
        }

        SelectedTag = null;
        VisibleTags = page;
        var pageCount = (_matchingTags.Length + PageSize - 1) / PageSize;
        PageText = pageCount == 0 ? "No pages" : $"Page {_page + 1:N0} of {pageCount:N0}";
        UpdateControls();
    }

    /// <summary>Updates the tag editor and paging commands after selection or sampling changes.</summary>
    private void UpdateTagControls()
    {
        var canBrowse = IsConnected && !IsWriting && !_disposed;
        var tag = SelectedTag;
        SelectedTagDescription = tag is null ? "No tag selected" : $"{tag.Path}\n{tag.DataType} · {tag.Status}";
        CanEditWrite = canBrowse && tag is { CanWrite: true };
        CanShowPreviousPage = canBrowse && _page > 0;
        CanShowNextPage = canBrowse && (_page + 1) * PageSize < _matchingTags.Length;
    }

    /// <summary>Sends an intentional write to the profile and tag captured at invocation.</summary>
    /// <returns>The write and readback operation.</returns>
    private async Task WriteAsync()
    {
        if (!CanEditWrite || _session is not { } session || SelectedTag is not { } tag)
        {
            return;
        }

        var input = WriteValue;
        IsWriting = true;
        UpdateControls();
        try
        {
            await CompleteWriteAsync(session, tag, input);
        }
        catch (Exception exception) when (IsConnectionFailure(exception))
        {
            if (_session == session)
            {
                tag.SetUnavailable("Awaiting fresh read");
                var error = exception is S7SymbolicException { ErrorCode: not 0 } plcError
                    ? $"S7 error 0x{plcError.ErrorCode:X}."
                    : exception.Message;
                WriteStatus = $"Write could not be verified. Check the live value before trying again. {error}";
            }
        }
        finally
        {
            IsWriting = false;
            UpdateControls();
        }
    }

    /// <summary>Lets the current read finish before parsing and writing the captured tag.</summary>
    /// <param name="session">The originally selected PLC client.</param>
    /// <param name="tag">The originally selected tag.</param>
    /// <param name="input">The submitted editor text.</param>
    /// <returns>The write and verification operation, if a value was sent.</returns>
    private async Task CompleteWriteAsync(ViewerSession session, TagRow tag, string input)
    {
        await _refresh;
        if (_session != session || _disposed || ParseWrite(tag, input) is not { } value)
        {
            return;
        }

        await session.WriteAsync(tag, value);
        await session.ReadPageAsync([tag]);
        if (_session == session)
        {
            ReportReadback(tag, value);
        }
    }

    /// <summary>Checks editor input before sending a PLC request.</summary>
    /// <param name="tag">The captured tag.</param>
    /// <param name="input">The submitted editor text.</param>
    /// <returns>The parsed value or null after reporting a validation error.</returns>
    private object? ParseWrite(TagRow tag, string input)
    {
        try
        {
            return tag.ParseWrite(input);
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or InvalidOperationException)
        {
            WriteStatus = $"Enter a valid {tag.DataType} value. {exception.Message}";
            return null;
        }
    }

    /// <summary>Reports the result of the follow-up read after an acknowledged write.</summary>
    /// <param name="tag">The tag that was written.</param>
    /// <param name="value">The value that was sent.</param>
    private void ReportReadback(TagRow tag, object value)
    {
        if (tag.Matches(value))
        {
            WriteStatus = "Write acknowledged and verified by readback.";
            return;
        }

        WriteStatus = tag.CanWrite
            ? $"Write acknowledged. The live value is {tag.Value}."
            : "Write acknowledged. The readback is unavailable.";
    }
}
