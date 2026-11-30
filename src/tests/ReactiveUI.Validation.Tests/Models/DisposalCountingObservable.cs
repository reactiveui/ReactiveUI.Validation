// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Unit = ReactiveUI.Primitives.RxVoid;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests.Models;
#else
namespace ReactiveUI.Validation.Tests.Models;
#endif

/// <summary>An observable that never emits and counts how many times its subscription is disposed.</summary>
[System.Diagnostics.DebuggerDisplay("DisposalCountingObservable: {Disposals}")]
internal sealed class DisposalCountingObservable : IObservable<Unit>
{
    /// <summary>The number of times a subscription has been disposed.</summary>
    private int _disposals;

    /// <summary>Gets the number of times a subscription has been disposed.</summary>
    public int Disposals => Volatile.Read(ref _disposals);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IDisposable Subscribe(IObserver<Unit> observer) => new Subscription(this);

    /// <summary>Records one disposal.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void RecordDisposal() => Interlocked.Increment(ref _disposals);

    /// <summary>The subscription handed to the subscriber.</summary>
    /// <param name="owner">The observable that counts the disposals.</param>
    private sealed class Subscription(DisposalCountingObservable owner) : IDisposable
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => owner.RecordDisposal();
    }
}
