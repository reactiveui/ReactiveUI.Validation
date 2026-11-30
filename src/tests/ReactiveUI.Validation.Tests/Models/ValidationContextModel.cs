// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests.Models;
#else
namespace ReactiveUI.Validation.Tests.Models;
#endif

/// <summary>
/// Drives a <see cref="ValidationContext"/> through commands while keeping a plain list model of the
/// components that are registered and what each one reports.
/// </summary>
[System.Diagnostics.DebuggerDisplay("ValidationContextModel: {MemberCount}")]
internal sealed class ValidationContextModel : IDisposable
{
    /// <summary>The command that registers a component.</summary>
    public const int AddCommand = 0;

    /// <summary>The command that removes one component.</summary>
    public const int RemoveCommand = 1;

    /// <summary>The command that removes the components selected by a bit mask.</summary>
    public const int RemoveManyCommand = 2;

    /// <summary>The command that changes what a component reports.</summary>
    public const int PushCommand = 3;

    /// <summary>The command that clears every rule of the view model.</summary>
    public const int ClearCommand = 4;

    /// <summary>The number of components the model can register.</summary>
    public const int ComponentCount = 6;

    /// <summary>The view model that owns the context.</summary>
    private readonly TestViewModel _viewModel = new();

    /// <summary>The components that can be registered.</summary>
    private readonly ControlledValidation[] _components = new ControlledValidation[ComponentCount];

    /// <summary>The validity each component reports.</summary>
    private readonly bool[] _valid = new bool[ComponentCount];

    /// <summary>The message each component reports.</summary>
    private readonly string[] _messages = new string[ComponentCount];

    /// <summary>The indexes of the registered components, in registration order.</summary>
    private readonly List<int> _members = [];

    /// <summary>The subscriptions that observe the context.</summary>
    private readonly List<IDisposable> _subscriptions = [];

    /// <summary>Initializes a new instance of the <see cref="ValidationContextModel"/> class.</summary>
    public ValidationContextModel()
    {
        for (var index = 0; index < ComponentCount; index++)
        {
            _components[index] = new();
            _valid[index] = true;
            _messages[index] = string.Empty;
            _components[index].Push(true, string.Empty);
        }

        Context = (ValidationContext)_viewModel.ValidationContext;
        LastValid = true;
        _subscriptions.Add(Context.Valid.Subscribe(value => LastValid = value));
        _subscriptions.Add(Context.ValidationStatusChange.Subscribe(state => LastState = state));
    }

    /// <summary>Gets the context under test.</summary>
    public ValidationContext Context { get; }

    /// <summary>Gets the latest value seen on <see cref="ValidationContext.Valid"/>.</summary>
    public bool LastValid { get; private set; }

    /// <summary>Gets the latest value seen on <see cref="ValidationContext.ValidationStatusChange"/>.</summary>
    public IValidationState? LastState { get; private set; }

    /// <summary>Gets the number of registered components in the model.</summary>
    public int MemberCount => _members.Count;

    /// <summary>Gets the registered components in registration order.</summary>
    public IEnumerable<IValidationComponent> ExpectedMembers => _members.Select(index => (IValidationComponent)_components[index]);

    /// <summary>Gets a value indicating whether every registered component is valid.</summary>
    public bool ExpectedIsValid => _members.TrueForAll(index => _valid[index]);

    /// <summary>Gets the messages of the invalid registered components in registration order.</summary>
    public string[] ExpectedText => [.. _members.Where(index => !_valid[index]).Select(index => _messages[index])];

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _viewModel.Dispose();
        foreach (var component in _components)
        {
            component.Dispose();
        }
    }

    /// <summary>Registers a component in the context and the model, ignoring one that is already registered.</summary>
    /// <param name="index">The component index.</param>
    internal void Add(int index)
    {
        if (_members.Contains(index))
        {
            return;
        }

        Context.Add(_components[index]);
        _members.Add(index);
    }

    /// <summary>Applies one command to the context and the model.</summary>
    /// <param name="command">The kind of command.</param>
    /// <param name="index">The component index the command targets.</param>
    /// <param name="isValid">The validity to push.</param>
    /// <param name="message">The message to push.</param>
    /// <param name="mask">The bit mask of components for the many removal.</param>
    internal void Apply(int command, int index, bool isValid, string message, int mask)
    {
        switch (command)
        {
            case AddCommand:
            {
                Add(index);
                break;
            }

            case RemoveCommand:
            {
                Context.Remove(_components[index]);
                _ = _members.Remove(index);
                break;
            }

            case RemoveManyCommand:
            {
                var selected = Enumerable.Range(0, ComponentCount).Where(bit => (mask & (1 << bit)) != 0).ToList();
                Context.RemoveMany(selected.Select(bit => (IValidationComponent)_components[bit]));
                _ = _members.RemoveAll(selected.Contains);
                break;
            }

            case PushCommand:
            {
                _valid[index] = isValid;
                _messages[index] = message;
                _components[index].Push(isValid, message);
                break;
            }

            default:
            {
                _viewModel.ClearValidationRules();
                _members.Clear();
                break;
            }
        }
    }
}
