// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq.Expressions;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests.Models;
#else
namespace ReactiveUI.Validation.Tests.Models;
#endif

/// <summary>A recursive view model whose members all have the type of the view model, so any chain of members is well typed.</summary>
[System.Diagnostics.DebuggerDisplay("PathNode")]
internal sealed class PathNode : ReactiveObject, IValidatableViewModel, IDisposable
{
    /// <summary>The name of the left member.</summary>
    internal const string LeftName = nameof(Left);

    /// <summary>The name of the right member.</summary>
    internal const string RightName = nameof(Right);

    /// <summary>Gets or sets the left node.</summary>
    public PathNode? Left
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Gets or sets the right node.</summary>
    public PathNode? Right
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <inheritdoc/>
    public IValidationContext ValidationContext { get; } = new ValidationContext(ImmediateSequencer.Instance);

    /// <summary>Gets or sets a static member, which has no parent expression.</summary>
    internal static PathNode? Shared { get; set; }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => ValidationContext.Dispose();

    /// <summary>Builds the body of a lambda that reads a chain of members from a parameter.</summary>
    /// <param name="parameter">The root parameter.</param>
    /// <param name="members">The member names, each <see cref="LeftName"/> or <see cref="RightName"/>.</param>
    /// <returns>The member access chain, or the parameter when there are no members.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Expression Chain(ParameterExpression parameter, IEnumerable<string> members) =>
        members.Aggregate((Expression)parameter, Expression.Property);

    /// <summary>Builds a lambda that reads a dotted path of members.</summary>
    /// <param name="path">The dotted path, empty for the parameter itself.</param>
    /// <returns>The lambda.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static Expression<Func<PathNode, PathNode?>> Lambda(string path)
    {
        var parameter = Expression.Parameter(typeof(PathNode), "x");
        var members = path.Length == 0 ? [] : path.Split('.');
        return Expression.Lambda<Func<PathNode, PathNode?>>(Chain(parameter, members), parameter);
    }
}
