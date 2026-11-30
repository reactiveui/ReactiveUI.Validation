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

/// <summary>Property tests for <see cref="ValidationContext"/> and <see cref="ValidationHelper"/>.</summary>
public partial class ValidationContextTests
{
    /// <summary>The largest number of random commands in a sequence.</summary>
    private const int MaxCommands = 30;

    /// <summary>The largest number of components in the pool reuse test, large enough to cross pooled array bucket sizes.</summary>
    private const int MaxComponents = 40;

    /// <summary>The largest length of a generated message.</summary>
    private const int MaxMessageLength = 5;

    /// <summary>A message used where its value does not matter.</summary>
    private const string SampleMessage = "message";

    /// <summary>The number of different ways a context can be read.</summary>
    private const int ReadKinds = 4;

    /// <summary>The read of <see cref="ValidationContext.IsValid"/>.</summary>
    private const int ReadIsValid = 0;

    /// <summary>The read of <see cref="ValidationContext.Text"/>.</summary>
    private const int ReadText = 1;

    /// <summary>The read of the latest value of <see cref="ValidationContext.Valid"/>.</summary>
    private const int ReadValid = 2;

    /// <summary>The bit mask that selects every component.</summary>
    private const int AllComponentsMask = (1 << ValidationContextModel.ComponentCount) - 1;

    /// <summary>Verifies that the context agrees with a list model after every add, remove, push and clear command.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ContextMatchesModelAfterEveryCommand() =>
        Commands().Array[0, MaxCommands].SampleAsync(static async commands =>
        {
            using var model = new ValidationContextModel();
            var comparer = new ValidationStateComparer();

            foreach (var (command, index, isValid, message, mask) in commands)
            {
                model.Apply(command, index, isValid, message, mask);

                var context = model.Context;
                var expectedText = model.ExpectedText;
                using (Assert.Multiple())
                {
                    await Assert.That(context.IsValid).IsEqualTo(model.ExpectedIsValid);
                    await Assert.That(context.GetIsValid()).IsEqualTo(context.IsValid);
                    await Assert.That(context.Text.ToArray()).IsEquivalentTo(expectedText, CollectionOrdering.Matching);
                    await Assert.That(expectedText.Length > 0 || ReferenceEquals(context.Text, ValidationText.None)).IsTrue();
                    await Assert.That(model.LastValid).IsEqualTo(context.IsValid);
                    await Assert.That(model.LastState!.IsValid).IsEqualTo(context.IsValid);
                    await Assert.That(comparer.Equals(model.LastState, new ValidationState(context.IsValid, context.Text))).IsTrue();
                    await Assert.That(context.Validations.Count).IsEqualTo(model.MemberCount);
                    await Assert.That(context.Validations.Items.ToArray()).IsEquivalentTo(model.ExpectedMembers.ToArray(), CollectionOrdering.Matching);
                }
            }
        });

    /// <summary>Verifies that removing a component that was never added changes nothing.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task RemovingAnAbsentComponentIsANoOp() =>
        Gen.Select(Gen.Bool.Array[ValidationContextModel.ComponentCount], Gen.Int[0, ValidationContextModel.ComponentCount - 1]).SampleAsync(static async (flags, absent) =>
        {
            using var model = new ValidationContextModel();
            for (var index = 0; index < flags.Length; index++)
            {
                if (index == absent)
                {
                    continue;
                }

                model.Apply(ValidationContextModel.PushCommand, index, flags[index], SampleMessage, 0);
                model.Apply(ValidationContextModel.AddCommand, index, true, string.Empty, 0);
            }

            var validityBefore = model.Context.IsValid;
            var textBefore = model.Context.Text.ToArray();

            model.Apply(ValidationContextModel.RemoveCommand, absent, true, string.Empty, 0);

            using (Assert.Multiple())
            {
                await Assert.That(model.Context.IsValid).IsEqualTo(validityBefore);
                await Assert.That(model.Context.Text.ToArray()).IsEquivalentTo(textBefore, CollectionOrdering.Matching);
                await Assert.That(model.Context.Validations.Count).IsEqualTo(model.MemberCount);
            }
        });

    /// <summary>Verifies that the validity of the context does not depend on the order the components were added.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ValidityIsIndependentOfAddOrder() =>
        Gen.Select(Gen.Bool.Array[ValidationContextModel.ComponentCount], Gen.Int.Array[ValidationContextModel.ComponentCount]).SampleAsync(static async (flags, keys) =>
        {
            using var forward = new ValidationContextModel();
            using var shuffled = new ValidationContextModel();
            var order = Enumerable.Range(0, ValidationContextModel.ComponentCount).OrderBy(index => keys[index]).ToArray();

            for (var index = 0; index < flags.Length; index++)
            {
                forward.Apply(ValidationContextModel.PushCommand, index, flags[index], SampleMessage, 0);
                shuffled.Apply(ValidationContextModel.PushCommand, index, flags[index], SampleMessage, 0);
                forward.Apply(ValidationContextModel.AddCommand, index, true, string.Empty, 0);
            }

            foreach (var index in order)
            {
                shuffled.Apply(ValidationContextModel.AddCommand, index, true, string.Empty, 0);
            }

            using (Assert.Multiple())
            {
                await Assert.That(shuffled.Context.IsValid).IsEqualTo(forward.Context.IsValid);
                await Assert.That(shuffled.Context.Text.Count).IsEqualTo(forward.Context.Text.Count);
            }
        });

    /// <summary>Verifies that the text built from many invalid components is not changed by later reuse of the pooled array.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task TextOfManyInvalidComponentsIsStableAfterPoolReuse() =>
        Gen.String[0, MaxMessageLength].Array[0, MaxComponents].SampleAsync(static async messages =>
        {
            using var viewModel = new TestViewModel();
            var context = (ValidationContext)viewModel.ValidationContext;
            var components = new List<ControlledValidation>();
            foreach (var message in messages)
            {
                var component = new ControlledValidation();
                component.Push(false, message);
                context.Add(component);
                components.Add(component);
            }

            var firstRead = context.Text.ToArray();

            var rented = ArrayPool<IValidationText>.Shared.Rent(messages.Length);
            Array.Fill(rented, ValidationText.None);
            ArrayPool<IValidationText>.Shared.Return(rented, clearArray: true);

            using (Assert.Multiple())
            {
                await Assert.That(firstRead).IsEquivalentTo(messages, CollectionOrdering.Matching);
                await Assert.That(context.Text.ToArray()).IsEquivalentTo(messages, CollectionOrdering.Matching);
                await Assert.That(context.BuildText().ToArray()).IsEquivalentTo(messages, CollectionOrdering.Matching);
                await Assert.That(context.IsValid).IsEqualTo(messages.Length == 0);
            }

            foreach (var component in components)
            {
                component.Dispose();
            }
        });

    /// <summary>Verifies that a helper reports the last state pushed to its component and removes the component when disposed.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task HelperTracksTheComponentAndRemovesItWhenDisposed() =>
        Gen.Select(Gen.Bool, Gen.String[0, MaxMessageLength]).Array[1, MaxCommands].SampleAsync(static async pushes =>
        {
            using var viewModel = new TestViewModel();
            var component = new ControlledValidation();
            var helper = viewModel.RegisterValidation(component);
            var context = (ValidationContext)viewModel.ValidationContext;

            foreach (var (isValid, message) in pushes)
            {
                component.Push(isValid, message);

                using (Assert.Multiple())
                {
                    await Assert.That(helper.IsValid).IsEqualTo(isValid);
                    await Assert.That(helper.Message.ToSingleLine()).IsEqualTo(message);
                    await Assert.That(context.IsValid).IsEqualTo(isValid);
                }
            }

            await Assert.That(context.Validations.Count).IsEqualTo(1);

            helper.Dispose();

            using (Assert.Multiple())
            {
                await Assert.That(context.Validations.Count).IsEqualTo(0);
                await Assert.That(context.IsValid).IsTrue();
                await Assert.That(() => helper.Dispose()).ThrowsNothing();
            }
        });

    /// <summary>Verifies that reading the members of a fresh context in any order, any number of times, gives the same answers.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ActivationIsLazyAndIdempotent() =>
        Gen.Select(Gen.Bool.Array[ValidationContextModel.ComponentCount], Gen.Int[0, ReadKinds - 1].Array[1, MaxCommands]).SampleAsync(static async (flags, reads) =>
        {
            using var viewModel = new TestViewModel();
            var context = (ValidationContext)viewModel.ValidationContext;
            var components = new List<ControlledValidation>();
            foreach (var flag in flags)
            {
                var component = new ControlledValidation();
                component.Push(flag, SampleMessage);
                context.Add(component);
                components.Add(component);
            }

            var expectedValid = Array.TrueForAll(flags, static flag => flag);
            var expectedText = flags.Where(static flag => !flag).Select(static _ => SampleMessage).ToArray();
            var lastValid = !expectedValid;
            IValidationState? lastState = null;
            using var validSubscription = context.Valid.Subscribe(value => lastValid = value);
            using var stateSubscription = context.ValidationStatusChange.Subscribe(state => lastState = state);

            foreach (var read in reads)
            {
                using (Assert.Multiple())
                {
                    switch (read)
                    {
                        case ReadIsValid:
                        {
                            await Assert.That(context.IsValid).IsEqualTo(expectedValid);
                            break;
                        }

                        case ReadText:
                        {
                            await Assert.That(context.Text.ToArray()).IsEquivalentTo(expectedText, CollectionOrdering.Matching);
                            break;
                        }

                        case ReadValid:
                        {
                            await Assert.That(lastValid).IsEqualTo(expectedValid);
                            break;
                        }

                        default:
                        {
                            await Assert.That(lastState!.IsValid).IsEqualTo(expectedValid);
                            break;
                        }
                    }
                }
            }

            foreach (var component in components)
            {
                component.Dispose();
            }
        });

    /// <summary>Verifies that disposing the context after any commands marks it disposed and that disposing again does not throw.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task DisposeAfterCommandsIsIdempotent() =>
        Commands().Array[0, MaxCommands].SampleAsync(static async commands =>
        {
            using var model = new ValidationContextModel();
            foreach (var (command, index, isValid, message, mask) in commands)
            {
                model.Apply(command, index, isValid, message, mask);
            }

            model.Context.Dispose();

            using (Assert.Multiple())
            {
                await Assert.That(model.Context.IsDisposed).IsTrue();
                await Assert.That(() => model.Context.Dispose()).ThrowsNothing();
                await Assert.That(model.Context.IsDisposed).IsTrue();
            }
        });

    /// <summary>Verifies that removing every component through a full mask leaves a valid context with no text.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task RemovingEveryComponentLeavesAValidContext() =>
        Gen.Bool.Array[ValidationContextModel.ComponentCount].SampleAsync(static async flags =>
        {
            using var model = new ValidationContextModel();
            for (var index = 0; index < flags.Length; index++)
            {
                model.Apply(ValidationContextModel.PushCommand, index, flags[index], SampleMessage, 0);
                model.Apply(ValidationContextModel.AddCommand, index, true, string.Empty, 0);
            }

            model.Apply(ValidationContextModel.RemoveManyCommand, 0, true, string.Empty, AllComponentsMask);

            using (Assert.Multiple())
            {
                await Assert.That(model.Context.IsValid).IsTrue();
                await Assert.That(model.Context.Text.Count).IsEqualTo(0);
                await Assert.That(model.Context.Validations.Count).IsEqualTo(0);
            }
        });

    /// <summary>Creates a generator of command tuples that act on the context model.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<(int Command, int Index, bool IsValid, string Message, int Mask)> Commands() =>
        Gen.Select(
            Gen.Int[0, ValidationContextModel.ClearCommand],
            Gen.Int[0, ValidationContextModel.ComponentCount - 1],
            Gen.Bool,
            Gen.String[0, MaxMessageLength],
            Gen.Int[0, AllComponentsMask]);
}
