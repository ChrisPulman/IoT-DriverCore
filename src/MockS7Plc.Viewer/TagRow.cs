// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using IoT.Driver.S7PlcRx.Symbolic;
using ReactiveUI;

namespace IoT.Driver.MockS7Plc.Viewer;

/// <summary>A browsed symbolic tag and its latest sample.</summary>
/// <param name="symbol">The symbolic declaration.</param>
internal sealed class TagRow(S7Symbol symbol) : ReactiveObject
{
    /// <summary>The Siemens STRING soft datatype.</summary>
    private const uint StringSoftType = 19;

    /// <summary>The most recent scalar from the PLC.</summary>
    private object? _sample;

    /// <summary>Gets the exact PLC path.</summary>
    public string Path => symbol.Path;

    /// <summary>Gets the symbolic datatype.</summary>
    public string DataType
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = DescribeType(symbol);

    /// <summary>Gets the displayed value.</summary>
    public string Value
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "—";

    /// <summary>Gets the latest read status.</summary>
    public string Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = "Waiting";

    /// <summary>Gets whether the symbol uses S7 string encoding.</summary>
    internal bool IsText => symbol.MaximumStringLength > 0;

    /// <summary>Gets whether the browse metadata denies writes.</summary>
    internal bool IsReadOnly => symbol.IsReadOnly || !symbol.IsAccessible;

    /// <summary>Gets whether the symbol has a live editable scalar.</summary>
    internal bool CanWrite => !IsReadOnly && _sample is not null;

    /// <summary>Applies one scalar read result.</summary>
    /// <param name="result">The wire result.</param>
    internal void Update(S7SymbolicReadResult result)
    {
        if (!result.IsSuccess || result.Value is not { } wire)
        {
            SetUnavailable($"S7 error 0x{result.ErrorCode:X}");
            return;
        }

        DataType = wire.DataType.ToString();
        if (wire.Flags == 0 && wire.Value is IConvertible value)
        {
            Update(value);
            return;
        }

        SetUnavailable("Unsupported value");
    }

    /// <summary>Applies a decoded scalar value.</summary>
    /// <param name="value">The current PLC value.</param>
    internal void Update(object value)
    {
        _sample = value;
        Value = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        Status = IsReadOnly ? "Read-only" : "Live";
    }

    /// <summary>Clears the value when the PLC cannot supply a fresh result.</summary>
    /// <param name="status">The reason the value is unavailable.</param>
    internal void SetUnavailable(string status)
    {
        _sample = null;
        Status = status;
        Value = "—";
    }

    /// <summary>Converts editor text to the CLR type used by the symbolic client.</summary>
    /// <param name="text">The requested value.</param>
    /// <returns>The parsed value.</returns>
    /// <exception cref="InvalidOperationException">The tag is currently unavailable for writes.</exception>
    /// <exception cref="FormatException">The input represents a non-finite number.</exception>
    internal object ParseWrite(string text)
    {
        if (!CanWrite)
        {
            throw new InvalidOperationException("Wait for a live value on a writable tag.");
        }

        if (_sample is string)
        {
            ValidateText(text);
            return text;
        }

        var trimmed = text.Trim();
        if (_sample is bool && trimmed is "0" or "1")
        {
            return trimmed == "1";
        }

        var value = Convert.ChangeType(trimmed, _sample!.GetType(), CultureInfo.InvariantCulture);
        if (IsNonFinite(value))
        {
            throw new FormatException("Enter a finite numeric value.");
        }

        return value;
    }

    /// <summary>Compares a requested value with the last live sample.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the values match.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool Matches(object value) => Equals(_sample, value);

    /// <summary>Names string types before the first read.</summary>
    /// <param name="symbol">The browsed declaration.</param>
    /// <returns>The initial datatype label.</returns>
    private static string DescribeType(S7Symbol symbol)
    {
        if (symbol.MaximumStringLength == 0)
        {
            return "—";
        }

        return symbol.SoftDataType == StringSoftType ? "String" : "WString";
    }

    /// <summary>Checks whether an input represents NaN or infinity.</summary>
    /// <param name="value">The parsed value.</param>
    /// <returns>Whether the value is non-finite.</returns>
    private static bool IsNonFinite(object value) => value switch
    {
        float single => !float.IsFinite(single),
        double real => !double.IsFinite(real),
        _ => false,
    };

    /// <summary>Checks the string against its browsed PLC capacity.</summary>
    /// <param name="text">The string to validate.</param>
    /// <exception cref="FormatException">The string cannot be written to this tag.</exception>
    private void ValidateText(string text)
    {
        if (text.Contains('\0') || (symbol.MaximumStringLength > 0 && text.Length > symbol.MaximumStringLength))
        {
            throw new FormatException("The text exceeds the tag capacity or includes a null character.");
        }
    }
}
