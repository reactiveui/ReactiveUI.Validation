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

/// <summary>A validation component that does not validate properties, so lookups by property must skip it.</summary>
[System.Diagnostics.DebuggerDisplay("PlainValidationComponent: {IsValid}")]
internal sealed class PlainValidationComponent : IValidationComponent
{
    /// <summary>The states pushed so far, the latest of which is replayed to a late subscriber.</summary>
    private readonly ReplaySubject<IValidationState> _states = new(1);

    /// <summary>Initializes a new instance of the <see cref="PlainValidationComponent"/> class that starts invalid.</summary>
    public PlainValidationComponent() => Push(false, string.Empty);

    /// <inheritdoc/>
    public IValidationText? Text { get; private set; }

    /// <inheritdoc/>
    public bool IsValid { get; private set; }

    /// <inheritdoc/>
    public IObservable<IValidationState> ValidationStatusChange => _states;

    /// <summary>Gives the component a new validity and message.</summary>
    /// <param name="isValid">Whether the component is valid.</param>
    /// <param name="message">The message of the component.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Push(bool isValid, string message)
    {
        IsValid = isValid;
        Text = ValidationText.Create(message);
        _states.OnNext(new ValidationState(isValid, Text));
    }
}
