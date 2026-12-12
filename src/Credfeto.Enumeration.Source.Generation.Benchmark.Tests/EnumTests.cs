using System.Threading.Tasks;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Reports;
using Credfeto.Enumeration.Source.Generation.Benchmark.Tests.Bench;
using FunFair.Test.Common;
using Xunit;

namespace Credfeto.Enumeration.Source.Generation.Benchmark.Tests;

public sealed class EnumTests : LoggingTestBase
{
    public EnumTests(ITestOutputHelper output)
        : base(output) { }

    [Fact]
    public async Task Run_BenchmarksAsync()
    {
        (Summary _, AccumulationLogger logger) = await BenchmarkAsync<EnumBench>(this.CancellationToken());

        this.Output.WriteLine(logger.GetLog());
    }
}
