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

/// <summary>Property tests for the message selection of <see cref="ValidationBinding"/>.</summary>
public partial class ValidationBindingTests
{
    /// <summary>The largest number of rules on the name.</summary>
    private const int MaxRules = 4;

    /// <summary>The largest number of name changes.</summary>
    private const int MaxChanges = 15;

    /// <summary>The largest number of threads that dispose a binding at once.</summary>
    private const int MaxThreads = 8;

    /// <summary>The largest length of a name and of a rule threshold.</summary>
    private const int MaxLength = 6;

    /// <summary>Verifies that the bound view text is the first non-empty message of the rules in registration order.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task BoundTextIsTheFirstFailingRuleMessage() =>
        Gen.Select(Thresholds(), Names().Array[1, MaxChanges]).SampleAsync(static async (thresholds, names) =>
        {
            var view = new TestView(new TestViewModel());
            using var viewModel = view.ViewModel!;
            AddRules(viewModel, thresholds);
            using var binding = view.BindValidation(viewModel, static vm => vm.Name, static v => v.NameErrorLabel);

            foreach (var name in names)
            {
                viewModel.Name = name;

                await Assert.That(view.NameErrorLabel).IsEqualTo(FirstFailingMessage(thresholds, name));
            }
        });

    /// <summary>Verifies that the list action receives one formatted entry per state, in order.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ActionReceivesOneFormattedEntryPerState() =>
        Gen.Select(Thresholds(), Names().Array[1, MaxChanges]).SampleAsync(static async (thresholds, names) =>
        {
            var view = new TestView(new TestViewModel());
            using var viewModel = view.ViewModel!;
            AddRules(viewModel, thresholds);
            IList<IValidationState> states = [];
            IList<string> formatted = [];
            using var binding = ValidationBinding.ForProperty<TestView, TestViewModel, string?, string>(
                view,
                static vm => vm.Name,
                (stateList, textList) =>
                {
                    states = stateList;
                    formatted = textList;
                },
                SingleLineFormatter.Default);

            foreach (var name in names)
            {
                viewModel.Name = name;

                using (Assert.Multiple())
                {
                    await Assert.That(formatted.Count).IsEqualTo(states.Count);
                    await Assert.That(formatted.Count).IsEqualTo(thresholds.Length);
                    await Assert.That(formatted.ToArray()).IsEquivalentTo(states.Select(static state => SingleLineFormatter.Default.Format(state.Text)), CollectionOrdering.Matching);
                    await Assert.That(formatted.ToArray()).IsEquivalentTo(thresholds.Select((threshold, index) => RuleMessage(index, threshold, name)), CollectionOrdering.Matching);
                }
            }
        });

    /// <summary>Verifies that the view model binding shows the formatted text of the whole context after every change.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ViewModelBindingShowsTheFormattedContextText() =>
        Gen.Select(Thresholds(), Names().Array[1, MaxChanges]).SampleAsync(static async (thresholds, names) =>
        {
            var view = new TestView(new TestViewModel());
            using var viewModel = view.ViewModel!;
            AddRules(viewModel, thresholds);
            using var binding = ValidationBinding.ForViewModel<TestView, TestViewModel, string>(view, static v => v.NameErrorLabel);

            foreach (var name in names)
            {
                viewModel.Name = name;

                await Assert.That(view.NameErrorLabel).IsEqualTo(SingleLineFormatter.Default.Format(viewModel.ValidationContext.Text));
            }
        });

    /// <summary>Verifies that disposing the binding stops view updates and that disposing twice does not throw.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task DisposedBindingStopsUpdatingTheView() =>
        Gen.Select(Thresholds(), Names().Array[0, MaxChanges], Names().Array[1, MaxChanges]).SampleAsync(static async (thresholds, before, after) =>
        {
            var view = new TestView(new TestViewModel());
            using var viewModel = view.ViewModel!;
            AddRules(viewModel, thresholds);
            var binding = view.BindValidation(viewModel, static vm => vm.Name, static v => v.NameErrorLabel);
            foreach (var name in before)
            {
                viewModel.Name = name;
            }

            binding.Dispose();
            var frozen = view.NameErrorLabel;
            foreach (var name in after)
            {
                viewModel.Name = name;
            }

            using (Assert.Multiple())
            {
                await Assert.That(view.NameErrorLabel).IsEqualTo(frozen);
                await Assert.That(() => binding.Dispose()).ThrowsNothing();
            }
        });

    /// <summary>Verifies that disposing from several threads at once disposes the inner subscription exactly once.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ConcurrentDisposeDisposesTheSubscriptionOnce() =>
        Gen.Int[2, MaxThreads].SampleAsync(static async threads =>
        {
            var source = new DisposalCountingObservable();
            var binding = new ValidationBinding(source);
            using var gate = new ManualResetEventSlim(false);
            var workers = Enumerable.Range(0, threads).Select(_ => Task.Run(() =>
            {
                gate.Wait();
                binding.Dispose();
            })).ToArray();

            gate.Set();
            await Task.WhenAll(workers);

            await Assert.That(source.Disposals).IsEqualTo(1);
        });

    /// <summary>Creates a generator of rule thresholds, at least one rule so that the context has a component.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<int[]> Thresholds() => Gen.Int[0, MaxLength].Array[1, MaxRules];

    /// <summary>Creates a generator of names, some of them null.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<string?> Names() => Gen.String[0, MaxLength].Null();

    /// <summary>Registers one rule per threshold on the name, each rule failing when the name is shorter than its threshold.</summary>
    /// <param name="viewModel">The view model.</param>
    /// <param name="thresholds">The thresholds.</param>
    private static void AddRules(TestViewModel viewModel, int[] thresholds)
    {
        for (var index = 0; index < thresholds.Length; index++)
        {
            var threshold = thresholds[index];
            _ = viewModel.ValidationRule(vm => vm.Name, name => name is not null && name.Length >= threshold, FailureMessage(index));
        }
    }

    /// <summary>Gets the message the rule at an index reports for a name, which is empty when the name satisfies the rule.</summary>
    /// <param name="index">The rule index.</param>
    /// <param name="threshold">The rule threshold.</param>
    /// <param name="name">The name.</param>
    /// <returns>The message.</returns>
    private static string RuleMessage(int index, int threshold, string? name) =>
        name is not null && name.Length >= threshold ? string.Empty : FailureMessage(index);

    /// <summary>Gets the message the rule at an index reports when it fails.</summary>
    /// <param name="index">The rule index.</param>
    /// <returns>The message.</returns>
    private static string FailureMessage(int index) => $"rule {index}";

    /// <summary>Gets the first non-empty message of the rules for a name, or the empty string when every rule holds.</summary>
    /// <param name="thresholds">The thresholds.</param>
    /// <param name="name">The name.</param>
    /// <returns>The message.</returns>
    private static string FirstFailingMessage(int[] thresholds, string? name) =>
        thresholds.Select((threshold, index) => RuleMessage(index, threshold, name)).FirstOrDefault(static message => message.Length != 0) ?? string.Empty;
}
