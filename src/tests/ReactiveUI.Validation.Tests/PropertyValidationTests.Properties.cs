// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CsCheck;
using TUnit.Assertions.Enums;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="BasePropertyValidation{TViewModel}"/> and <see cref="BasePropertyValidation{TViewModel, TViewModelProperty}"/>.</summary>
public partial class PropertyValidationTests
{
    /// <summary>The shortest name the test rule accepts.</summary>
    private const int MinimumLength = 3;

    /// <summary>The largest generated name length.</summary>
    private const int MaxNameLength = 6;

    /// <summary>The largest number of generated name changes.</summary>
    private const int MaxChanges = 20;

    /// <summary>The message of the constant message rules.</summary>
    private const string RuleMessage = "invalid";

    /// <summary>The rule built from a constant message.</summary>
    private const int ConstantMessageRule = 0;

    /// <summary>The rule built from a message function of the value.</summary>
    private const int ValueMessageRule = 1;

    /// <summary>The rule built from a message function of the value and the validity.</summary>
    private const int ValueAndValidityMessageRule = 2;

    /// <summary>Verifies that validity and text follow the latest name for every overload.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ValidityAndTextTrackTheLatestValue() =>
        Gen.Select(Names().Array[0, MaxChanges], Gen.Int[ConstantMessageRule, ValueAndValidityMessageRule]).SampleAsync(static async (names, kind) =>
        {
            using var viewModel = new TestViewModel();
            using var validation = CreateRule(viewModel, kind);
            _ = validation.IsValid;

            foreach (var name in names)
            {
                viewModel.Name = name;
                var isValid = IsLongEnough(name);

                using (Assert.Multiple())
                {
                    await Assert.That(validation.IsValid).IsEqualTo(isValid);
                    await Assert.That(validation.Text!.ToArray()).IsEquivalentTo(ExpectedItems(kind, name, isValid), CollectionOrdering.Matching);
                }
            }
        });

    /// <summary>Verifies that the status changes are the model states with neighbouring equal states removed.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StatusChangesAreTheModelWithoutRepeatedNeighbours() =>
        Gen.Select(Names().Array[0, MaxChanges], Gen.Int[ConstantMessageRule, ValueAndValidityMessageRule]).SampleAsync(static async (names, kind) =>
        {
            using var viewModel = new TestViewModel();
            using var validation = CreateRule(viewModel, kind);
            var emitted = new List<IValidationState>();
            using var subscription = validation.ValidationStatusChange.Subscribe(emitted.Add);

            foreach (var name in names)
            {
                viewModel.Name = name;
            }

            var comparer = new ValidationStateComparer();
            var expected = new List<IValidationState>();
            foreach (var name in names.Prepend(null))
            {
                var isValid = IsLongEnough(name);
                IValidationState state = new ValidationState(isValid, ValidationText.Create(ExpectedItems(kind, name, isValid)));
                if (expected.Count == 0 || !comparer.Equals(expected[^1], state))
                {
                    expected.Add(state);
                }
            }

            await Assert.That(emitted.Count).IsEqualTo(expected.Count);
            for (var index = 0; index < expected.Count; index++)
            {
                await Assert.That(comparer.Equals(emitted[index], expected[index])).IsTrue();
            }
        });

    /// <summary>Verifies that a disposed rule stops emitting and keeps its last validity and text.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task DisposedRuleIgnoresLaterChanges() =>
        Gen.Select(Names().Array[0, MaxChanges], Names().Array[1, MaxChanges]).SampleAsync(static async (before, after) =>
        {
            using var viewModel = new TestViewModel();
            var validation = CreateRule(viewModel, ValueMessageRule);
            var emitted = 0;
            using var subscription = validation.ValidationStatusChange.Subscribe(_ => emitted++);
            foreach (var name in before)
            {
                viewModel.Name = name;
            }

            var validityBefore = validation.IsValid;
            var textBefore = validation.Text!.ToArray();
            var emittedBefore = emitted;

            validation.Dispose();
            foreach (var name in after)
            {
                viewModel.Name = name;
            }

            using (Assert.Multiple())
            {
                await Assert.That(emitted).IsEqualTo(emittedBefore);
                await Assert.That(validation.IsValid).IsEqualTo(validityBefore);
                await Assert.That(validation.Text!.ToArray()).IsEquivalentTo(textBefore, CollectionOrdering.Matching);
            }
        });

    /// <summary>Verifies that the rule reports the property it watches and nothing else, matching a name set model.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PropertyNamesMatchTheWatchedProperty() =>
        Gen.Select(Gen.OneOf("Name", "name", "Name2", "NameRule.Message", string.Empty), Gen.String[0, MaxNameLength], Gen.Bool).SampleAsync(static async (probe, random, exclusively) =>
        {
            using var viewModel = new TestViewModel();
            using var validation = CreateRule(viewModel, ConstantMessageRule);

            using (Assert.Multiple())
            {
                await Assert.That(validation.PropertyCount).IsEqualTo(1);
                await Assert.That(validation.Properties.ToArray()).IsEquivalentTo(["Name"], CollectionOrdering.Matching);
                await Assert.That(validation.ContainsPropertyName(probe, exclusively)).IsEqualTo(string.Equals(probe, "Name", StringComparison.Ordinal));
                await Assert.That(validation.ContainsPropertyName(random, exclusively)).IsEqualTo(string.Equals(random, "Name", StringComparison.Ordinal));
            }
        });

    /// <summary>Creates a generator of names, some of them null.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<string?> Names() => Gen.String[0, MaxNameLength].Null();

    /// <summary>Gets a value indicating whether a name satisfies the test rule.</summary>
    /// <param name="name">The name to test.</param>
    /// <returns>True when the name is long enough.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsLongEnough(string? name) => name is { Length: >= MinimumLength };

    /// <summary>Creates the rule that uses the message overload chosen by <paramref name="kind"/>.</summary>
    /// <param name="viewModel">The view model to validate.</param>
    /// <param name="kind">The message overload.</param>
    /// <returns>The rule.</returns>
    private static BasePropertyValidation<TestViewModel, string> CreateRule(TestViewModel viewModel, int kind) => kind switch
    {
        ConstantMessageRule => new(viewModel, static vm => vm.Name, IsLongEnough, RuleMessage),
        ValueMessageRule => new(viewModel, static vm => vm.Name, IsLongEnough, (Func<string?, string>)(static name => RuleMessage + name)),
        _ => new(viewModel, static vm => vm.Name, IsLongEnough, (Func<string?, bool, string>)(static (name, isValid) => RuleMessage + name + isValid)),
    };

    /// <summary>Gets the text items the rule of the given kind reports for a name.</summary>
    /// <param name="kind">The message overload.</param>
    /// <param name="name">The current name.</param>
    /// <param name="isValid">Whether the name is valid.</param>
    /// <returns>The expected items.</returns>
    private static string[] ExpectedItems(int kind, string? name, bool isValid) => kind switch
    {
        ConstantMessageRule => isValid ? [string.Empty] : [RuleMessage],
        ValueMessageRule => isValid ? [] : [RuleMessage + name],
        _ => [RuleMessage + name + isValid],
    };
}
