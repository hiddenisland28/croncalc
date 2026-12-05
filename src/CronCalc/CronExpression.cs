using System;
using System.Collections.Generic;

namespace CronCalc;

public sealed class CronExpression
{
    public CronField Minute { get; }

    public CronField Hour { get; }

    public CronField DayOfMonth { get; }

    public CronField Month { get; }

    public CronField DayOfWeek { get; }

    private CronExpression(
        CronField minute,
        CronField hour,
        CronField dayOfMonth,
        CronField month,
        CronField dayOfWeek)
    {
        Minute = minute;
        Hour = hour;
        DayOfMonth = dayOfMonth;
        Month = month;
        DayOfWeek = dayOfWeek;
    }

    public static CronExpression Parse(string expression)
    {
        if (expression is null)
        {
            throw new ArgumentNullException(nameof(expression));
        }

        var text = expression.Trim();
        if (text.Length == 0)
        {
            throw new FormatException("A cron expression cannot be empty.");
        }

        if (text.StartsWith("@", StringComparison.Ordinal))
        {
            var mapped = text.ToLowerInvariant() switch
            {
                "@yearly" or "@annually" => "0 0 1 1 *",
                "@monthly" => "0 0 1 * *",
                "@weekly" => "0 0 * * 0",
                "@daily" or "@midnight" => "0 0 * * *",
                "@hourly" => "0 * * * *",
                "@reboot" => throw new NotSupportedException("@reboot cannot be converted to a calendar schedule."),
                _ => throw new FormatException($"Unknown special cron string '{text}'.")
            };

            text = mapped;
        }

        var fields = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 5)
        {
            throw new FormatException($"Expected 5 cron fields, got {fields.Length}.");
        }

        return new CronExpression(
            CronField.Parse(fields[0], CronFieldKind.Minute),
            CronField.Parse(fields[1], CronFieldKind.Hour),
            CronField.Parse(fields[2], CronFieldKind.DayOfMonth),
            CronField.Parse(fields[3], CronFieldKind.Month),
            CronField.Parse(fields[4], CronFieldKind.DayOfWeek));
    }

    public bool IsMatch(DateTime value)
    {
        if (!Minute.Values.Contains(value.Minute))
        {
            return false;
        }

        if (!Hour.Values.Contains(value.Hour))
        {
            return false;
        }

        if (!Month.Values.Contains(value.Month))
        {
            return false;
        }

        var dayOfMonthRestricted = !DayOfMonth.IsWildcard;
        var dayOfWeekRestricted = !DayOfWeek.IsWildcard;

        bool dayMatches;
        if (dayOfMonthRestricted && dayOfWeekRestricted)
        {
            dayMatches = DayOfMonth.Values.Contains(value.Day)
                || DayOfWeek.Values.Contains(DayOfWeekNumber(value.DayOfWeek));
        }
        else if (dayOfMonthRestricted)
        {
            dayMatches = DayOfMonth.Values.Contains(value.Day);
        }
        else if (dayOfWeekRestricted)
        {
            dayMatches = DayOfWeek.Values.Contains(DayOfWeekNumber(value.DayOfWeek));
        }
        else
        {
            dayMatches = true;
        }

        return dayMatches;
    }

    public DateTime GetNextOccurrence(DateTime from, bool inclusive = false)
    {
        var floor = new DateTime(from.Year, from.Month, from.Day, from.Hour, from.Minute, 0, from.Kind);
        var candidate = inclusive && from == floor ? floor : floor.AddMinutes(1);

        DateTime limit;
        try
        {
            limit = from.AddYears(2);
        }
        catch (ArgumentOutOfRangeException)
        {
            limit = DateTime.MaxValue;
        }

        if (limit < candidate)
        {
            limit = DateTime.MaxValue;
        }

        while (candidate <= limit)
        {
            if (IsMatch(candidate))
            {
                return candidate;
            }

            if (candidate == DateTime.MaxValue)
            {
                break;
            }

            candidate = candidate.AddMinutes(1);
        }

        throw new InvalidOperationException("No occurrence was found in the next two years.");
    }

    public IEnumerable<DateTime> GetOccurrences(DateTime from, int count, bool inclusive = false)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        var current = from;
        for (var i = 0; i < count; i++)
        {
            current = GetNextOccurrence(current, i == 0 && inclusive);
            yield return current;
        }
    }

    private static int DayOfWeekNumber(DayOfWeek dayOfWeek) =>
        dayOfWeek == DayOfWeek.Sunday ? 0 : (int)dayOfWeek;
}
