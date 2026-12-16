// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace ReactiveUI.Validation.Benchmarks;

/// <summary>Measures adding validation rules to a view model and re-validating after a property change.</summary>
[MemoryDiagnoser]
[System.Diagnostics.DebuggerDisplay("ValidationRuleBenchmarks: {RuleCount} rules")]
public class ValidationRuleBenchmarks : IDisposable
{
    /// <summary>The name that fails every rule.</summary>
    private const string InvalidName = "";

    /// <summary>The name that passes every rule.</summary>
    private const string ValidName = "Ada";

    /// <summary>The error message shared by every rule.</summary>
    private const string NameRequiredMessage = "Name is required.";

    /// <summary>The form that holds the rules.</summary>
    private BenchmarkForm _form = null!;

    /// <summary>Whether the next property change makes the name valid.</summary>
    private bool _nextNameIsValid = true;

    /// <summary>Gets or sets the number of rules attached to the name property.</summary>
    [Params(1, 10, 100)]
    public int RuleCount { get; set; }

    /// <summary>Creates a form with <see cref="RuleCount"/> rules on the name property.</summary>
    [GlobalSetup]
    public void CreateFormWithRules()
    {
        // Each benchmark runs in its own process, so ReactiveUI is set up here and not in Program.Main.
        _ = RxAppBuilder.CreateReactiveUIBuilder().WithCoreServices().BuildApp();
        _form = new BenchmarkForm { Name = InvalidName };
        AddRules(_form, RuleCount);
    }

    /// <summary>Disposes the form and its validation context.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Adds <see cref="RuleCount"/> rules to a new form.</summary>
    /// <returns>The number of rules in the validation context.</returns>
    [Benchmark]
    public int AddRulesToNewForm()
    {
        using var form = new BenchmarkForm { Name = InvalidName };
        AddRules(form, RuleCount);
        return form.ValidationContext.Validations.Count;
    }

    /// <summary>Changes the name so every rule re-validates, then reads the combined validity.</summary>
    /// <returns>Whether the form is valid after the change.</returns>
    [Benchmark]
    public bool ChangePropertyAndReadValidity()
    {
        _form.Name = _nextNameIsValid ? ValidName : InvalidName;
        _nextNameIsValid = !_nextNameIsValid;
        return _form.ValidationContext.GetIsValid();
    }

    /// <summary>Disposes the form and its validation context.</summary>
    /// <param name="disposing">Whether managed resources are being disposed.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _form.Dispose();
        }
    }

    /// <summary>Attaches a number of identical rules to the name property.</summary>
    /// <param name="form">The form to add the rules to.</param>
    /// <param name="count">The number of rules to add.</param>
    private static void AddRules(BenchmarkForm form, int count)
    {
        for (var i = 0; i < count; i++)
        {
            _ = form.ValidationRule(static x => x.Name, static name => !string.IsNullOrWhiteSpace(name), NameRequiredMessage);
        }
    }
}
