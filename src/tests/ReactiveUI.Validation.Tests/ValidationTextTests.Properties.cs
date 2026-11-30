// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Runtime.CompilerServices;
using CsCheck;
using TUnit.Assertions.Enums;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="ValidationText"/>.</summary>
public partial class ValidationTextTests
{
    /// <summary>The largest generated array length, large enough to cross the pooled array bucket sizes.</summary>
    private const int MaxItems = 40;

    /// <summary>The probability that a generated string is null.</summary>
    private const double NullFraction = 0.3;

    /// <summary>Verifies that creating from a params array keeps the non-null items, in order.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CreateFromArrayKeepsNonNullItemsInOrder()
    {
        var generator = NullableStringArrays();

        await generator.SampleAsync(static async items =>
        {
            var expected = items.OfType<string>().ToArray();

            var text = ValidationText.Create(items);

            using (Assert.Multiple())
            {
                await Assert.That(text.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
                await Assert.That(text.Count).IsEqualTo(expected.Length);
            }
        });
    }

    /// <summary>Verifies that the created text is not affected by later pool reuse of the same array sizes.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CreateFromArrayIsStableAfterPoolReuse()
    {
        var generator = NullableStringArrays();

        await generator.SampleAsync(static async items =>
        {
            var expected = items.OfType<string>().ToArray();
            var text = ValidationText.Create(items);

            // Rent and dirty an array of the size the text could have been built from.
            var rented = ArrayPool<string>.Shared.Rent(items.Length);
            Array.Fill(rented, "dirty");
            ArrayPool<string>.Shared.Return(rented, clearArray: true);

            await Assert.That(text.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
        });
    }

    /// <summary>Verifies that creating from a string sequence skips nulls and keeps order.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CreateFromStringSequenceKeepsNonNullItemsInOrder()
    {
        var generator = NullableStringArrays();

        await generator.SampleAsync(static async items =>
        {
            var expected = items.OfType<string>().ToArray();

            var text = ValidationText.Create((IEnumerable<string?>)items.ToList());

            await Assert.That(text.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
        });
    }

    /// <summary>Verifies that creating from several texts flattens them in order.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CreateFromTextsFlattensInOrder()
    {
        var generator = NullableStringArrays().Array[0, 5];

        await generator.SampleAsync(static async groups =>
        {
            var texts = new List<IValidationText>();
            foreach (var group in groups)
            {
                texts.Add(ValidationText.Create(group));
            }

            var expected = groups.SelectMany(static group => group.OfType<string>()).ToArray();

            var combined = ValidationText.Create((IEnumerable<IValidationText>)texts);

            await Assert.That(combined.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
        });
    }

    /// <summary>Verifies that creating from a single string is empty only for null and wraps anything else.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CreateFromSingleStringWrapsNonNull()
    {
        var generator = NullableStrings();

        await generator.SampleAsync(static async item =>
        {
            var text = ValidationText.Create(item);

            using (Assert.Multiple())
            {
                await Assert.That(text.Count).IsEqualTo(item is null ? 0 : 1);
                await Assert.That(text.ToSingleLine()).IsEqualTo(item ?? string.Empty);
            }
        });
    }

    /// <summary>Verifies that the single line text equals the items joined by the separator, and that the indexer matches the items.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task ToSingleLineJoinsItemsWithSeparator()
    {
        var generator = Gen.Select(NullableStringArrays(), Gen.String[0, 3]);

        await generator.SampleAsync(static async (items, separator) =>
        {
            var expected = items.OfType<string>().ToArray();

            var text = ValidationText.Create(items);

            using (Assert.Multiple())
            {
                await Assert.That(text.ToSingleLine(separator)).IsEqualTo(string.Join(separator, expected));
                for (var i = 0; i < text.Count; i++)
                {
                    await Assert.That(text[i]).IsEqualTo(expected[i]);
                }
            }
        });
    }

    /// <summary>Verifies that an out of range index is refused for single item texts.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task SingleItemIndexerRefusesOutOfRangeIndex()
    {
        var generator = Gen.Int.Where(static index => index != 0);

        await generator.SampleAsync(static async index =>
        {
            var text = ValidationText.Create("item");

            await Assert.That(() => text[index]).Throws<ArgumentOutOfRangeException>();
        });
    }

    /// <summary>Verifies that copying a list yields the leading items of that list.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CopyListKeepsLeadingItems()
    {
        var generator = Gen.Select(Gen.String.Array[0, MaxItems], Gen.Int[0, MaxItems]);

        await generator.SampleAsync(static async (items, take) =>
        {
            var count = Math.Min(take, items.Length);

            var copy = ValidationText.CopyList(items.ToList(), count);

            await Assert.That(copy).IsEquivalentTo(items.Take(count), CollectionOrdering.Matching);
        });
    }

    /// <summary>Verifies that text built from a list or array and a count keeps the leading items, uses the shared singletons and owns its items.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CreateValidationTextKeepsTheLeadingItemsAndOwnsThem()
    {
        var generator = Gen.Select(Gen.String[0, 3].Array[0, MaxItems], Gen.Int[0, MaxItems], Gen.Bool);

        await generator.SampleAsync(static async (items, take, fromList) =>
        {
            var count = Math.Min(take, items.Length);
            var expected = items.Take(count).ToArray();
            IReadOnlyList<string> source = fromList ? items.ToList() : items.ToArray();

            var text = ValidationText.CreateValidationText(source, count);

            using (Assert.Multiple())
            {
                await Assert.That(text.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
                await Assert.That(count != 0 || ReferenceEquals(text, ValidationText.None)).IsTrue();
                await Assert.That(count != 1 || items[0].Length != 0 || ReferenceEquals(text, ValidationText.Empty)).IsTrue();
            }

            // A text built from fewer items than the source holds must not see later changes to the source.
            if (count > 1 && count < items.Length)
            {
                var changed = items.ToArray();
                var partial = ValidationText.CreateValidationText(changed, count);
                changed[0] = $"{changed[0]}mutated";

                await Assert.That(partial.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
            }
        });
    }

    /// <summary>Verifies that copying an array yields a new array holding the leading items.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CopyArrayIsANewArrayOfTheLeadingItems()
    {
        var generator = Gen.Select(Gen.String.Array[0, MaxItems], Gen.Int[0, MaxItems]);

        await generator.SampleAsync(static async (items, take) =>
        {
            var count = Math.Min(take, items.Length);

            var copy = ValidationText.CopyArray(items, count);

            using (Assert.Multiple())
            {
                await Assert.That(copy).IsEquivalentTo(items.Take(count), CollectionOrdering.Matching);
                await Assert.That(ReferenceEquals(copy, items)).IsFalse();
            }
        });
    }

    /// <summary>Verifies that creating from several texts returns the shared singletons when the flattened items are none or one empty item.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task CreateFromTextsReturnsTheSharedSingletonsForNoneAndEmpty()
    {
        var generator = Gen.Select(Gen.Int[0, 4], Gen.Int[0, 3]);

        await generator.SampleAsync(static async (noneCount, emptyPosition) =>
        {
            var texts = Enumerable.Repeat(ValidationText.None, noneCount).ToList();
            var withoutItems = ValidationText.Create((IEnumerable<IValidationText>)texts);
            texts.Insert(Math.Min(emptyPosition, texts.Count), ValidationText.Empty);
            var withEmptyItem = ValidationText.Create((IEnumerable<IValidationText>)texts);

            using (Assert.Multiple())
            {
                await Assert.That(ReferenceEquals(withoutItems, ValidationText.None)).IsTrue();
                await Assert.That(ReferenceEquals(withEmptyItem, ValidationText.Empty)).IsTrue();
                await Assert.That(ReferenceEquals(ValidationText.Create((IEnumerable<IValidationText>?)null), ValidationText.None)).IsTrue();
            }
        });
    }

    /// <summary>Creates a generator of possibly-null strings, including empty strings.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<string?> NullableStrings() => Gen.String[0, 6].Null(NullFraction);

    /// <summary>Creates a generator of arrays of possibly-null strings.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<string?[]> NullableStringArrays() => NullableStrings().Array[0, MaxItems];
}
