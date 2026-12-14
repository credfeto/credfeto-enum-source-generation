# .NET Examples

[Back to .NET Instructions](dotnet.instructions.md) | [Back to Global Instructions Index](index.md)

Load this file when writing DI setup tests deriving from `DependencyInjectionTestsBase`, source-generated logging methods that need an `IsEnabled` guard, or any unit test, to check it is not unfalsifiable, and when writing property-based tests, a fuzz harness or a Stryker.NET mutation testing configuration.

## Registering Mocked Services

Use `.AddMockedService<T>()` instead of concrete inner classes or `Substitute.For<T>()`:

```csharp
// ✅ Correct
private static IServiceCollection Configure(IServiceCollection services)
{
    return services.AddMyModule()
                   .AddMockedService<IFoo>()
                   .AddMockedService<IBar>();
}
```

## Registering Mocked IOptions\<T\>

Use `.AddMockedService<IOptions<TOptions>>(static o => o.Value.Returns(new TOptions()))`:

```csharp
// ✅ Correct
.AddMockedService<IOptions<MyOptions>>(static o => o.Value.Returns(new MyOptions()))

// ❌ Wrong
.AddSingleton<IOptions<MyOptions>>(Options.Create(new MyOptions()))
```

## Source-Generated Logging with Guards

Guard expensive log arguments inside the logging extensions class, with a `public` wrapper that checks `IsEnabled` and a `private` `[LoggerMessage]` method of the same name:

```csharp
// ❌ Wrong: ToString() and Successful() run even when Information is disabled (CA1873)
this._logger.LogDecryptCompleted(address.ToString(), timer.Successful().TotalMilliseconds);

// ❌ Wrong: the guard sits in business logic
if (this._logger.IsEnabled(LogLevel.Information))
{
    this._logger.LogDecryptCompleted(address.ToString(), timer.Successful().TotalMilliseconds);
}
```

```csharp
// ✅ Correct: the caller logs unconditionally
this._logger.LogDecryptCompleted(address, timer);
```

```csharp
// ✅ Correct: the guard lives in the logging extensions class
namespace MyApp.Wallets.LoggingExtensions;

internal static partial class WalletDecryptorLoggingExtensions
{
    public static void LogDecryptCompleted(this ILogger<WalletDecryptor> logger, AccountAddress address, SimpleExecutionTimer timer)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogDecryptCompleted(address.ToString(), timer.Successful().TotalMilliseconds);
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "Decrypted wallet {Address} in {ElapsedMilliseconds} ms")]
    private static partial void LogDecryptCompleted(this ILogger<WalletDecryptor> logger, string address, double elapsedMilliseconds);
}
```

## Unfalsifiable Tests

An [unfalsifiable test](agent-roles.instructions.md#unfalsifiable-tests) passes whatever the production code does. Ask of every test: "What change to the production code would make this test fail?" If the answer is none, or only a change the compiler would already reject, remove the test or rewrite it to exercise behaviour through the code under test.

### Interface Members by Reflection

```csharp
// ❌ Wrong: a missing or renamed member is already a compile error, and nameof would not even compile without it
[Fact]
public void InterfaceHasTryParseMethod()
{
    MethodInfo? method = typeof(IAccountAddressParser).GetMethod(nameof(IAccountAddressParser.TryParse));

    Assert.NotNull(method);
}
```

```csharp
// ✅ Correct: fails if the implementation accepts an address it should reject
[Fact]
public void TryParseRejectsAddressWithoutPrefix()
{
    IAccountAddressParser parser = new AccountAddressParser();

    bool parsed = parser.TryParse(value: "1234567890abcdef1234567890abcdef12345678", out AccountAddress? address);

    Assert.False(parsed, userMessage: "Address without 0x prefix should be rejected");
    Assert.Null(address);
}
```

### Constructor Stores Its Arguments

```csharp
// ❌ Wrong: Customer is a positional record, so the compiler generates the assignment the test checks
[Fact]
public void ConstructorStoresName()
{
    Customer customer = new(Name: "Alice", Email: "alice@example.com");

    Assert.Equal(expected: "Alice", actual: customer.Name);
}
```

```csharp
// ✅ Correct: when the constructor has logic, such as normalisation, test that logic; when it has none, write no test for it
[Fact]
public void ConstructorNormalisesToLowerCase()
{
    EmailAddress email = new(value: "Alice@Example.com");

    Assert.Equal(expected: "alice@example.com", actual: email.Value);
}
```

### Mock Returns the Configured Value

```csharp
// ❌ Wrong: no production code runs; the test checks NSubstitute, not the application
[Fact]
public void TimeSourceReturnsConfiguredTime()
{
    ICurrentTimeSource timeSource = GetSubstitute<ICurrentTimeSource>();
    timeSource.UtcNow()
              .Returns(IssuedAt);

    Assert.Equal(expected: IssuedAt, actual: timeSource.UtcNow());
}
```

```csharp
// ✅ Correct: the mock feeds the code under test, and the test checks what that code does with the value
[Fact]
public void TokenIsExpiredAfterItsLifetime()
{
    ICurrentTimeSource timeSource = GetSubstitute<ICurrentTimeSource>();
    timeSource.UtcNow()
              .Returns(IssuedAt.AddMinutes(16));
    TokenValidator validator = new(timeSource: timeSource, lifetime: TimeSpan.FromMinutes(15));

    Assert.True(validator.IsExpired(issuedAt: IssuedAt), userMessage: "Token older than its lifetime should be expired");
}
```

### Tautologies and Guaranteed Values

```csharp
// ❌ Wrong: a constant compared with itself, and the expected value re-derived with the code under test
Assert.Equal(expected: Limits.MaximumPageSize, actual: Limits.MaximumPageSize);
Assert.Equal(expected: PriceCalculator.Total(order), actual: PriceCalculator.Total(order));

// ❌ Wrong: new never returns null, and the non-nullable type already says so
Assert.NotNull(new OrderBuilder());
```

```csharp
// ✅ Correct: the expected value is worked out independently of the code under test
Assert.Equal(expected: 23.50m, actual: PriceCalculator.Total(OrderWithItemsPriced(10.00m, 13.50m)));
```

### Legitimate Exceptions

These can fail for a change the compiler accepts, so they are not unfalsifiable:

- DI registration tests deriving from `DependencyInjectionTestsBase` (see [Registering Mocked Services](#registering-mocked-services)): a missing or wrong registration is a runtime failure, not a compile error.
- Tests of source generators and analyzers, whose output or diagnostics the compiler does not check against intent.
- Public API snapshot tests that pin a library's published surface.
- Contract or serialisation tests that pin a wire format:

```csharp
// ✅ Legitimate: renaming the property, or changing its JsonPropertyName, compiles but breaks every client
[Fact]
public void SerialisesAccountIdWithWireName()
{
    string json = JsonSerializer.Serialize(value: new AccountDto(AccountId: 42), jsonTypeInfo: AppJsonContext.Default.AccountDto);

    Assert.Equal(expected: "{\"accountId\":42}", actual: json);
}
```

## Property-Based Tests

See [Property-Based and Fuzz Testing](dotnet.instructions.md#property-based-and-fuzz-testing-mandatory) for the rules.

### CsCheck

```csharp
// ❌ Wrong: the expected value is worked out with the code under test, so the property can never fail
[Fact]
public void TotalMatchesCalculator()
{
    Gen.Decimal[0m, 1000m].Array.Sample(prices => PriceCalculator.Total(prices) == PriceCalculator.Total(prices));
}
```

```csharp
// ✅ Correct: a round trip checked against the original input
[Fact]
public void ParseReversesFormat()
{
    Gen.Select(Gen.Int[0, 255], Gen.Int[0, 255], Gen.Int[0, 255], Gen.Int[0, 255], static (a, b, c, d) => new IpV4Address(a, b, c, d))
       .Sample(static address => Assert.Equal(expected: address, actual: IpV4Address.Parse(address.ToString())));
}

// ✅ Correct: an invariant that holds for any input, including empty and non-ASCII strings
[Fact]
public void SlugNeverContainsWhitespace()
{
    Gen.String.Sample(static text => !Slug.Create(text).Any(char.IsWhiteSpace));
}
```

```csharp
// ✅ Correct: the shrunk input from a failure, pinned as a regression test once the seed has reproduced it
[Fact]
public void ParseRejectsLeadingZeroOctet()
{
    bool parsed = IpV4Address.TryParse(value: "01.2.3.4", out IpV4Address? address);

    Assert.False(parsed, userMessage: "An octet with a leading zero should be rejected");
    Assert.Null(address);
}
```

### FsCheck

```csharp
// ✅ Correct: FsCheck generates the inputs from the parameter types
[Property]
public bool DecodeReversesEncode(byte[] data)
{
    return Base32.Decode(Base32.Encode(data)).SequenceEqual(data);
}
```

## Fuzz Harness

The `Program.cs` of a `<AssemblyName>.Fuzz` console project; see [Coverage-Guided Fuzzing](dotnet.instructions.md#coverage-guided-fuzzing) for how it is run.

```csharp
// ✅ Correct: only the documented rejection is caught, so any other exception, hang or crash is a finding
using System.Text;
using SharpFuzz;

namespace MyApp.Parsing.Fuzz;

internal static class Program
{
    public static void Main()
    {
        Fuzzer.LibFuzzer.Run(static bytes =>
                             {
                                 try
                                 {
                                     ConfigParser.Parse(Encoding.UTF8.GetString(bytes));
                                 }
                                 catch (ConfigParseException)
                                 {
                                 }
                             });
    }
}
```

## Stryker.NET Configuration

A `stryker-config.json` beside the solution; see [Mutation Testing](dotnet.instructions.md#mutation-testing-mandatory) for how it is run. JSON cannot hold comments, so the sort order is stated here: keys are in alphabetical order, `mutate` keeps the include pattern first and then the exclusions in alphabetical order, and the other arrays are in alphabetical order. Check the key names against the Stryker.NET version the repository pins.

```json
{
  "stryker-config": {
    "mutate": [
      "**/*.cs",
      "!**/*.Designer.cs",
      "!**/*.g.cs",
      "!**/*.g.i.cs"
    ],
    "project": "MyApp.Parsing.csproj",
    "reporters": [
      "html",
      "json",
      "progress"
    ],
    "solution": "MyApp.sln",
    "test-projects": [
      "MyApp.Parsing.Tests/MyApp.Parsing.Tests.csproj"
    ],
    "thresholds": {
      "break": 0,
      "high": 80,
      "low": 60
    }
  }
}
```

`break` stays at 0, because the score is gated by the [Mutation Score Ratchet](coverage-ratchet.instructions.md#mutation-score-ratchet), not by a fixed threshold in the tool. On a work item the diff run adds `--since:origin/main` on the command line rather than in this file, so the scheduled full run can use the same file.
