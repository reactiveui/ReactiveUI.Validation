// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Validation.Benchmarks;

/// <summary>A view model with one property to validate.</summary>
[System.Diagnostics.DebuggerDisplay("BenchmarkForm: {Name}")]
public sealed class BenchmarkForm : ReactiveValidationObject
{
    /// <summary>Initializes a new instance of the <see cref="BenchmarkForm"/> class.</summary>
    public BenchmarkForm()
        : base(Immediate.Instance)
    {
    }

    /// <summary>Gets or sets the name to validate.</summary>
    public string? Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }
}
