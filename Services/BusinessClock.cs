namespace Wellness_Center_Management_System_Class_Project.Services
{
    // Converts between the business's local time and UTC. Times are stored in UTC.
    public static class BusinessClock
    {
        public static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("America/Chicago");

        // Local wall-clock time (as the user typed it) to UTC.
        public static DateTime ToUtc(DateTime local) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);

        // UTC (as stored) to local wall-clock time for display.
        public static DateTime ToLocal(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

        public static DateTime TodayLocal() => ToLocal(DateTime.UtcNow).Date;

        public static string Money(long? cents) => cents is null ? "None" : $"${cents.Value / 100m:0.00}";
    }
}
