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
/// A pool of property components over <see cref="PathNode"/> paths, plus one that validates no property, registered
/// on a node's context by commands while a plain model records what is registered and what each component reports.
/// </summary>
[System.Diagnostics.DebuggerDisplay("PathPoolModel: {Members.Count}")]
internal sealed class PathPoolModel : IDisposable
{
    /// <summary>The index of the component that does not validate properties.</summary>
    internal const int PlainIndex = 5;

    /// <summary>The number of components in the pool.</summary>
    internal const int ComponentCount = 6;

    /// <summary>The command that registers a component.</summary>
    internal const int AddCommand = 0;

    /// <summary>The command that removes a component.</summary>
    internal const int RemoveCommand = 1;

    /// <summary>The command that changes what a component reports.</summary>
    internal const int PushCommand = 2;

    /// <summary>The property paths each property component validates.</summary>
    private static readonly string[][] ComponentPaths = [["Left"], ["Left", "Right"], ["Right"], ["Left.Right"], []];

    /// <summary>Initializes a new instance of the <see cref="PathPoolModel"/> class.</summary>
    public PathPoolModel()
    {
        Pool = [.. ComponentPaths.Select(static paths => (IValidationComponent)new PathValidation(paths)), new PlainValidationComponent()];
        Valid = [.. Enumerable.Range(0, ComponentCount).Select(static index => index != PlainIndex)];
        Messages = [.. Enumerable.Repeat(string.Empty, ComponentCount)];
    }

    /// <summary>Gets the node that owns the context.</summary>
    public PathNode Node { get; } = new();

    /// <summary>Gets the components.</summary>
    public IValidationComponent[] Pool { get; }

    /// <summary>Gets the validity each component reports.</summary>
    public bool[] Valid { get; }

    /// <summary>Gets the message each component reports.</summary>
    public string[] Messages { get; }

    /// <summary>Gets the indexes of the registered components, in registration order.</summary>
    public List<int> Members { get; } = [];

    /// <summary>Gets a value indicating whether a component has ever been registered, which is when lookups start to emit.</summary>
    public bool WasPopulated { get; private set; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Node.Dispose();
        foreach (var component in Pool.OfType<IDisposable>())
        {
            component.Dispose();
        }
    }

    /// <summary>Gets a value indicating whether a component is found by a lookup of a property path.</summary>
    /// <param name="index">The component index.</param>
    /// <param name="path">The looked up path.</param>
    /// <param name="strict">True when the component must validate nothing else.</param>
    /// <returns>True when the component matches.</returns>
    internal static bool Matches(int index, string path, bool strict) =>
        index != PlainIndex
        && Array.IndexOf(ComponentPaths[index], path) >= 0
        && (!strict || ComponentPaths[index].Length == 1);

    /// <summary>Applies one command to the node and to the model.</summary>
    /// <param name="command">The kind of command.</param>
    /// <param name="index">The component index.</param>
    /// <param name="isValid">The validity to push.</param>
    /// <param name="message">The message to push.</param>
    internal void Apply(int command, int index, bool isValid, string message)
    {
        if (command == AddCommand)
        {
            if (!Members.Contains(index))
            {
                Node.ValidationContext.Add(Pool[index]);
                Members.Add(index);
                WasPopulated = true;
            }

            return;
        }

        if (command == RemoveCommand)
        {
            Node.ValidationContext.Remove(Pool[index]);
            _ = Members.Remove(index);
            return;
        }

        Valid[index] = isValid;
        Messages[index] = message;
        if (Pool[index] is PathValidation pathValidation)
        {
            pathValidation.Push(isValid, message);
        }
        else
        {
            ((PlainValidationComponent)Pool[index]).Push(isValid, message);
        }
    }
}
