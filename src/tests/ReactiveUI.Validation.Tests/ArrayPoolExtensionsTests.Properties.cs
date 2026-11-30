// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using CsCheck;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="ArrayPoolExtensions"/>.</summary>
public partial class ArrayPoolExtensionsTests
{
    /// <summary>The largest array size generated.</summary>
    private const int MaxSize = 300;

    /// <summary>Verifies that resizing preserves the leading items and yields an array of at least the requested size.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task ResizePreservesLeadingItems()
    {
        var generator = Gen.Select(Gen.Int[0, MaxSize], Gen.Int[0, MaxSize], Gen.Bool);

        await generator.SampleAsync(static async (oldSize, newSize, clear) =>
        {
            var pool = ArrayPool<int>.Shared;
            var original = pool.Rent(oldSize);
            var originalLength = original.Length;
            for (var i = 0; i < originalLength; i++)
            {
                original[i] = i + 1;
            }

            var maybeArray = (int[]?)original;
            pool.Resize(ref maybeArray, newSize, clear);
            var array = maybeArray ?? throw new InvalidOperationException("Resize returned null.");

            var shared = Math.Min(originalLength, newSize);
            using (Assert.Multiple())
            {
                await Assert.That(array.Length).IsGreaterThanOrEqualTo(newSize);
                for (var i = 0; i < shared; i++)
                {
                    await Assert.That(array[i]).IsEqualTo(i + 1);
                }
            }

            pool.Return(array);
        });
    }

    /// <summary>Verifies that resizing to the current length keeps the same array.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task ResizeToCurrentLengthKeepsSameArray()
    {
        var generator = Gen.Int[1, MaxSize];

        await generator.SampleAsync(static async size =>
        {
            var pool = ArrayPool<int>.Shared;
            var original = pool.Rent(size);
            var array = (int[]?)original;

            pool.Resize(ref array, original.Length);

            await Assert.That(array).IsSameReferenceAs(original);
            pool.Return(original);
        });
    }

    /// <summary>Verifies that resizing a missing array rents one of at least the requested size.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task ResizeOfMissingArrayRentsAtLeastTheRequestedSize()
    {
        var generator = Gen.Int[0, MaxSize];

        await generator.SampleAsync(static async size =>
        {
            var pool = ArrayPool<int>.Shared;
            int[]? array = null;

            pool.Resize(ref array, size);

            using (Assert.Multiple())
            {
                await Assert.That(array).IsNotNull();
                await Assert.That(array!.Length).IsGreaterThanOrEqualTo(size);
            }

            pool.Return(array!);
        });
    }

    /// <summary>Verifies that a negative size is refused and leaves the array argument as it was.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task ResizeToNegativeSizeThrowsAndKeepsTheArray()
    {
        var generator = Gen.Select(Gen.Int[int.MinValue, -1], Gen.Bool);

        await generator.SampleAsync(static async (size, hasArray) =>
        {
            var pool = ArrayPool<int>.Shared;
            var original = hasArray ? pool.Rent(1) : null;
            var array = original;

            await Assert.That(() => pool.Resize(ref array, size)).Throws<ArgumentOutOfRangeException>();

            await Assert.That(ReferenceEquals(array, original)).IsTrue();
            if (original is not null)
            {
                pool.Return(original);
            }
        });
    }
}
