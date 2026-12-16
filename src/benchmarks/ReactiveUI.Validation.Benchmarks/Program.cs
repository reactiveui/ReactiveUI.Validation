// Copyright (c) ReactiveUI and Contributors. All rights reserved.
// ReactiveUI and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using BenchmarkDotNet.Running;

namespace ReactiveUI.Validation.Benchmarks;

/// <summary>Runs the ReactiveUI.Validation benchmarks.</summary>
internal static class Program
{
    /// <summary>Starts the benchmark switcher so a benchmark can be chosen with <c>--filter</c>.</summary>
    /// <param name="args">The BenchmarkDotNet command line arguments.</param>
    internal static void Main(string[] args) =>
        _ = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
}
