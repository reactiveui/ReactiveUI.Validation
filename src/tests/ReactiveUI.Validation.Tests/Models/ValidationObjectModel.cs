// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests.Models;
#else
namespace ReactiveUI.Validation.Tests.Models;
#endif

/// <summary>
/// Drives an <see cref="IndeiTestViewModel"/> through commands while keeping a plain model of the components
/// that are registered, the properties each one validates, and what each one reports.
/// </summary>
[System.Diagnostics.DebuggerDisplay("ValidationObjectModel: {_members.Count}")]
internal sealed class ValidationObjectModel : IDisposable
{
    /// <summary>The command that registers a component.</summary>
    public const int AddCommand = 0;

    /// <summary>The command that removes one component.</summary>
    public const int RemoveCommand = 1;

    /// <summary>The command that changes what a component reports.</summary>
    public const int PushCommand = 2;

    /// <summary>The command that clears every rule.</summary>
    public const int ClearCommand = 3;

    /// <summary>The number of components the model can register.</summary>
    public const int ComponentCount = 4;

    /// <summary>The path of the first property components can validate.</summary>
    public const string NameProperty = "Name";

    /// <summary>The path of the second property components can validate.</summary>
    public const string SecondProperty = "Name2";

    /// <summary>The property names each component validates.</summary>
    private static readonly string[][] ComponentProperties = [[NameProperty], [SecondProperty], [NameProperty, SecondProperty], []];

    /// <summary>The components that can be registered.</summary>
    private readonly ControlledValidation[] _components = new ControlledValidation[ComponentCount];

    /// <summary>The validity each component reports.</summary>
    private readonly bool[] _valid = new bool[ComponentCount];

    /// <summary>The message each component reports.</summary>
    private readonly string[] _messages = new string[ComponentCount];

    /// <summary>The indexes of the registered components, in registration order.</summary>
    private readonly List<int> _members = [];

    /// <summary>The names of the properties of the raised error changes since they were last cleared.</summary>
    private readonly List<string> _raised = [];

    /// <summary>Initializes a new instance of the <see cref="ValidationObjectModel"/> class.</summary>
    public ValidationObjectModel()
    {
        ViewModel = new(new BracketFormatter());
        ViewModel.ErrorsChanged += (_, args) => _raised.Add(args.PropertyName!);
        for (var index = 0; index < ComponentCount; index++)
        {
            var component = new ControlledValidation();
            foreach (var name in ComponentProperties[index])
            {
                if (string.Equals(name, NameProperty, StringComparison.Ordinal))
                {
                    component.Track(static vm => vm.Name);
                }
                else
                {
                    component.Track(static vm => vm.Name2);
                }
            }

            _components[index] = component;
            _valid[index] = true;
            _messages[index] = string.Empty;
            component.Push(true, string.Empty);
        }
    }

    /// <summary>Gets the view model under test.</summary>
    public IndeiTestViewModel ViewModel { get; }

    /// <summary>Gets the error change names raised by the last command.</summary>
    public IReadOnlyList<string> Raised => _raised;

    /// <summary>Gets a value indicating whether any registered component is invalid.</summary>
    public bool ExpectedHasErrors => _members.Exists(index => !_valid[index]);

    /// <summary>Gets the invalid registered components in registration order.</summary>
    public IEnumerable<IValidationComponent> ExpectedInvalidMembers => _members.Where(index => !_valid[index]).Select(index => (IValidationComponent)_components[index]);

    /// <inheritdoc/>
    public void Dispose()
    {
        ViewModel.Dispose();
        foreach (var component in _components)
        {
            component.Dispose();
        }
    }

    /// <summary>Gets the names of the properties of a component, in the order the component tracks them.</summary>
    /// <param name="index">The component index.</param>
    /// <returns>The property names.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string[] PropertiesOf(int index) => ComponentProperties[index];

    /// <summary>Gets the formatted errors the model expects for a property name.</summary>
    /// <param name="propertyName">The property name, where null or empty means every property.</param>
    /// <returns>The formatted texts, in registration order.</returns>
    internal string[] ExpectedErrors(string? propertyName) =>
    [
        .. _members
            .Where(index => !_valid[index] && (string.IsNullOrEmpty(propertyName) || Array.IndexOf(ComponentProperties[index], propertyName) >= 0))
            .Select(index => BracketFormatter.Wrap([_messages[index]])),
    ];

    /// <summary>Gets the errors the view model reports for a property name.</summary>
    /// <param name="propertyName">The property name.</param>
    /// <returns>The formatted texts.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal string[] ActualErrors(string? propertyName) => [.. ViewModel.GetErrors(propertyName).Cast<string>()];

    /// <summary>Applies one command to the view model and the model.</summary>
    /// <param name="command">The kind of command.</param>
    /// <param name="index">The component index the command targets.</param>
    /// <param name="isValid">The validity to push.</param>
    /// <param name="message">The message to push.</param>
    internal void Apply(int command, int index, bool isValid, string message)
    {
        _raised.Clear();
        switch (command)
        {
            case AddCommand:
            {
                if (!_members.Contains(index))
                {
                    ViewModel.ValidationContext.Add(_components[index]);
                    _members.Add(index);
                }

                break;
            }

            case RemoveCommand:
            {
                ViewModel.ValidationContext.Remove(_components[index]);
                _ = _members.Remove(index);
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
                ViewModel.ClearValidationRules();
                _members.Clear();
                break;
            }
        }
    }

    /// <summary>Gets a value indicating whether a component is registered.</summary>
    /// <param name="index">The component index.</param>
    /// <returns>True when the component is registered.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool IsMember(int index) => _members.Contains(index);
}
