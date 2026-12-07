// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace IoT.Driver.ModbusRx.UnitTests.Testing;

/// <summary>Provides legacy assertion entry points backed by TUnit.</summary>
internal static class Assert
{
    /// <summary>Asserts that <paramref name="expected"/> equals <paramref name="actual"/>; enumerables are sequence-compared.</summary>
    /// <typeparam name="T">The type of both values.</typeparam>
    /// <param name="expected">The expected value.</param>
    /// <param name="actual">The actual value.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task Equal<T>(T expected, T actual) =>
        Verify(
        expected is not string && expected is IEnumerable left && actual is IEnumerable right
            ? SequenceEqual(left, right)
            : EqualityComparer<T>.Default.Equals(expected, actual));

    /// <summary>Asserts that <paramref name="expected"/> sequence-equals <paramref name="actual"/>; strings are ordinal-compared.</summary>
    /// <param name="expected">The expected collection.</param>
    /// <param name="actual">The actual collection.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task Equal(IEnumerable expected, IEnumerable actual) =>
        Verify(
        expected is string left && actual is string right
            ? string.Equals(left, right, StringComparison.Ordinal)
            : SequenceEqual(expected, actual));

    /// <summary>Asserts that <paramref name="unexpected"/> does not equal <paramref name="actual"/>.</summary>
    /// <typeparam name="T">The type of both values.</typeparam>
    /// <param name="unexpected">The value that should not be present.</param>
    /// <param name="actual">The actual value.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task NotEqual<T>(T unexpected, T actual) =>
        Verify(
        unexpected is not string && unexpected is IEnumerable left && actual is IEnumerable right
            ? !SequenceEqual(left, right)
            : !EqualityComparer<T>.Default.Equals(unexpected, actual));

    /// <summary>Asserts that <paramref name="condition"/> is <c>true</c>.</summary>
    /// <param name="condition">The condition to evaluate.</param>
    /// <param name="message">An optional failure message.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task True(bool condition, string? message = null) => Verify(condition, message);

    /// <summary>Asserts that <paramref name="condition"/> is <c>false</c>.</summary>
    /// <param name="condition">The condition to evaluate.</param>
    /// <param name="message">An optional failure message.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task False(bool condition, string? message = null) => Verify(!condition, message);

    /// <summary>Asserts that <paramref name="value"/> is not <c>null</c> and returns it.</summary>
    /// <typeparam name="T">The reference type being tested.</typeparam>
    /// <param name="value">The value to test.</param>
    /// <returns>The non-null value.</returns>
    internal static async Task<T> NotNull<T>(T? value)
        where T : class
    {
        await Verify(value is not null);
        return value!;
    }

    /// <summary>Asserts that <paramref name="value"/> is <c>null</c>.</summary>
    /// <typeparam name="T">The reference type being tested.</typeparam>
    /// <param name="value">The value to test.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task Null<T>(T? value)
        where T : class => Verify(value is null);

    /// <summary>Asserts that <paramref name="obj"/> is of type <typeparamref name="T"/> and returns the cast result.</summary>
    /// <typeparam name="T">The expected type.</typeparam>
    /// <param name="obj">The object to test.</param>
    /// <returns>The object cast to <typeparamref name="T"/>.</returns>
    internal static async Task<T> IsType<T>(object? obj)
    {
        await Verify(obj is T);
        return (T)obj!;
    }

    /// <summary>Asserts that <paramref name="collection"/> contains exactly one element and returns it.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="collection">The collection to test.</param>
    /// <returns>The single element.</returns>
    internal static async Task<T> Single<T>(IEnumerable<T> collection)
    {
        var list = new List<T>(collection);
        await Verify(list.Count == 1);
        return list[0];
    }

    /// <summary>Asserts that <paramref name="collection"/> is empty.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="collection">The collection to test.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task Empty<T>(IEnumerable<T>? collection) => Verify(collection?.Any() != true);

    /// <summary>Asserts that <paramref name="collection"/> has at least one element.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="collection">The collection to test.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task NotEmpty<T>(IEnumerable<T>? collection) => Verify(collection?.Any() == true);

    /// <summary>Asserts that <paramref name="collection"/> does not contain <paramref name="item"/>.</summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="item">The item that must not be present.</param>
    /// <param name="collection">The collection to test.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task DoesNotContain<T>(T item, IEnumerable<T>? collection) => Verify(collection?.Contains(item) != true);

    /// <summary>Asserts that <paramref name="expected"/> and <paramref name="actual"/> are the same reference.</summary>
    /// <param name="expected">The expected object reference.</param>
    /// <param name="actual">The actual object reference.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Task Same(object? expected, object? actual) => Verify(ReferenceEquals(expected, actual));

    /// <summary>Asserts that <paramref name="action"/> throws <typeparamref name="T"/> and returns the caught exception.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The action that should throw.</param>
    /// <returns>The caught exception.</returns>
    internal static async Task<T> Throws<T>(Action action)
        where T : Exception
    {
        Exception? caught = null;
        try
        {
            action();
        }
        catch (Exception exception)
        {
            caught = exception;
        }

        await Verify(caught is T);
        return (T)caught!;
    }

    /// <summary>Asserts that <paramref name="action"/> throws an exception of the runtime <paramref name="exceptionType"/> and returns it.</summary>
    /// <param name="exceptionType">The expected exception type checked at runtime.</param>
    /// <param name="action">The action that should throw.</param>
    /// <returns>The caught exception.</returns>
    internal static async Task<Exception> Throws(Type exceptionType, Action action)
    {
        Exception? caught = null;
        try
        {
            action();
        }
        catch (Exception exception)
        {
            caught = exception;
        }

        await Verify(caught is not null && exceptionType.IsInstanceOfType(caught));
        return caught!;
    }

    /// <summary>Asserts that <paramref name="action"/> asynchronously throws <typeparamref name="T"/> and returns the caught exception.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The async action that should throw.</param>
    /// <returns>A task that resolves to the caught exception.</returns>
    internal static async Task<T> ThrowsAsync<T>(Func<Task> action)
        where T : Exception
    {
        Exception? caught = null;
        try
        {
            await action().ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            caught = exception;
        }

        await TUnit.Assertions.Assert.That(caught is T).IsTrue();
        return (T)caught!;
    }

    /// <summary>Verifies a legacy assertion through TUnit.</summary>
    /// <param name="condition">The expected condition.</param>
    /// <param name="message">The optional failure explanation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static async Task Verify(bool condition, string? message = null) =>
        await TUnit.Assertions.Assert.That(condition).IsTrue().Because(message ?? "Legacy assertion failed.");

    /// <summary>Compares ordered elements without materializing either sequence.</summary>
    /// <param name="left">The first sequence.</param>
    /// <param name="right">The second sequence.</param>
    /// <returns>Whether each corresponding element is equal.</returns>
    private static bool SequenceEqual(IEnumerable left, IEnumerable right)
    {
        var first = left.GetEnumerator();
        var second = right.GetEnumerator();
        try
        {
            while (first.MoveNext())
            {
                if (!second.MoveNext() || !Equals(first.Current, second.Current))
                {
                    return false;
                }
            }

            return !second.MoveNext();
        }
        finally
        {
            (first as IDisposable)?.Dispose();
            (second as IDisposable)?.Dispose();
        }
    }
}
