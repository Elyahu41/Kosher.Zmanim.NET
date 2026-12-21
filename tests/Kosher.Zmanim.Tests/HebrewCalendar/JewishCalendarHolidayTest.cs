/*
 * Zmanim Java API
 * Copyright © 2004-2026 Eliyahu Hershfeld
 *
 * This library is free software; you can redistribute it and/or modify it under the terms of the GNU Lesser General
 * Public License as published by the Free Software Foundation; version 2.1 of the License.
 *
 * This library is distributed in the hope that it will be useful,but WITHOUT ANY WARRANTY; without even the implied
 * warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU Lesser General Public License for more
 * details.
 * You should have received a copy of the GNU Lesser General Public License along with this library; if not, write to
 * the Free Software Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301  USA,
 * or connect to: https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html
 */
using Kosher.Zmanim;
using Kosher.Zmanim.HebrewCalendar;
using Kosher.Zmanim.Util;
using Xunit;
using static Kosher.Zmanim.Tests.JUnitAssert;

namespace Kosher.Zmanim.Tests.HebrewCalendar;

/// <summary>
/// Coverage for <see cref="JewishCalendar"/> holiday / special-day predicates and <see cref="HebrewDateFormatter.FormatParshah"/>.
/// These are deterministic halachic classifications asserted against known dates.
/// </summary>
public class JewishCalendarHolidayTest
{

    [Fact]
    public void RoshHashanaAndTzomGedaliah()
    {
        JewishCalendar date = new JewishCalendar(new DateOnly(2023, 9, 16));
        AssertTrue(date.IsRoshHashana());

        date.PlusDays(1);
        AssertTrue(date.IsRoshHashana());

        date.PlusDays(1); // Tzom Gedaliah (3 Tishrei)
        AssertFalse(date.IsRoshHashana());
        AssertTrue(date.IsTaanis());
    }

    [Fact]
    public void Parshah()
    {
        HebrewDateFormatter formatter = new HebrewDateFormatter();
        AssertEquals("Bereshis", formatter.FormatParshah(new JewishCalendar(new DateOnly(2023, 10, 14))));

        HebrewDateFormatter hebrew = new HebrewDateFormatter();
        hebrew.IsHebrewFormat = true;
        AssertEquals("בראשית", hebrew.FormatParshah(new JewishCalendar(new DateOnly(2023, 10, 14))));

        AssertEquals("Terumah", formatter.FormatParshah(new JewishCalendar(new DateOnly(2024, 2, 17))));
    }

    [Fact]
    public void PurimAndShushanPurim()
    {
        JewishCalendar date = new JewishCalendar();

        // 14 Adar in a non-leap year: Purim in unwalled cities, but Shushan Purim (15th) in walled cities.
        date.SetJewishDate(5783, JewishDate.Adar, 14);
        AssertTrue(date.IsPurim());
        date.IsMukafChoma = true;
        AssertFalse(date.IsPurim());

        // 15 Adar: Shushan Purim, observed as Purim in walled cities.
        date.PlusDays(1);
        AssertTrue(date.IsPurim());
        date.IsMukafChoma = false;
        AssertFalse(date.IsPurim());

        // A safek mukaf choma celebrates Purim on both the 14th and 15th; mukaf choma takes precedence.
        date.SetJewishDate(5783, JewishDate.Adar, 14);
        date.IsSafekMukafChoma = true;
        AssertTrue(date.IsPurim());
        date.PlusDays(1);
        AssertTrue(date.IsPurim());
        date.IsMukafChoma = true;
        AssertTrue(date.IsPurim());
        date.MinusDays(1);
        AssertFalse(date.IsPurim());
        date.PlusDays(2); // 16 Adar
        date.IsMukafChoma = false;
        AssertFalse(date.IsPurim());
        AssertTrue(date.Clone().IsSafekMukafChoma);
        date.IsSafekMukafChoma = false;

        // In a leap year Purim falls in Adar II, so Adar (I) 14 is not Purim.
        date.SetJewishDate(5784, JewishDate.Adar, 14);
        AssertFalse(date.IsPurim());
    }

    [Fact]
    public void PurimMeshulash()
    {
        HebrewDateFormatter formatter = new HebrewDateFormatter();
        HebrewDateFormatter hebrew = new HebrewDateFormatter { IsHebrewFormat = true };
        // Sunday 16 Adar after Shushan Purim on Shabbos, in regular years (5781, 5785, 5805) and 16 Adar II in a leap
        // year (5768)
        DateOnly[] dates = { new DateOnly(2021, 2, 28), new DateOnly(2025, 3, 16), new DateOnly(2045, 3, 5),
                new DateOnly(2008, 3, 23) };
        foreach (DateOnly localDate in dates)
        {
            JewishCalendar date = new JewishCalendar(localDate);
            AssertEquals(16, date.JewishDayOfMonth);
            AssertEquals(JewishCalendar.PurimMeshulash, date.GetYomTovIndex());
            AssertTrue(date.IsPurimMeshulash());
            AssertFalse(date.IsPurim());
            AssertEquals("Purim Meshulash", formatter.FormatYomTov(date));
            AssertEquals("פורים משולש", hebrew.FormatYomTov(date));
            date.IsMukafChoma = true;
            AssertTrue(date.IsPurimMeshulash());
            AssertFalse(date.IsPurim());

            date.MinusDays(1); // Shushan Purim on Shabbos
            AssertEquals(JewishCalendar.ShushanPurim, date.GetYomTovIndex());
            AssertTrue(date.IsPurim());
            AssertFalse(date.IsPurimMeshulash());
        }
        AssertEquals(JewishDate.AdarII, new JewishCalendar(new DateOnly(2008, 3, 23)).JewishMonth);

        // 16 Adar II that is not a Sunday (5784)
        JewishCalendar other = new JewishCalendar(5784, JewishDate.AdarII, 16);
        AssertFalse(other.IsPurimMeshulash());
        AssertEquals(-1, other.GetYomTovIndex());
        // Sunday 16 Adar I of a leap year is not Purim Meshulash (5784: Shushan Purim Katan is on Shabbos)
        other = new JewishCalendar(5784, JewishDate.Adar, 16);
        AssertEquals(1, other.DayOfWeek); // Sunday
        AssertFalse(other.IsPurimMeshulash());

        // a holiday list set before Purim Meshulash was added is formatted as no holiday instead of throwing
        formatter.TransliteratedHolidayList = formatter.TransliteratedHolidayList.Take(36).ToArray();
        AssertEquals("", formatter.FormatYomTov(new JewishCalendar(new DateOnly(2025, 3, 16))));
    }

    [Fact]
    public void AssurBemelacha()
    {
        // Yom Kippur (10 Tishrei) is assur bemelacha.
        JewishCalendar yomKippur = new JewishCalendar(5784, JewishDate.Tishrei, 10);
        AssertTrue(yomKippur.IsAssurBemelacha());

        // An ordinary weekday is not.
        JewishCalendar weekday = new JewishCalendar(5784, JewishDate.Cheshvan, 5);
        AssertFalse(weekday.IsAssurBemelacha());
    }
}
