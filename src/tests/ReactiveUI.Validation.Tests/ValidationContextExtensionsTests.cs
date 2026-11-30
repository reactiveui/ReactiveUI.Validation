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

/// <summary>Property tests for the property filtered lookups over a <see cref="ValidationContext"/>.</summary>
public class ValidationContextExtensionsTests
{
    /// <summary>The largest number of commands in a sequence.</summary>
    private const int MaxCommands = 25;

    /// <summary>The largest length of a generated message.</summary>
    private const int MaxMessageLength = 4;

    /// <summary>The paths a lookup can ask for.</summary>
    private static readonly string[] LookupPaths = ["Left", "Right", "Left.Right", "Right.Left", string.Empty];

    /// <summary>Verifies that the observed states are those of the matching components, in context order, after random changes.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ObserveForReportsTheMatchingComponents() =>
        Gen.Select(Commands().Array[0, MaxCommands], Gen.OneOf(LookupPaths), Gen.Bool).SampleAsync(static async (commands, path, strict) =>
        {
            using var model = new PathPoolModel();
            IList<IValidationState> latest = [];
            using var subscription = model.Node.ValidationContext.ObserveFor(PathNode.Lambda(path), strict).Subscribe(states => latest = states);

            foreach (var (command, index, isValid, message) in commands)
            {
                model.Apply(command, index, isValid, message);

                if (!model.WasPopulated)
                {
                    // A context that never held a component has no change set to react to, so nothing is emitted yet.
                    await Assert.That(latest.Count).IsEqualTo(0);
                    continue;
                }

                var matching = model.Members.Where(member => PathPoolModel.Matches(member, path, strict)).ToList();
                if (matching.Count == 0)
                {
                    using (Assert.Multiple())
                    {
                        await Assert.That(latest.Count).IsEqualTo(1);
                        await Assert.That(latest[0].IsValid).IsTrue();
                    }

                    continue;
                }

                await Assert.That(latest.Count).IsEqualTo(matching.Count);
                for (var position = 0; position < matching.Count; position++)
                {
                    using (Assert.Multiple())
                    {
                        await Assert.That(latest[position].IsValid).IsEqualTo(model.Valid[matching[position]]);
                        await Assert.That(latest[position].Text.ToArray()).IsEquivalentTo([model.Messages[matching[position]]], CollectionOrdering.Matching);
                    }
                }
            }
        });

    /// <summary>Verifies that clearing the rules of a property removes the components that validate it and nothing else.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ClearingARuleRemovesOnlyTheComponentsForThatProperty() =>
        Gen.Select(Commands().Array[0, MaxCommands], Gen.OneOf(LookupPaths)).SampleAsync(static async (commands, path) =>
        {
            using var model = new PathPoolModel();
            foreach (var (command, index, isValid, message) in commands)
            {
                model.Apply(command, index, isValid, message);
            }

            model.Node.ClearValidationRules(PathNode.Lambda(path));

            var expected = model.Members.Where(member => !PathPoolModel.Matches(member, path, strict: false)).Select(member => model.Pool[member]).ToArray();

            await Assert.That(model.Node.ValidationContext.Validations.Items.ToArray()).IsEquivalentTo(expected, CollectionOrdering.Matching);
        });

    /// <summary>Creates a generator of commands that act on the pool.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<(int Command, int Index, bool IsValid, string Message)> Commands() =>
        Gen.Select(Gen.Int[PathPoolModel.AddCommand, PathPoolModel.PushCommand], Gen.Int[0, PathPoolModel.ComponentCount - 1], Gen.Bool, Gen.String[0, MaxMessageLength]);
}
