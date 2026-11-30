// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Subjects;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests.Models;
#else
namespace ReactiveUI.Validation.Tests.Models;
#endif

/// <summary>A property validation component over <see cref="PathNode"/> whose property paths and state are set by the test.</summary>
[System.Diagnostics.DebuggerDisplay("PathValidation: {IsValid}")]
internal sealed class PathValidation : ObservableValidationBase<PathNode, bool>
{
    /// <summary>The states pushed so far, the latest of which is replayed to a late subscriber.</summary>
    private readonly ReplaySubject<IValidationState> _states;

    /// <summary>Initializes a new instance of the <see cref="PathValidation"/> class that starts valid.</summary>
    /// <param name="paths">The dotted property paths the component validates.</param>
    public PathValidation(IEnumerable<string> paths)
        : this(paths, new ReplaySubject<IValidationState>(1))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PathValidation"/> class.</summary>
    /// <param name="paths">The dotted property paths the component validates.</param>
    /// <param name="states">The subject the component observes.</param>
    private PathValidation(IEnumerable<string> paths, ReplaySubject<IValidationState> states)
        : base(states)
    {
        _states = states;
        foreach (var path in paths)
        {
            AddProperty(PathNode.Lambda(path));
        }

        Push(true, string.Empty);
    }

    /// <summary>Gives the component a new validity and message.</summary>
    /// <param name="isValid">Whether the component is valid.</param>
    /// <param name="message">The message of the component.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Push(bool isValid, string message) => _states.OnNext(new ValidationState(isValid, message));
}
