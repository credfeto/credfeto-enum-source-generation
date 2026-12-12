using System.Threading.Tasks;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Reports;
using Credfeto.Enumeration.Source.Generation.Benchmark.Tests.Bench;
using FunFair.Test.Common;
using Xunit;

namespace Credfeto.Enumeration.Source.Generation.Benchmark.Tests;

public sealed class EqualityTests : LoggingTestBase
{
    public EqualityTests(ITestOutputHelper output)
        : base(output) { }

    [Fact]
    public async Task Run_BenchmarksAsync()
    {
        (Summary _, AccumulationLogger logger) = await BenchmarkAsync<EqualityBench>(this.CancellationToken());

        this.Output.WriteLine(logger.GetLog());
    }
}
