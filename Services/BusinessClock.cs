using System.Globalization;

namespace Wellness_Center_Management_System_Class_Project.Services
{
    public static class BusinessClock
    {
        private static readonly TimeZoneInfo Central =
            TimeZoneInfo.FindSystemTimeZoneById("America/Chicago");

        public static DateTime TodayLocal() =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Central).Date;

        public static DateTime ToUtc(DateTime local)
        {
            var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
            return TimeZoneInfo.ConvertTimeToUtc(unspecified, Central);
        }

        public static DateTime ToLocal(DateTime utc)
        {
            var utcValue = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
            return TimeZoneInfo.ConvertTimeFromUtc(utcValue, Central);
        }

        public static string Money(long cents) =>
            (cents / 100m).ToString("C", CultureInfo.GetCultureInfo("en-US"));

        public static string Money(long? cents) => Money(cents ?? 0);
    }
}
