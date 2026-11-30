// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;

#if REACTIVE_SHIM
namespace ReactiveUI.Validation.Reactive.Tests;
#else
namespace ReactiveUI.Validation.Tests;
#endif

/// <summary>Property tests for <see cref="SingleLineFormatter"/>.</summary>
public class SingleLineFormatterTests
{
    /// <summary>The largest number of messages generated.</summary>
    private const int MaxItems = 20;

    /// <summary>Verifies that formatting joins the messages with the configured separator.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task FormatJoinsMessagesWithSeparator()
    {
        var generator = Gen.Select(Gen.String[0, 5].Array[0, MaxItems], Gen.String[0, 3]);

        await generator.SampleAsync(static async (messages, separator) =>
        {
            var formatter = new SingleLineFormatter(separator);

            var line = formatter.Format(ValidationText.Create(messages));

            await Assert.That(line).IsEqualTo(string.Join(separator, messages));
        });
    }

    /// <summary>Verifies that a null separator concatenates the messages, and that no messages or one empty message format as empty for any separator.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task NullSeparatorConcatenatesAndNoneAndEmptyFormatAsEmpty()
    {
        var generator = Gen.Select(Gen.String[0, 5].Array[0, MaxItems], Gen.String[0, 3].Null());

        await generator.SampleAsync(static async (messages, separator) =>
        {
            using (Assert.Multiple())
            {
                await Assert.That(new SingleLineFormatter().Format(ValidationText.Create(messages))).IsEqualTo(string.Concat(messages));
                await Assert.That(new SingleLineFormatter(separator).Format(ValidationText.None)).IsEqualTo(string.Empty);
                await Assert.That(new SingleLineFormatter(separator).Format(ValidationText.Empty)).IsEqualTo(string.Empty);
            }
        });
    }

    /// <summary>Verifies that the default formatter joins with a single space and null formats as empty.</summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Test]
    public async Task DefaultFormatterJoinsWithSpaceAndFormatsNullAsEmpty()
    {
        var generator = Gen.String[0, 5].Array[0, MaxItems];

        await generator.SampleAsync(static async messages =>
        {
            using (Assert.Multiple())
            {
                await Assert.That(SingleLineFormatter.Default.Format(ValidationText.Create(messages))).IsEqualTo(string.Join(' ', messages));
                await Assert.That(SingleLineFormatter.Default.Format(null)).IsEqualTo(string.Empty);
            }
        });
    }
}
