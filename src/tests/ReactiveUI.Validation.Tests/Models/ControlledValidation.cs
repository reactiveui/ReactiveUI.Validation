// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq.Expressions;
using System.Reactive.Subjects;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests.Models;
#else
namespace ReactiveUI.Validation.Tests.Models;
#endif

/// <summary>A validation component whose state is set by the test through <see cref="Push"/>.</summary>
[System.Diagnostics.DebuggerDisplay("ControlledValidation: {IsValid}")]
internal sealed class ControlledValidation : ObservableValidationBase<TestViewModel, bool>
{
    /// <summary>The states pushed so far, the latest of which is replayed to a late subscriber.</summary>
    private readonly ReplaySubject<IValidationState> _states;

    /// <summary>Initializes a new instance of the <see cref="ControlledValidation"/> class.</summary>
    public ControlledValidation()
        : this(new ReplaySubject<IValidationState>(1))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ControlledValidation"/> class.</summary>
    /// <param name="states">The subject the component observes.</param>
    private ControlledValidation(ReplaySubject<IValidationState> states)
        : base(states) => _states = states;

    /// <summary>Records a view model property as one this component validates.</summary>
    /// <typeparam name="TProp">The property type.</typeparam>
    /// <param name="property">The property expression.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Track<TProp>(Expression<Func<TestViewModel, TProp>> property) => AddProperty(property);

    /// <summary>Gives the component a new validity and message.</summary>
    /// <param name="isValid">Whether the component is valid.</param>
    /// <param name="message">The message of the component.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Push(bool isValid, string message) => _states.OnNext(new ValidationState(isValid, message));
}
