// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
using IoT.Driver.S7PlcRx.Reactive.Enums;
#else
using IoT.Driver.S7PlcRx.Enums;
#endif

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.PlcTypes;
#else
namespace IoT.Driver.S7PlcRx.PlcTypes;
#endif

/// <summary>Maps a member to an S7 string with a reserved length.</summary>
/// <remarks>Apply this attribute to a field or property to indicate how it should be represented as an S7 string
/// in communication with Siemens S7 PLCs. The attribute defines both the S7 string type and the reserved length, which
/// are used for serialization and deserialization. Only one instance of this attribute can be applied to a given field
/// or property.</remarks>
[System.Diagnostics.DebuggerDisplay("S7StringAttribute: {Type}")]
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
public sealed class S7StringAttribute : Attribute
{
    /// <summary>The S7 string header width in bytes.</summary>
    private const int StringHeaderLengthInBytes = 2;

    /// <summary>The S7 wide-string header width in bytes.</summary>
    private const int WideStringHeaderLengthInBytes = 4;

    /// <summary>The encoded width of one UTF-16 character.</summary>
    private const int WideCharacterLengthInBytes = 2;

    /// <summary>Initializes a new instance of the <see cref="S7StringAttribute"/> class.</summary>
    /// <param name="type">The type of S7 string to use. Must be a defined value of the S7StringType
    /// enumeration.</param>
    /// <param name="reservedLength">The reserved length for the string. Specifies the maximum number of
    /// characters the string can hold.</param>
    /// <exception cref="ArgumentException">Thrown if the specified type is not a valid value of the
    /// S7StringType enumeration.</exception>
    public S7StringAttribute(S7StringType type, int reservedLength)
    {
        if (type == S7StringType.None || !Enum.IsDefined(type))
        {
            throw new ArgumentException("Please use a valid value for the string type");
        }

        Type = type;
        ReservedLength = reservedLength;
    }

    /// <summary>Gets the type of the S7 string represented by this instance.</summary>
    public S7StringType Type { get; }

    /// <summary>Gets the number of characters reserved for the value.</summary>
    public int ReservedLength { get; }

    /// <summary>Gets the total bytes reserved for the string.</summary>
    /// <remarks>The reserved length in bytes depends on the string type. For S7String, the value includes 2
    /// bytes for header information; for S7WString, it includes 4 bytes for header information and accounts for UTF-16
    /// encoding. This value is typically used to allocate buffers or validate data boundaries when working with S7
    /// string types.</remarks>
    public int ReservedLengthInBytes => Type == S7StringType.S7String
        ? ReservedLength + StringHeaderLengthInBytes
        : (ReservedLength * WideCharacterLengthInBytes) + WideStringHeaderLengthInBytes;
}
