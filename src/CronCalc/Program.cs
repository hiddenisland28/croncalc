using System;
using System.Collections.Generic;
using System.Globalization;

namespace CronCalc;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length == 0 || HasHelp(args))
        {
            PrintUsage();
            return args.Length == 0 ? 1 : 0;
        }

        var positional = new List<string>();
        var count = 5;
        string? fromText = null;
        var timeZoneId = "UTC";
        var inclusive = false;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg == "--count")
            {
                if (++i >= args.Length || !int.TryParse(args[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count <= 0)
                {
                    Console.Error.WriteLine("--count requires a positive integer.");
                    return 1;
                }
            }
            else if (arg == "--from")
            {
                if (++i >= args.Length)
                {
                    Console.Error.WriteLine("--from requires a timestamp.");
                    return 1;
                }

                fromText = args[i];
            }
            else if (arg == "--timezone" || arg == "--time-zone")
            {
                if (++i >= args.Length)
                {
                    Console.Error.WriteLine("--timezone requires a time zone ID.");
                    return 1;
                }

                timeZoneId = args[i];
            }
            else if (arg == "--inclusive")
            {
                inclusive = true;
            }
            else if (arg.StartsWith("-", StringComparison.Ordinal))
            {
                Console.Error.WriteLine($"Unknown option: {arg}");
                return 1;
            }
            else
            {
                positional.Add(arg);
            }
        }

        if (positional.Count == 0)
        {
            PrintUsage();
            return 1;
        }

        var expressionText = string.Join(' ', positional);

        CronExpression expression;
        try
        {
            expression = CronExpression.Parse(expressionText);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Invalid cron expression: {ex.Message}");
            return 1;
        }

        TimeZoneInfo timeZone;
        try
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            Console.Error.WriteLine($"Unknown time zone: {timeZoneId}");
            return 1;
        }
        catch (InvalidTimeZoneException ex)
        {
            Console.Error.WriteLine($"Invalid time zone: {ex.Message}");
            return 1;
        }

        DateTime startUtc;
        if (fromText is null)
        {
            startUtc = DateTime.UtcNow;
        }
        else
        {
            try
            {
                var parsed = DateTime.Parse(fromText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
                if (parsed.Kind == DateTimeKind.Unspecified)
                {
                    parsed = DateTime.SpecifyKind(parsed, DateTimeKind.Utc);
                }

                startUtc = parsed.ToUniversalTime();
            }
            catch (FormatException ex)
            {
                Console.Error.WriteLine($"Invalid timestamp: {ex.Message}");
                return 1;
            }
        }

        var candidateUtc = TruncateToMinute(startUtc);
        if (!inclusive || startUtc != candidateUtc)
        {
            candidateUtc = candidateUtc.AddMinutes(1);
        }

        DateTime limitUtc;
        try
        {
            limitUtc = startUtc.AddYears(2);
        }
        catch (ArgumentOutOfRangeException)
        {
            limitUtc = DateTime.MaxValue;
        }

        if (limitUtc < candidateUtc)
        {
            limitUtc = DateTime.MaxValue;
        }

        var found = 0;
        while (candidateUtc <= limitUtc && found < count)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(candidateUtc, timeZone);
            if (expression.IsMatch(local))
            {
                var offset = timeZone.GetUtcOffset(candidateUtc);
                Console.WriteLine(new DateTimeOffset(local, offset).ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture));
                found++;
            }

            if (candidateUtc == DateTime.MaxValue)
            {
                break;
            }

            candidateUtc = candidateUtc.AddMinutes(1);
        }

        if (found == 0)
        {
            Console.Error.WriteLine("No occurrences were found in the next two years.");
            return 1;
        }

        return 0;
    }

    private static bool HasHelp(string[] args)
    {
        foreach (var arg in args)
        {
            if (arg == "--help" || arg == "-h")
            {
                return true;
            }
        }

        return false;
    }

    private static DateTime TruncateToMinute(DateTime value) =>
        new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0, value.Kind);

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: croncalc <cron-expression> [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --count <n>        Number of occurrences to print (default: 5).");
        Console.WriteLine("  --from <timestamp> Starting time (default: current UTC time).");
        Console.WriteLine("  --timezone <id>    Time zone for evaluation and output (default: UTC).");
        Console.WriteLine("  --inclusive        Include an occurrence exactly at the starting time.");
        Console.WriteLine("  --help, -h         Show this help.");
        Console.WriteLine();
        Console.WriteLine("The expression may use five fields or a special string:");
        Console.WriteLine("  minute hour day-of-month month day-of-week");
        Console.WriteLine("Special strings: @yearly, @monthly, @weekly, @daily, @hourly");
    }
}
