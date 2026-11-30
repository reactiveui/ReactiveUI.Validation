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

/// <summary>Property tests for the data error info surface of <see cref="ReactiveValidationObject"/>.</summary>
public partial class NotifyDataErrorInfoTests
{
    /// <summary>The path of the first property components can validate.</summary>
    private const string NameProperty = ValidationObjectModel.NameProperty;

    /// <summary>The path of the second property components can validate.</summary>
    private const string SecondProperty = ValidationObjectModel.SecondProperty;

    /// <summary>The largest number of random commands in a sequence.</summary>
    private const int MaxCommands = 25;

    /// <summary>The largest length of a generated message.</summary>
    private const int MaxMessageLength = 5;

    /// <summary>The largest length of a hostile property name, long enough to be unusual.</summary>
    private const int MaxHostileNameLength = 300;

    /// <summary>Verifies that HasErrors, GetErrors and the invalid component list agree with a model after every command.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ErrorStateMatchesModelAfterEveryCommand() =>
        Commands().Array[0, MaxCommands].SampleAsync(static async commands =>
        {
            using var model = new ValidationObjectModel();

            foreach (var (command, index, isValid, message) in commands)
            {
                model.Apply(command, index, isValid, message);
                var viewModel = model.ViewModel;

                using (Assert.Multiple())
                {
                    await Assert.That(viewModel.HasErrors).IsEqualTo(model.ExpectedHasErrors);
                    await Assert.That(viewModel.HasErrors).IsEqualTo(!viewModel.ValidationContext.GetIsValid());
                    await Assert.That(model.ActualErrors(null)).IsEquivalentTo(model.ExpectedErrors(null), CollectionOrdering.Matching);
                    await Assert.That(model.ActualErrors(string.Empty)).IsEquivalentTo(model.ExpectedErrors(null), CollectionOrdering.Matching);
                    await Assert.That(model.ActualErrors(NameProperty)).IsEquivalentTo(model.ExpectedErrors(NameProperty), CollectionOrdering.Matching);
                    await Assert.That(model.ActualErrors(SecondProperty)).IsEquivalentTo(model.ExpectedErrors(SecondProperty), CollectionOrdering.Matching);
                    await Assert.That(viewModel.SelectInvalidPropertyValidations().ToArray()).IsEquivalentTo(model.ExpectedInvalidMembers.ToArray(), CollectionOrdering.Matching);
                }
            }
        });

    /// <summary>Verifies that GetErrors never throws for hostile property names and returns nothing for names no rule mentions.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task GetErrorsToleratesHostilePropertyNames() =>
        Gen.Select(Commands().Array[0, MaxCommands], Gen.String[0, MaxHostileNameLength].Null()).SampleAsync(static async (commands, name) =>
        {
            using var model = new ValidationObjectModel();
            foreach (var (command, index, isValid, message) in commands)
            {
                model.Apply(command, index, isValid, message);
            }

            await Assert.That(() => model.ActualErrors(name)).ThrowsNothing();
            await Assert.That(model.ActualErrors(name)).IsEquivalentTo(model.ExpectedErrors(name), CollectionOrdering.Matching);
        });

    /// <summary>Verifies that a change of a component raises one error change per property it validates, and none when it is not registered.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ErrorsChangedIsRaisedOncePerValidatedProperty() =>
        Gen.Select(Commands().Array[0, MaxCommands], Commands()).SampleAsync(static async (setup, push) =>
        {
            using var model = new ValidationObjectModel();
            foreach (var (command, index, isValid, message) in setup)
            {
                model.Apply(command, index, isValid, message);
            }

            var (_, target, valid, text) = push;
            model.Apply(ValidationObjectModel.PushCommand, target, valid, text);
            var expected = model.IsMember(target) ? ValidationObjectModel.PropertiesOf(target) : [];

            await Assert.That(model.Raised.Order(StringComparer.Ordinal).ToArray()).IsEquivalentTo(expected.Order(StringComparer.Ordinal).ToArray(), CollectionOrdering.Matching);
        });

    /// <summary>Creates a generator of command tuples that act on the validation object model.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<(int Command, int Index, bool IsValid, string Message)> Commands() =>
        Gen.Select(
            Gen.Int[ValidationObjectModel.AddCommand, ValidationObjectModel.ClearCommand],
            Gen.Int[0, ValidationObjectModel.ComponentCount - 1],
            Gen.Bool,
            Gen.String[0, MaxMessageLength]);
}
