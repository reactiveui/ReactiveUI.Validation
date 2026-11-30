// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="ValidationTextFormatterResolver"/>.</summary>
public partial class ValidationTextFormatterResolverTests
{
    /// <summary>The largest number of registrations generated.</summary>
    private const int MaxRegistrations = 8;

    /// <summary>Verifies that the last non-null registration wins and that the default is used when there is none.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task ResolveReturnsTheLastNonNullRegistrationOrTheDefault()
    {
        var generator = Gen.Bool.Array[0, MaxRegistrations];

        await generator.SampleAsync(static async present =>
        {
            var registrations = present
                .Select(static (isPresent, index) => isPresent ? new ConstFormatter(index.ToString()) : null)
                .ToArray();
            var expected = registrations.LastOrDefault(static formatter => formatter is not null);
            var resolver = new StrictDependencyResolver([.. registrations.Select(static formatter => (object)formatter!)]);

            var resolved = ValidationTextFormatterResolver.Resolve(resolver);

            await Assert.That(ReferenceEquals(resolved, (object?)expected ?? SingleLineFormatter.Default)).IsTrue();
        });
    }
}
