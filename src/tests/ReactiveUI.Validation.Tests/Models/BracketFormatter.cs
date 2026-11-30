// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests.Models;
#else
namespace ReactiveUI.Validation.Tests.Models;
#endif

/// <summary>A formatter that joins the items of a validation text with commas inside square brackets.</summary>
internal sealed class BracketFormatter : IValidationTextFormatter<string>
{
    /// <summary>Formats the text as its items joined with commas inside square brackets.</summary>
    /// <param name="validationText">The validation text to format.</param>
    /// <returns>The formatted text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string Format(IValidationText validationText) => Wrap(validationText);

    /// <summary>Formats the items of a text the way <see cref="Format"/> does.</summary>
    /// <param name="items">The items.</param>
    /// <returns>The formatted text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static string Wrap(IEnumerable<string> items) => $"[{string.Join(",", items)}]";
}
