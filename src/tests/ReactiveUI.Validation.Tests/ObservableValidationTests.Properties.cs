// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Subjects;
using System.Runtime.CompilerServices;
using CsCheck;
using TUnit.Assertions.Enums;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="ObservableValidationBase{TViewModel, TValue}"/> and its derived rules.</summary>
public partial class ObservableValidationTests
{
    /// <summary>The largest number of pushed values.</summary>
    private const int MaxPushes = 25;

    /// <summary>The largest length of a generated message.</summary>
    private const int MaxMessageLength = 5;

    /// <summary>The message of the constant message rules.</summary>
    private const string RuleMessage = "invalid";

    /// <summary>The rule built from a constant message.</summary>
    private const int ConstantMessageRule = 0;

    /// <summary>The rule built from a message function of the view model and value.</summary>
    private const int ValueMessageRule = 1;

    /// <summary>The rule built from a message function of the view model, value and validity.</summary>
    private const int ValueAndValidityMessageRule = 2;

    /// <summary>The number of ways to build a rule that watches a view model property.</summary>
    private const int RuleShapes = 2;

    /// <summary>The property paths the tracked-set test can register.</summary>
    private static readonly string[] TrackedPaths = ["Name", "Name2", "NameRule.Message"];

    /// <summary>The names the tracked-set test looks up, including case variants and the empty name.</summary>
    private static readonly string[] Probes = ["Name", "name", "Name2", "NameRule.Message", string.Empty, "Other"];

    /// <summary>Verifies that every pushed value produces one status change and that validity and text track the latest value.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task EveryPushedValueProducesOneStatusChange() =>
        Gen.Select(Gen.Int.Array[1, MaxPushes], Gen.Int[ConstantMessageRule, ValueAndValidityMessageRule], Gen.Int[0, RuleShapes - 1]).SampleAsync(static async (values, kind, shape) =>
        {
            using var viewModel = new TestViewModel();
            using var source = new Subject<int>();
            using var validation = CreateRule(viewModel, source, kind, shape == 1);
            var emitted = new List<IValidationState>();
            using var subscription = validation.ValidationStatusChange.Subscribe(emitted.Add);

            foreach (var value in values)
            {
                source.OnNext(value);
                var isValid = value >= 0;

                using (Assert.Multiple())
                {
                    await Assert.That(validation.IsValid).IsEqualTo(isValid);
                    await Assert.That(validation.Text!.ToArray()).IsEquivalentTo(ExpectedItems(kind, value, isValid), CollectionOrdering.Matching);
                    await Assert.That(emitted[^1].IsValid).IsEqualTo(isValid);
                }
            }

            await Assert.That(emitted.Count).IsEqualTo(values.Length);
            for (var index = 0; index < values.Length; index++)
            {
                var isValid = values[index] >= 0;
                await Assert.That(emitted[index].Text.ToArray()).IsEquivalentTo(ExpectedItems(kind, values[index], isValid), CollectionOrdering.Matching);
            }
        });

    /// <summary>Verifies that states pushed through the state overloads are passed on unchanged.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task StatesAreForwardedUnchanged() =>
        States().Array[0, MaxPushes].SampleAsync(static async pushed =>
        {
            using var plainSource = new Subject<IValidationState>();
            using var propertySource = new Subject<IValidationState>();
            using var plain = new ObservableValidation<TestViewModel, int>(plainSource);
            using var withProperty = new ObservableValidation<TestViewModel, int, string?>(static vm => vm.Name, propertySource);
            var plainEmitted = new List<IValidationState>();
            var propertyEmitted = new List<IValidationState>();
            using var plainSubscription = plain.ValidationStatusChange.Subscribe(plainEmitted.Add);
            using var propertySubscription = withProperty.ValidationStatusChange.Subscribe(propertyEmitted.Add);

            foreach (var state in pushed)
            {
                plainSource.OnNext(state);
                propertySource.OnNext(state);
            }

            using (Assert.Multiple())
            {
                await Assert.That(plainEmitted).IsEquivalentTo(pushed, CollectionOrdering.Matching);
                await Assert.That(propertyEmitted).IsEquivalentTo(pushed, CollectionOrdering.Matching);
                await Assert.That(plainEmitted.Zip(pushed, ReferenceEquals).All(static same => same)).IsTrue();
            }
        });

    /// <summary>Verifies that property name lookups match a set model for rules that watch several properties.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ContainsPropertyNameMatchesTheTrackedSet() =>
        Gen.Select(Gen.Bool.Array[TrackedPaths.Length], Gen.OneOf(Probes), Gen.Bool).SampleAsync(static async (tracked, probe, exclusively) =>
        {
            using var validation = new ControlledValidation();
            var model = new HashSet<string>(StringComparer.Ordinal);
            if (tracked[0])
            {
                validation.Track(static vm => vm.Name);
                _ = model.Add(TrackedPaths[0]);
            }

            if (tracked[1])
            {
                validation.Track(static vm => vm.Name2);
                _ = model.Add(TrackedPaths[1]);
            }

            if (tracked[2])
            {
                validation.Track(static vm => vm.NameRule!.Message);
                _ = model.Add(TrackedPaths[2]);
            }

            var expected = model.Contains(probe) && (!exclusively || model.Count == 1);

            using (Assert.Multiple())
            {
                await Assert.That(validation.ContainsPropertyName(probe, exclusively)).IsEqualTo(expected);
                await Assert.That(validation.PropertyCount).IsEqualTo(model.Count);
                await Assert.That(validation.Properties.ToArray()).IsEquivalentTo(model.ToArray());
            }
        });

    /// <summary>Creates the rule that uses the message overload chosen by <paramref name="kind"/>.</summary>
    /// <param name="viewModel">The view model.</param>
    /// <param name="source">The values to validate.</param>
    /// <param name="kind">The message overload.</param>
    /// <param name="withProperty">True to build the rule that also watches a view model property.</param>
    /// <returns>The rule.</returns>
    private static ObservableValidationBase<TestViewModel, int> CreateRule(TestViewModel viewModel, IObservable<int> source, int kind, bool withProperty) =>
        withProperty
            ? kind switch
            {
                ConstantMessageRule => new ObservableValidation<TestViewModel, int, string?>(viewModel, static vm => vm.Name, source, IsNonNegative, RuleMessage),
                ValueMessageRule => new ObservableValidation<TestViewModel, int, string?>(viewModel, static vm => vm.Name, source, IsNonNegative, ValueMessage),
                _ => new ObservableValidation<TestViewModel, int, string?>(viewModel, static vm => vm.Name, source, IsNonNegative, ValueAndValidityMessage),
            }
            : kind switch
            {
                ConstantMessageRule => new ObservableValidation<TestViewModel, int>(viewModel, source, IsNonNegative, RuleMessage),
                ValueMessageRule => new ObservableValidation<TestViewModel, int>(viewModel, source, IsNonNegative, ValueMessage),
                _ => new ObservableValidation<TestViewModel, int>(viewModel, source, IsNonNegative, ValueAndValidityMessage),
            };

    /// <summary>Creates a generator of validation states.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<IValidationState> States() =>
        Gen.Select(Gen.Bool, Gen.String[0, MaxMessageLength], static (isValid, message) => (IValidationState)new ValidationState(isValid, message));

    /// <summary>Gets a value indicating whether a value satisfies the test rule.</summary>
    /// <param name="viewModel">The view model, which the rule ignores.</param>
    /// <param name="value">The value to test.</param>
    /// <returns>True when the value is not negative.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsNonNegative(TestViewModel viewModel, int value) => value >= 0;

    /// <summary>Builds the message of the rule that reports the value.</summary>
    /// <param name="viewModel">The view model, which the rule ignores.</param>
    /// <param name="value">The value that failed.</param>
    /// <returns>The message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string ValueMessage(TestViewModel viewModel, int value) => RuleMessage + value;

    /// <summary>Builds the message of the rule that reports the value and the validity.</summary>
    /// <param name="viewModel">The view model, which the rule ignores.</param>
    /// <param name="value">The value that was checked.</param>
    /// <param name="isValid">Whether the value is valid.</param>
    /// <returns>The message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string ValueAndValidityMessage(TestViewModel viewModel, int value, bool isValid) => RuleMessage + value + isValid;

    /// <summary>Gets the text items the rule of the given kind reports for a value.</summary>
    /// <param name="kind">The message overload.</param>
    /// <param name="value">The latest value.</param>
    /// <param name="isValid">Whether the value is valid.</param>
    /// <returns>The expected items.</returns>
    private static string[] ExpectedItems(int kind, int value, bool isValid) => kind switch
    {
        ConstantMessageRule => isValid ? [string.Empty] : [RuleMessage],
        ValueMessageRule => isValid ? [string.Empty] : [RuleMessage + value],
        _ => [RuleMessage + value + isValid],
    };
}
