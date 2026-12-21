using Kosher.Zmanim.HebrewCalendar;
using Xunit;
using static Kosher.Zmanim.Tests.JUnitAssert;

namespace Kosher.Zmanim.Tests.HebrewCalendar;

/// <summary>
/// Checks the conversions between the Jewish and Gregorian dates, which use Ben Joffe's constant-time algorithm
/// (https://www.benjoffe.com/fast-hebrew-date), against the <em>molad</em> and <em>dechiyos</em> calculation they replaced, and
/// that every day from January 1, 0001 to December 31, 9999 converts both ways and follows the day before it.
/// </summary>
public class FastHebrewDateTest
{
    /// <summary>
    /// The previous calculation of <see cref="JewishDate.GetJewishCalendarElapsedDays(int)"/>: the <em>molad</em> of Tishrei
    /// and the 4 <em>dechiyos</em>.
    /// </summary>
    private static int ElapsedDaysFromMolad(int year)
    {
        int y = year - 1;
        long monthsElapsed = (235L * (y / 19)) + (12 * (y % 19)) + ((7 * (y % 19) + 1) / 19);
        long chalakimSince = 31524 + 765433L * monthsElapsed;
        int moladDay = (int)(chalakimSince / 25920);
        int moladParts = (int)(chalakimSince - moladDay * 25920L);
        int roshHashanaDay = moladDay;
        if (moladParts >= 19440
                || (moladDay % 7 == 2 && moladParts >= 9924 && !JewishDate.IsJewishLeapYear(year))
                || (moladDay % 7 == 1 && moladParts >= 16789 && JewishDate.IsJewishLeapYear(year - 1)))
        {
            roshHashanaDay++;
        }
        if (roshHashanaDay % 7 == 0 || roshHashanaDay % 7 == 3 || roshHashanaDay % 7 == 5)
        {
            roshHashanaDay++;
        }
        return roshHashanaDay;
    }

    [Fact]
    public void ElapsedDaysMatchTheMolad()
    {
        for (int year = 1; year <= 300000; year++)
        {
            int expected = ElapsedDaysFromMolad(year);
            int actual = JewishDate.GetJewishCalendarElapsedDays(year);
            if (expected != actual)
            {
                Assert.Fail($"year {year}: expected {expected}, got {actual}");
            }
        }
    }

    [Fact]
    public void EveryDayConvertsBothWaysAndFollowsTheDayBefore()
    {
        DateOnly date = DateOnly.MinValue;
        JewishDate jewishDate = new JewishDate(date);
        JewishDate previous = new JewishDate(date);
        AssertEquals(2, jewishDate.DayOfWeek); // Monday, January 1, 0001 (java.util.Calendar.MONDAY) is 18 Teves 3761
        AssertEquals(3761, jewishDate.JewishYear);
        AssertEquals(JewishDate.Teves, jewishDate.JewishMonth);
        AssertEquals(18, jewishDate.JewishDayOfMonth);
        while (date < DateOnly.MaxValue)
        {
            date = date.AddDays(1);
            jewishDate.SetGregorianDate(date);
            if (jewishDate.LocalDate != date || jewishDate.AbsDate != previous.AbsDate + 1
                    || jewishDate.DayOfWeek != previous.DayOfWeek % 7 + 1)
            {
                Assert.Fail($"{date}: {jewishDate.JewishYear}-{jewishDate.JewishMonth}-{jewishDate.JewishDayOfMonth}, "
                        + $"abs {jewishDate.AbsDate}, day of week {jewishDate.DayOfWeek}, LocalDate {jewishDate.LocalDate}");
            }

            int year = previous.JewishYear, month = previous.JewishMonth, day = previous.JewishDayOfMonth + 1;
            if (day > previous.GetDaysInJewishMonth())
            {
                day = 1;
                if (month == JewishDate.Elul)
                {
                    month = JewishDate.Tishrei;
                    year++;
                }
                else if (month == JewishDate.Adar && !previous.IsJewishLeapYear() || month == JewishDate.AdarII)
                {
                    month = JewishDate.Nissan;
                }
                else
                {
                    month++;
                }
            }
            if (jewishDate.JewishYear != year || jewishDate.JewishMonth != month || jewishDate.JewishDayOfMonth != day)
            {
                Assert.Fail($"{date}: expected {year}-{month}-{day}, got "
                        + $"{jewishDate.JewishYear}-{jewishDate.JewishMonth}-{jewishDate.JewishDayOfMonth}");
            }

            JewishDate fromJewishDate = new JewishDate(year, month, day);
            if (fromJewishDate.AbsDate != jewishDate.AbsDate || fromJewishDate.DayOfWeek != jewishDate.DayOfWeek)
            {
                Assert.Fail($"{year}-{month}-{day}: abs {fromJewishDate.AbsDate}, expected {jewishDate.AbsDate}");
            }
            previous.SetGregorianDate(date);
        }
    }
}
