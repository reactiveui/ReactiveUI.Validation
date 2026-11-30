// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="ValidationStateComparer"/>.</summary>
public partial class ValidationStateComparerTests
{
    /// <summary>The number of distinct state shapes the generator can build.</summary>
    private const int StateKinds = 7;

    /// <summary>The largest generated item array length.</summary>
    private const int MaxItems = 4;

    /// <summary>The mutation that appends a character to the last item.</summary>
    private const int AppendCharacter = 0;

    /// <summary>The mutation that changes the case of the first item.</summary>
    private const int FlipCase = 1;

    /// <summary>The mutation that appends an empty item.</summary>
    private const int AppendEmptyItem = 2;

    /// <summary>The state kind built from a params array.</summary>
    private const int FromArray = 0;

    /// <summary>The state kind built from a string sequence.</summary>
    private const int FromSequence = 1;

    /// <summary>The state kind built from a single string.</summary>
    private const int FromSingle = 2;

    /// <summary>The state kind built from a sequence of texts.</summary>
    private const int FromTexts = 3;

    /// <summary>The state kind that is a second state implementation.</summary>
    private const int FromCustomState = 4;

    /// <summary>The state kind that is the shared valid state.</summary>
    private const int FromValidState = 5;

    /// <summary>The probability that a generated state is null.</summary>
    private const double NullFraction = 0.1;

    /// <summary>Verifies that every state, and null, equals itself.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task EqualsIsReflexive()
    {
        var generator = NullableStates();

        await generator.SampleAsync(static async state =>
        {
            var comparer = new ValidationStateComparer();

            await Assert.That(comparer.Equals(state, state)).IsTrue();
        });
    }

    /// <summary>Verifies that equality does not depend on the argument order.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task EqualsIsSymmetric()
    {
        var generator = Gen.Select(NullableStates(), NullableStates());

        await generator.SampleAsync(static async (left, right) =>
        {
            var comparer = new ValidationStateComparer();

            await Assert.That(comparer.Equals(left, right)).IsEqualTo(comparer.Equals(right, left));
        });
    }

    /// <summary>Verifies that equality is transitive across random triples.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task EqualsIsTransitive()
    {
        var generator = Gen.Select(NullableStates(), NullableStates(), NullableStates());

        await generator.SampleAsync(static async (first, second, third) =>
        {
            var comparer = new ValidationStateComparer();

            if (comparer.Equals(first, second) && comparer.Equals(second, third))
            {
                await Assert.That(comparer.Equals(first, third)).IsTrue();
            }
        });
    }

    /// <summary>Verifies that equal states have equal hash codes, whatever text implementation holds the strings.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task EqualStatesHaveEqualHashCodes()
    {
        var generator = Gen.Select(States(), States());

        await generator.SampleAsync(static async (left, right) =>
        {
            var comparer = new ValidationStateComparer();

            if (comparer.Equals(left, right))
            {
                await Assert.That(comparer.GetHashCode(left)).IsEqualTo(comparer.GetHashCode(right));
            }
        });
    }

    /// <summary>Verifies that a single item array text and a single item text hash and compare the same.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task SingleAndArrayTextImplementationsAgree()
    {
        var generator = Gen.Select(Gen.Bool, Items().Where(static item => item is not null));

        await generator.SampleAsync(static async (isValid, item) =>
        {
            var comparer = new ValidationStateComparer();
            var single = new ValidationState(isValid, new SingleValidationText(item!));
            var array = new ValidationState(isValid, new ArrayValidationText([item!]));

            using (Assert.Multiple())
            {
                await Assert.That(comparer.Equals(single, array)).IsTrue();
                await Assert.That(comparer.GetHashCode(single)).IsEqualTo(comparer.GetHashCode(array));
            }
        });
    }

    /// <summary>Verifies that the comparer agrees with a validity and ordinal text sequence model.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task EqualsMatchesValidityAndTextModel()
    {
        var generator = Gen.Select(States(), States());

        await generator.SampleAsync(static async (left, right) =>
        {
            var comparer = new ValidationStateComparer();
            var expected = left.IsValid == right.IsValid && left.Text.SequenceEqual(right.Text, StringComparer.Ordinal);

            await Assert.That(comparer.Equals(left, right)).IsEqualTo(expected);
        });
    }

    /// <summary>Verifies that states differing by one character, the case or a trailing empty item are not equal.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task NearMissStatesAreNotEqual()
    {
        var generator = Gen.Select(Gen.Bool, Gen.String[1, 6].Array[1, MaxItems], Gen.Int[AppendCharacter, AppendEmptyItem]);

        await generator.SampleAsync(static async (isValid, items, mutation) =>
        {
            var comparer = new ValidationStateComparer();
            var original = new ValidationState(isValid, ValidationText.Create(items));
            var changed = Mutate(items, mutation);
            var mutated = new ValidationState(isValid, ValidationText.Create(changed));
            var expected = items.SequenceEqual(changed, StringComparer.Ordinal);

            await Assert.That(comparer.Equals(original, mutated)).IsEqualTo(expected);
        });
    }

    /// <summary>Verifies that a state with no items and a state with one empty item are never equal but format the same.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task NoneAndEmptyTextAreDistinct() =>
        Gen.Bool.SampleAsync(static async isValid =>
        {
            var comparer = new ValidationStateComparer();
            var none = new ValidationState(isValid, ValidationText.None);
            var empty = new ValidationState(isValid, ValidationText.Empty);

            using (Assert.Multiple())
            {
                await Assert.That(comparer.Equals(none, empty)).IsFalse();
                await Assert.That(none.Text.ToSingleLine()).IsEqualTo(string.Empty);
                await Assert.That(empty.Text.ToSingleLine()).IsEqualTo(string.Empty);
            }
        });

    /// <summary>Verifies that record equality implies comparer equality and that content-equal states built twice are comparer-equal.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task RecordEqualityImpliesComparerEquality()
    {
        var generator = Gen.Select(Gen.Bool, Items().Array[0, 4]);

        await generator.SampleAsync(static async (isValid, items) =>
        {
            var comparer = new ValidationStateComparer();
            var first = new ValidationState(isValid, ValidationText.Create(items));
            var second = new ValidationState(isValid, ValidationText.Create(items));
            var alias = first;

            using (Assert.Multiple())
            {
                await Assert.That(first == alias).IsTrue();
                await Assert.That(comparer.Equals(first, alias)).IsTrue();
                await Assert.That(comparer.Equals(first, second)).IsTrue();
            }
        });
    }

    /// <summary>Verifies that the string constructor keeps no item for null and one item otherwise.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task StringConstructorRoundTripsText()
    {
        var generator = Gen.Select(Gen.Bool, Gen.String[0, 8].Null(NullFraction));

        await generator.SampleAsync(static async (isValid, text) =>
        {
            var state = new ValidationState(isValid, text!);

            using (Assert.Multiple())
            {
                await Assert.That(state.IsValid).IsEqualTo(isValid);
                await Assert.That(state.Text.Count).IsEqualTo(text is null ? 0 : 1);
                await Assert.That(state.Text.ToSingleLine()).IsEqualTo(text ?? string.Empty);
            }
        });
    }

    /// <summary>Verifies that hashing null throws while equality never throws.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task HashOfNullThrowsAndEqualsNeverThrows()
    {
        var generator = Gen.Select(NullableStates(), NullableStates());

        await generator.SampleAsync(static async (left, right) =>
        {
            var comparer = new ValidationStateComparer();

            using (Assert.Multiple())
            {
                await Assert.That(() => comparer.Equals(left, right)).ThrowsNothing();
                await Assert.That(() => comparer.GetHashCode(null!)).Throws<ArgumentNullException>();
            }
        });
    }

    /// <summary>Creates a generator of small strings, with nulls, drawn from a tiny alphabet so near misses are common.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<string?> Items() => Gen.OneOf("a", "A", "ab", "b", string.Empty, null);

    /// <summary>Creates a generator of states built through every creation path and a second state implementation.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<IValidationState> States() =>
        Gen.Select(Gen.Bool, Items().Array[0, MaxItems], Gen.Int[0, StateKinds - 1], BuildState);

    /// <summary>Creates a generator of states that is sometimes null.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<IValidationState?> NullableStates() => States().Null(NullFraction);

    /// <summary>Changes the items so they differ from the original by one character, the case or a trailing empty item.</summary>
    /// <param name="items">The original items, which must not be empty.</param>
    /// <param name="mutation">The kind of change.</param>
    /// <returns>The changed items.</returns>
    private static string[] Mutate(string[] items, int mutation)
    {
        var changed = items.ToArray();
        if (mutation == AppendCharacter)
        {
            changed[^1] += "x";
            return changed;
        }

        if (mutation == FlipCase)
        {
            changed[0] = string.Equals(changed[0].ToUpperInvariant(), changed[0], StringComparison.Ordinal)
                ? changed[0].ToLowerInvariant()
                : changed[0].ToUpperInvariant();
            return changed;
        }

        return [.. changed, string.Empty];
    }

    /// <summary>Builds a state through the creation path chosen by <paramref name="kind"/>.</summary>
    /// <param name="isValid">The validity of the state.</param>
    /// <param name="items">The candidate messages.</param>
    /// <param name="kind">The creation path.</param>
    /// <returns>The state.</returns>
    private static IValidationState BuildState(bool isValid, string?[] items, int kind) => kind switch
    {
        FromArray => new ValidationState(isValid, ValidationText.Create(items)),
        FromSequence => new ValidationState(isValid, ValidationText.Create(items.AsEnumerable())),
        FromSingle => new ValidationState(isValid, ValidationText.Create(items.Length > 0 ? items[0] : null)),
        FromTexts => new ValidationState(isValid, ValidationText.Create(items.OfType<string>().Select(ValidationText.Create))),
        FromCustomState => new CustomValidationState(isValid, items.Length > 0 ? items[0] ?? string.Empty : string.Empty),
        FromValidState => ValidationState.Valid,
        _ => new ValidationState(isValid, new ArrayValidationText([.. items.OfType<string>()])),
    };
}
