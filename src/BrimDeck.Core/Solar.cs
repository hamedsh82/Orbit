// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Modified for BrimDeck Solar. Only presentation and month navigation use Persian dates.
using System.Globalization;

namespace BrimDeck.Core;

public static class Solar
{
    // Set once at startup so open editors and the planner always agree.
    public static bool Enabled { get; set; }
    private static readonly Calendar Calendar = CalendarReadOnly();
    private static Calendar CalendarReadOnly() => System.Globalization.Calendar.ReadOnly(new PersianCalendar());
    private static readonly string[] Names = ["Farvardin", "Ordibehesht", "Khordad", "Tir", "Mordad", "Shahrivar",
        "Mehr", "Aban", "Azar", "Dey", "Bahman", "Esfand"];

    public readonly record struct Parts(int Year, int Month, int Day, string Name);
    public static bool Supported(DateOnly day) => Enabled && day.DayNumber >= Min.DayNumber;
    private static readonly DateOnly Min = DateOnly.FromDateTime(Calendar.MinSupportedDateTime);
    public static Parts Read(DateOnly day)
    {
        if (!Supported(day)) return new(day.Year, day.Month, day.Day, CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(day.Month));
        DateTime time = day.ToDateTime(TimeOnly.MinValue);
        int m = Calendar.GetMonth(time);
        return new(Calendar.GetYear(time), m, Calendar.GetDayOfMonth(time), Names[m-1]);
    }

    public static DateOnly First(DateOnly day) => day.AddDays(1 - Read(day).Day);
    public static DateOnly Move(DateOnly first, int delta)
    {
        // Navigation is bounded to complete six-week grids, including leading and trailing days.
        if (delta < 0 && first <= (Supported(first) ? Min : DateOnly.MinValue.AddDays(31))) return first;
        if (delta > 0 && first.DayNumber > DateOnly.MaxValue.DayNumber - 75) return first;
        if (!Supported(first)) return first.AddMonths(delta);
        return DateOnly.FromDateTime(Calendar.AddMonths(first.ToDateTime(TimeOnly.MinValue), delta));
    }
    public static string Heading(DateOnly day)
    {
        var p = Read(day);
        return Supported(day) ? $"{p.Name} {p.Year}" : Agenda.AgendaText.Month(day.Year, day.Month);
    }
    public static string Label(DateOnly day, bool year)
    {
        var p = Read(day);
        return year ? $"{p.Day} {p.Name} {p.Year}" : $"{p.Day} {p.Name}";
    }
    public static string Clock(DateOnly day, ClockDateFormat format)
    {
        var p = Read(day);
        return format switch
        {
            ClockDateFormat.MonthDayDash => $"{p.Month:00}-{p.Day:00}",
            ClockDateFormat.MonthDayWords => Label(day, false),
            ClockDateFormat.YearSlash => $"{p.Year}/{p.Month:00}/{p.Day:00}",
            ClockDateFormat.YearDash => $"{p.Year}-{p.Month:00}-{p.Day:00}",
            ClockDateFormat.YearWords => Label(day, true),
            _ => $"{p.Month}/{p.Day}"
        };
    }
}
