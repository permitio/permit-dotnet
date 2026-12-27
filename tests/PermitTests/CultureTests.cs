using System.Globalization;
using System.Runtime.CompilerServices;

namespace PermitTests;

public class CultureTests
{
    // The machines of CI are in UTC, where a test can't find code that uses the zone of the
    // machine.
    [ModuleInitializer]
    internal static void SetTheTimeZone() =>
        Environment.SetEnvironmentVariable("TZ", "America/New_York");

    // The compiler doesn't report $"{number}", which depends on the culture. With this one, a test
    // of such code fails.
    [Fact]
    public void Tests_run_in_a_culture_with_another_calendar_and_decimal_separator()
    {
        Assert.NotEqual("1.5", 1.5.ToString(CultureInfo.CurrentCulture));
        Assert.NotEqual(
            "2026",
            new DateTime(2026, 6, 1).ToString("yyyy", CultureInfo.CurrentCulture)
        );
    }

    [Fact]
    public void Tests_run_in_another_time_zone_than_utc()
    {
        // On Windows, .NET doesn't read TZ.
        Assert.True(
            OperatingSystem.IsWindows() || TimeZoneInfo.Local.BaseUtcOffset != TimeSpan.Zero
        );
    }
}
