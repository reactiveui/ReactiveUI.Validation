// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using TUnit.Assertions.Enums;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="ReadOnlyDisposableCollection{T}"/>.</summary>
public partial class InternalCollectionTests
{
    /// <summary>The largest generated list length.</summary>
    private const int MaxItems = 30;

    /// <summary>Verifies that the collection holds a snapshot of the source that later changes to the source do not alter.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task SnapshotIsNotChangedByLaterChangesToTheSource()
    {
        var generator = Gen.Select(Gen.Int.List[0, MaxItems], Gen.Int[0, 2], Gen.Int);

        await generator.SampleAsync(static async (source, change, value) =>
        {
            var expected = source.ToArray();
            using var collection = new ReadOnlyDisposableCollection<int>(source);

            switch (change)
            {
                case 0:
                {
                    source.Add(value);
                    break;
                }

                case 1:
                {
                    source.Clear();
                    break;
                }

                default:
                {
                    source.Insert(0, value);
                    break;
                }
            }

            using (Assert.Multiple())
            {
                await Assert.That(collection.Count).IsEqualTo(expected.Length);
                await Assert.That(collection.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
            }
        });
    }

    /// <summary>Verifies that disposing any number of times never throws and leaves the snapshot readable.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DisposingRepeatedlyNeverThrowsAndKeepsTheSnapshot()
    {
        var generator = Gen.Select(Gen.Int.List[0, MaxItems], Gen.Int[1, 4]);

        await generator.SampleAsync(static async (source, disposals) =>
        {
            var expected = source.ToArray();
            var collection = new ReadOnlyDisposableCollection<int>(source);

            for (var i = 0; i < disposals; i++)
            {
                await Assert.That(() => collection.Dispose()).ThrowsNothing();
            }

            using (Assert.Multiple())
            {
                await Assert.That(collection.Count).IsEqualTo(expected.Length);
                await Assert.That(collection.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
            }
        });
    }
}
