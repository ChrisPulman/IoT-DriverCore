// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.IO;
using IoT.Driver.TwinCATRx.Core;
using Microsoft.CodeAnalysis;

namespace IoT.Driver.TwinCATRx.Tests.Core;

/// <summary>Tests for the C# language service.</summary>
public class CSharpLanguageTests
{
    /// <summary>Verifies parsing source through the language service.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ParseText_Returns_Syntax_TreeAsync()
    {
        var service = new CSharpLanguage();
        var tree = service.ParseText("class Sample { }", SourceCodeKind.Regular);

        var text = await tree.GetTextAsync();
        await TUnitAssert.That(text.ToString()).Contains("Sample");
    }

    /// <summary>Verifies compilation creation through the language service.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CreateLibraryCompilation_Returns_Debug_And_Release_CompilationsAsync()
    {
        var service = new CSharpLanguage();
        var debugCompilation = service.CreateLibraryCompilation("DebugAssembly", false);
        var releaseCompilation = service.CreateLibraryCompilation("ReleaseAssembly", true);

        await TUnitAssert.That(debugCompilation.AssemblyName).IsEqualTo("DebugAssembly");
        await TUnitAssert.That(releaseCompilation.AssemblyName).IsEqualTo("ReleaseAssembly");
    }

    /// <summary>Verifies assembly creation fails for invalid source.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CreateAssembly_Returns_False_For_Invalid_SourceAsync()
    {
        var assemblyPath = Path.Combine(Path.GetTempPath(), $"TwinCATRx_{Guid.NewGuid()}.dll");
        try
        {
            var result = CSharpLanguage.CreateAssembly("public sealed class Broken {", assemblyPath);

            await TUnitAssert.That(result).IsFalse();
        }
        finally
        {
            if (File.Exists(assemblyPath))
            {
                File.Delete(assemblyPath);
            }
        }
    }

    /// <summary>Verifies assembly creation fails for blank output path.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task CreateAssembly_Returns_False_For_Blank_PathAsync()
    {
        var result = CSharpLanguage.CreateAssembly("public sealed class ValidType { }", string.Empty);

        await TUnitAssert.That(result).IsFalse();
    }
}
