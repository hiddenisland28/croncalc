# croncalc

`croncalc` is a small .NET 8 command-line tool and library for parsing
cron expressions, validating them, and computing upcoming occurrence times.
It supports standard five-field cron syntax, common special strings such as
`@daily`, month and weekday names, ranges, lists, and steps. Occurrences can
be calculated in any .NET-supported time zone.

## Requirements

- .NET SDK 8.0 or later

## Build

```sh
dotnet build CronCalc.sln
```

## Test

```sh
dotnet test CronCalc.sln
```

## Usage

```sh
dotnet run --project src/CronCalc -- "*/15 * * * *" --count 3 --timezone "America/New_York"
```

Example output:

```text
2025-01-01T00:15:00-05:00
2025-01-01T00:30:00-05:00
2025-01-01T00:45:00-05:00
```

Options:

- `<cron-expression>`: A five-field cron expression, or a special string such as `@hourly`.
- `--count <n>`: Number of occurrences to print. Defaults to `5`.
- `--from <timestamp>`: Starting time. Defaults to the current UTC time.
- `--timezone <id>`: Time zone for evaluating and displaying occurrences. Defaults to `UTC`.
- `--inclusive`: Include an occurrence exactly at the starting time.

The cron expression uses these fields:

```text
minute hour day-of-month month day-of-week
```

Special strings:

- `@yearly` / `@annually`
- `@monthly`
- `@weekly`
- `@daily` / `@midnight`
- `@hourly`

## Library usage

```csharp
using CronCalc;

var expression = CronExpression.Parse("0 9 * * MON-FRI");
var next = expression.GetNextOccurrence(DateTime.UtcNow);
Console.WriteLine(next);
```
