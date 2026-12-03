# .NET Examples

[Back to .NET Instructions](dotnet.instructions.md) | [Back to Global Instructions Index](index.md)

Load this file when writing DI setup tests deriving from `DependencyInjectionTestsBase`, source-generated logging methods that need an `IsEnabled` guard, or any unit test, to check it is not unfalsifiable.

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
