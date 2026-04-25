namespace LibrarySystem.Shared.Helpers;

public static class DateHelper
{
    public static long ToUnixTimestamp(DateTime dateTime)
        => (long)(dateTime.ToUniversalTime() - DateTime.UnixEpoch).TotalSeconds;

    public static DateTime FromUnixTimestamp(long timestamp)
        => DateTime.UnixEpoch.AddSeconds(timestamp).ToLocalTime();

    public static bool IsExpired(DateTime expiryDate)
        => DateTime.UtcNow > expiryDate;
}
