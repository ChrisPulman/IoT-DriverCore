// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace IoT.Driver.S7PlcRx.Reactive.Enums;
#else
namespace IoT.Driver.S7PlcRx.Enums;
#endif

/// <summary>Specifies a supported Siemens S7 variable type.</summary>
/// <remarks>This enumeration defines the various data types that can be used when reading from or writing to a
/// Siemens S7 programmable logic controller (PLC). The types correspond to standard S7 and IEC data formats, including
/// bit, byte, word, double word, integer, floating-point, string, timer, counter, and date/time representations. Some
/// types, such as S7String and S7WString, represent variable-length string formats specific to the S7 protocol. The
/// Time member is serialized as an S7 DInt and deserialized as a C# TimeSpan.</remarks>
internal enum VarType
{
    /// <summary>Represents a single binary digit, which can have a value of 0 or 1.</summary>
    Bit = 0,

    /// <summary>Represents an 8-bit unsigned integer.</summary>
    /// <remarks>The Byte type provides methods to compare, convert, and format 8-bit unsigned integer values.
    /// It is not CLS-compliant. The range of a Byte is 0 to 255. Use Byte when you need to store small, non-negative
    /// integer values.</remarks>
    Byte = 1,

    /// <summary>Represents a single word in a text or document.</summary>
    Word = 2,

    /// <summary>Represents a 32-bit unsigned integer value, commonly referred to as a double word (DWORD).</summary>
    /// <remarks>This type is typically used for interoperability with native APIs or file formats that
    /// require 32-bit unsigned values. Use this type when working with data structures or protocols that specifically
    /// require a DWORD representation.</remarks>
    DWord = 3,

    /// <summary>Represents a 32-bit signed integer.</summary>
    Int = 4,

    /// <summary>Represents a double-width integer value for high-precision arithmetic operations.</summary>
    /// <remarks>Use this type when calculations require greater range or precision than standard integer
    /// types provide. The specific behavior and supported operations depend on the implementation of this
    /// type.</remarks>
    DInt = 5,

    /// <summary>Represents a real number value.</summary>
    Real = 6,

    /// <summary>Represents a double-precision floating-point value.</summary>
    LReal = 7,

    /// <summary>Represents text as a sequence of Unicode characters.</summary>
    /// <remarks>The String class provides methods for comparing, searching, and manipulating strings. String
    /// objects are immutable; any operation that appears to modify a string actually returns a new string instance.
    /// This class is commonly used for storing and processing textual data in .NET applications.</remarks>
    String = 8,

    /// <summary>Represents a string encoded in the Siemens S7 PLC string format.</summary>
    /// <remarks>The S7 string format is commonly used for communication with Siemens S7 programmable logic
    /// controllers (PLCs). This type provides functionality for working with S7-formatted strings, which may include
    /// length prefixes and specific encoding requirements. Use this type when reading from or writing to S7 PLC data
    /// blocks that store string values.</remarks>
    S7String = 9,

    /// <summary>Represents a Siemens S7 wide (Unicode) string value used for communication with S7 PLCs.</summary>
    /// <remarks>S7WString is typically used to encode and decode wide-character strings when interacting with
    /// Siemens S7 programmable logic controllers (PLCs). The format supports Unicode characters and is commonly used
    /// for internationalization or when non-ASCII characters are required in PLC data exchange.</remarks>
    S7WString = 10,

    /// <summary>Represents a timer that executes a callback method at specified intervals.</summary>
    /// <remarks>The Timer class is typically used to perform recurring operations at regular time intervals.
    /// It can be used for scheduling tasks, periodic polling, or implementing timeouts. Timers are not guaranteed to
    /// execute callbacks precisely on schedule, especially under heavy system load or if the callback takes a long time
    /// to execute. Thread safety and callback execution context may vary depending on the specific Timer
    /// implementation.</remarks>
    Timer = 11,

    /// <summary>Represents a PLC counter.</summary>
    Counter = 12,

    /// <summary>Represents an instant in time, typically expressed as a date and time of day.</summary>
    /// <remarks>A DateTime value is measured in 100-nanosecond units called ticks, and can represent dates
    /// and times ranging from 12:00:00 midnight, January 1, 0001 to 11:59:59 PM, December 31, 9999. DateTime supports
    /// both date and time arithmetic, and can represent values in either the local time zone, Coordinated Universal
    /// Time (UTC), or as unspecified. Use the Kind property to determine or specify the time zone context of a DateTime
    /// value.</remarks>
    DateTime = 13,

    /// <summary>IEC date (legacy) variable type.</summary>
    Date = 14,

    /// <summary>Represents an extended Siemens S7 date and time value.</summary>
    /// <remarks>Use this type when the standard <see cref="DateTime"/> does not provide sufficient range or
    /// precision for your application's requirements. The specific behavior and capabilities may vary depending on the
    /// implementation.</remarks>
    DateTimeLong = 15,

    /// <summary>S7 TIME variable type - serialized as S7 DInt and deserialized as C# TimeSpan.</summary>
    Time = 16,
}
