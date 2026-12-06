using System;
using CronCalc;
using Xunit;

public class CronExpressionTests
{
    private static readonly DateTimeKind Utc = DateTimeKind.Utc;

    [Fact]
    public void Parse_AcceptsFiveFields()
    {
        var expression = CronExpression.Parse("*/5 * * * *");
        Assert.NotNull(expression);
    }

    [Fact]
    public void Parse_InvalidFieldCount_Throws()
    {
        Assert.Throws<FormatException>(() => CronExpression.Parse("* * * *"));
    }

    [Fact]
    public void Parse_InvalidMinute_Throws()
    {
        Assert.Throws<FormatException>(() => CronExpression.Parse("60 * * * *"));
    }

    [Fact]
    public void Special_Daily_MatchesMidnight()
    {
        var expression = CronExpression.Parse("@daily");
        Assert.True(expression.IsMatch(new DateTime(2025, 6, 15, 0, 0, 0, Utc)));
        Assert.False(expression.IsMatch(new DateTime(2025, 6, 15, 0, 1, 0, Utc)));
    }

    [Fact]
    public void Next_EveryFifteenMinutes_IsExclusiveByDefault()
    {
        var expression = CronExpression.Parse("*/15 * * * *");
        var from = new DateTime(2025, 1, 1, 0, 0, 0, Utc);
        Assert.Equal(new DateTime(2025, 1, 1, 0, 15, 0, Utc), expression.GetNextOccurrence(from));
    }

    [Fact]
    public void Next_EveryFifteenMinutes_CanBeInclusive()
    {
        var expression = CronExpression.Parse("*/15 * * * *");
        var from = new DateTime(2025, 1, 1, 0, 0, 0, Utc);
        Assert.Equal(from, expression.GetNextOccurrence(from, inclusive: true));
    }

    [Fact]
    public void Next_MonthName_Works()
    {
        var expression = CronExpression.Parse("0 0 1 jan *");
        var from = new DateTime(2024, 12, 1, 0, 0, 0, Utc);
        Assert.Equal(new DateTime(2025, 1, 1, 0, 0, 0, Utc), expression.GetNextOccurrence(from));
    }

    [Fact]
    public void Next_WeekdaySeven_IsSunday()
    {
        var expression = CronExpression.Parse("0 0 * * 7");
        var from = new DateTime(2025, 1, 4, 0, 0, 0, Utc);
        Assert.Equal(new DateTime(2025, 1, 5, 0, 0, 0, Utc), expression.GetNextOccurrence(from));
    }

    [Fact]
    public void Next_DayOfMonthOrDayOfWeek_UsesUnion()
    {
        var expression = CronExpression.Parse("0 0 1 * MON");
        var from = new DateTime(2024, 12, 31, 0, 0, 0, Utc);
        Assert.Equal(new DateTime(2025, 1, 1, 0, 0, 0, Utc), expression.GetNextOccurrence(from));

        var second = expression.GetNextOccurrence(new DateTime(2025, 1, 1, 0, 0, 0, Utc));
        Assert.Equal(new DateTime(2025, 1, 6, 0, 0, 0, Utc), second);
    }

    [Fact]
    public void Next_SteppedRange_Works()
    {
        var expression = CronExpression.Parse("0 9-17/2 * * *");
        var from = new DateTime(2025, 1, 1, 0, 0, 0, Utc);
        Assert.Equal(new DateTime(2025, 1, 1, 9, 0, 0, Utc), expression.GetNextOccurrence(from));
    }

    [Fact]
    public void Next_ImpossibleFebruaryDate_Throws()
    {
        var expression = CronExpression.Parse("0 0 31 2 *");
        var from = new DateTime(2025, 1, 1, 0, 0, 0, Utc);
        Assert.Throws<InvalidOperationException>(() => expression.GetNextOccurrence(from));
    }

    [Fact]
    public void GetOccurrences_ReturnsRequestedCount()
    {
        var expression = CronExpression.Parse("0 * * * *");
        var from = new DateTime(2025, 1, 1, 0, 0, 0, Utc);
        var occurrences = expression.GetOccurrences(from, 3).ToList();
        Assert.Equal(3, occurrences.Count);
        Assert.Equal(new DateTime(2025, 1, 1, 1, 0, 0, Utc), occurrences[0]);
        Assert.Equal(new DateTime(2025, 1, 1, 2, 0, 0, Utc), occurrences[1]);
        Assert.Equal(new DateTime(2025, 1, 1, 3, 0, 0, Utc), occurrences[2]);
    }
}
