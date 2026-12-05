using System;
using System.Collections.Generic;
using System.Globalization;

namespace CronCalc;

public enum CronFieldKind
{
    Minute,
    Hour,
    DayOfMonth,
    Month,
    DayOfWeek
}

public sealed class CronField
{
    public CronFieldKind Kind { get; }

    public HashSet<int> Values { get; }

    public bool IsWildcard { get; }

    private CronField(CronFieldKind kind, HashSet<int> values, bool isWildcard)
    {
        Kind = kind;
        Values = values;
        IsWildcard = isWildcard;
    }

    public static CronField Parse(string expression, CronFieldKind kind)
    {
        if (expression is null)
        {
            throw new ArgumentNullException(nameof(expression));
        }

        var text = expression.Trim();
        if (text.Length == 0)
        {
            throw new FormatException("A cron field cannot be empty.");
        }

        var bounds = Bounds(kind);
        var values = new HashSet<int>();
        var wildcard = text == "*";

        foreach (var rawPart in text.Split(','))
        {
            var part = rawPart.Trim();
            if (part.Length == 0)
            {
                throw new FormatException("A cron field contains an empty list item.");
            }

            var rangeText = part;
            var step = 1;
            var slash = part.IndexOf('/');
            if (slash >= 0)
            {
                rangeText = part[..slash].Trim();
                if (!int.TryParse(part[(slash + 1)..].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out step) || step <= 0)
                {
                    throw new FormatException($"Invalid step in '{part}'.");
                }
            }

            int min;
            int max;
            if (rangeText == "*")
            {
                min = bounds.Min;
                max = bounds.Max;
            }
            else
            {
                var dash = rangeText.IndexOf('-');
                if (dash >= 0)
                {
                    min = ParseValue(rangeText[..dash].Trim(), kind);
                    max = ParseValue(rangeText[(dash + 1)..].Trim(), kind);
                }
                else
                {
                    min = max = ParseValue(rangeText, kind);
                }
            }

            if (min < bounds.Min || max > bounds.Max)
            {
                throw new FormatException($"Value out of range for {kind}: {min}-{max}.");
            }

            if (min > max)
            {
                throw new FormatException($"Range start must not exceed range end in '{part}'.");
            }

            for (var value = min; value <= max; value += step)
            {
                var normalized = kind == CronFieldKind.DayOfWeek && value == 7 ? 0 : value;
                if (normalized < bounds.Min || normalized > bounds.Max)
                {
                    throw new FormatException($"Value out of range for {kind}: {normalized}.");
                }

                values.Add(normalized);
            }
        }

        if (values.Count == 0)
        {
            throw new FormatException($"No values were produced for {kind}.");
        }

        return new CronField(kind, values, wildcard);
    }

    private static (int Min, int Max) Bounds(CronFieldKind kind) => kind switch
    {
        CronFieldKind.Minute => (0, 59),
        CronFieldKind.Hour => (0, 23),
        CronFieldKind.DayOfMonth => (1, 31),
        CronFieldKind.Month => (1, 12),
        CronFieldKind.DayOfWeek => (0, 6),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    private static int ParseValue(string token, CronFieldKind kind)
    {
        if (int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric))
        {
            return numeric;
        }

        var key = token.Length >= 3 ? token[..3].ToLowerInvariant() : token.ToLowerInvariant();

        return kind switch
        {
            CronFieldKind.Month => key switch
            {
                "jan" => 1,
                "feb" => 2,
                "mar" => 3,
                "apr" => 4,
                "may" => 5,
                "jun" => 6,
                "jul" => 7,
                "aug" => 8,
                "sep" => 9,
                "oct" => 10,
                "nov" => 11,
                "dec" => 12,
                _ => throw new FormatException($"Unknown month name '{token}'.")
            },
            CronFieldKind.DayOfWeek => key switch
            {
                "sun" => 0,
                "mon" => 1,
                "tue" => 2,
                "wed" => 3,
                "thu" => 4,
                "fri" => 5,
                "sat" => 6,
                _ => throw new FormatException($"Unknown weekday name '{token}'.")
            },
            _ => throw new FormatException($"Expected a number for {kind}, got '{token}'.")
        };
    }
}
