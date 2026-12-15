// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq.Expressions;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Tests for binding a validation state to a view property that is not a string.</summary>
public class ValidationStateBindingTests
{
    /// <summary>The error message used when the name is empty.</summary>
    private const string NameIsEmptyMessage = "Name should not be empty.";

    /// <summary>A name that passes every rule.</summary>
    private const string ValidName = "Jonathan";

    /// <summary>Verifies that a property validation state drives a bool view property.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BindValidationStateSetsNonStringViewPropertyFromPropertyState()
    {
        var view = new TestView(new TestViewModel { Name = string.Empty });
        _ = view.ViewModel!.ValidationRule(
            static vm => vm.Name,
            static s => !string.IsNullOrEmpty(s),
            NameIsEmptyMessage);

        _ = view.BindValidationState(view.ViewModel, static vm => vm.Name, static v => v.IsNameValid, static state => state.IsValid);

        await Assert.That(view.IsNameValid).IsFalse();

        view.ViewModel!.Name = ValidName;

        await Assert.That(view.IsNameValid).IsTrue();
    }

    /// <summary>Verifies that the first invalid state wins when a property has several validations.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BindValidationStateUsesFirstInvalidStateOfSeveralRules()
    {
        var view = new TestView(new TestViewModel { Name = "ab" });
        _ = view.ViewModel!.ValidationRule(
            static vm => vm.Name,
            static s => !string.IsNullOrEmpty(s),
            NameIsEmptyMessage);
        _ = view.ViewModel!.ValidationRule(
            static vm => vm.Name,
            static s => s!.Length > 3,
            "Name is too short.");

        _ = view.BindValidationState(view.ViewModel, static vm => vm.Name, static v => v.IsNameValid, static state => state.IsValid);

        await Assert.That(view.IsNameValid).IsFalse();

        view.ViewModel!.Name = ValidName;

        await Assert.That(view.IsNameValid).IsTrue();
    }

    /// <summary>Verifies that a validation helper state drives a bool view property.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BindValidationStateSetsNonStringViewPropertyFromHelperState()
    {
        var view = new TestView(new TestViewModel { Name = string.Empty });
        view.ViewModel!.NameRule = view.ViewModel.ValidationRule(
            static vm => vm.Name,
            static s => !string.IsNullOrEmpty(s),
            NameIsEmptyMessage);

        _ = view.BindValidationState(view.ViewModel, static vm => vm!.NameRule, static v => v.IsNameValid, static state => state.IsValid);

        await Assert.That(view.IsNameValid).IsFalse();

        view.ViewModel!.Name = ValidName;

        await Assert.That(view.IsNameValid).IsTrue();
    }

    /// <summary>Verifies that disposing the binding stops view updates.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BindValidationStateStopsUpdatingAfterDispose()
    {
        var view = new TestView(new TestViewModel { Name = string.Empty });
        _ = view.ViewModel!.ValidationRule(
            static vm => vm.Name,
            static s => !string.IsNullOrEmpty(s),
            NameIsEmptyMessage);

        var binding = view.BindValidationState(view.ViewModel, static vm => vm.Name, static v => v.IsNameValid, static state => state.IsValid);
        binding.Dispose();

        view.ViewModel!.Name = ValidName;

        await Assert.That(view.IsNameValid).IsFalse();
    }

    /// <summary>Verifies that null arguments are rejected.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task BindValidationStateNullArgumentsThrow()
    {
        var view = new TestView(new TestViewModel());

        using (Assert.Multiple())
        {
            await Assert.That(() => view.BindValidationState(view.ViewModel, static vm => vm.Name, static v => v.IsNameValid, null!))
                .Throws<ArgumentNullException>();
            await Assert.That(() => view.BindValidationState(view.ViewModel, static vm => vm.Name, null!, static state => state.IsValid))
                .Throws<ArgumentNullException>();
            await Assert.That(() => view.BindValidationState(view.ViewModel, (Expression<Func<TestViewModel, string?>>)null!, static v => v.IsNameValid, static state => state.IsValid))
                .Throws<ArgumentNullException>();
            await Assert.That(() => view.BindValidationState(view.ViewModel, static vm => vm!.NameRule, static v => v.IsNameValid, null!))
                .Throws<ArgumentNullException>();
        }
    }
}
