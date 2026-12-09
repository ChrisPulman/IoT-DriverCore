// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace IoT.Driver.S7PlcRx.Simulator.Symbolic;

/// <summary>Supported PLC soft datatype identifiers used by browse metadata.</summary>
internal enum PlcSoftType : uint
{
    /// <summary>The Bool PLC datatype.</summary>
    Bool = 1,

    /// <summary>The Byte PLC datatype.</summary>
    Byte = 2,

    /// <summary>The Word PLC datatype.</summary>
    Word = 4,

    /// <summary>The Int PLC datatype.</summary>
    Int = 5,

    /// <summary>The DWord PLC datatype.</summary>
    DWord = 6,

    /// <summary>The DInt PLC datatype.</summary>
    DInt = 7,

    /// <summary>The Real PLC datatype.</summary>
    Real = 8,

    /// <summary>The Struct PLC datatype.</summary>
    Struct = 17,

    /// <summary>The STRING PLC datatype.</summary>
    String = 19,

    /// <summary>The LReal PLC datatype.</summary>
    LReal = 48,

    /// <summary>The ULInt PLC datatype.</summary>
    ULInt = 49,

    /// <summary>The LInt PLC datatype.</summary>
    LInt = 50,

    /// <summary>The LWord PLC datatype.</summary>
    LWord = 51,

    /// <summary>The USInt PLC datatype.</summary>
    USInt = 52,

    /// <summary>The UInt PLC datatype.</summary>
    UInt = 53,

    /// <summary>The UDInt PLC datatype.</summary>
    UDInt = 54,

    /// <summary>The SInt PLC datatype.</summary>
    SInt = 55,

    /// <summary>The WString PLC datatype.</summary>
    WString = 62,
}
