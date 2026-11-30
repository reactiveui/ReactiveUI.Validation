// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using CsCheck;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for property path extraction and the property lookups built on it.</summary>
public class ExpressionExtensionsTests
{
    /// <summary>The largest number of members in a generated chain.</summary>
    private const int MaxDepth = 6;

    /// <summary>The largest number of property paths a component tracks.</summary>
    private const int MaxTracked = 4;

    /// <summary>Verifies that the path of a member chain is its member names joined with dots.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PathIsTheMemberNamesJoinedWithDots() =>
        Members().SampleAsync(static async members =>
        {
            var parameter = Expression.Parameter(typeof(PathNode), "x");

            await Assert.That(PathNode.Chain(parameter, members).GetPropertyPath()).IsEqualTo(string.Join('.', members));
        });

    /// <summary>Verifies that the path stops at the first node that is not a member access.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task PathStopsAtTheFirstNodeThatIsNotAMember() =>
        Gen.Select(Members(), Gen.OneOf(PathNode.LeftName, PathNode.RightName)).SampleAsync(static async (members, last) =>
        {
            var parameter = Expression.Parameter(typeof(PathNode), "x");
            var converted = Expression.Convert(PathNode.Chain(parameter, members), typeof(PathNode));

            using (Assert.Multiple())
            {
                await Assert.That(converted.GetPropertyPath()).IsEqualTo(string.Empty);
                await Assert.That(Expression.Property(converted, last).GetPropertyPath()).IsEqualTo(last);
            }
        });

    /// <summary>Verifies that a chain rooted at a static member has no parent to read and is refused.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ChainRootedAtAStaticMemberThrows() =>
        Members().SampleAsync(static async members =>
        {
            var shared = Expression.Property(null, typeof(PathNode), nameof(PathNode.Shared));
            var chain = members.Aggregate((Expression)shared, Expression.Property);

            await Assert.That(() => chain.GetPropertyPath()).Throws<ArgumentException>();
        });

    /// <summary>Verifies that ContainsProperty agrees with a lookup of the path by name, with and without exclusivity.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Task ContainsPropertyMatchesTheTrackedPathSet() =>
        Gen.Select(Members().Array[0, MaxTracked], Members(), Gen.Bool).SampleAsync(static async (tracked, lookup, exclusively) =>
        {
            using var component = new PathValidation(tracked.Select(static members => string.Join('.', members)));
            var path = string.Join('.', lookup);
            var model = tracked.Select(static members => string.Join('.', members)).ToHashSet(StringComparer.Ordinal);
            var expected = model.Contains(path) && (!exclusively || model.Count == 1);

            using (Assert.Multiple())
            {
                await Assert.That(component.ContainsProperty(PathNode.Lambda(path), exclusively)).IsEqualTo(expected);
                await Assert.That(component.ContainsProperty(PathNode.Lambda(path))).IsEqualTo(model.Contains(path));
                await Assert.That(component.ContainsPropertyName(path, exclusively)).IsEqualTo(expected);
            }
        });

    /// <summary>Creates a generator of member name chains.</summary>
    /// <returns>The generator.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Gen<string[]> Members() => Gen.OneOf(PathNode.LeftName, PathNode.RightName).Array[0, MaxDepth];
}
