namespace GameTimeRecord.App.ViewModels;

internal static class DurationFormat
{
    public static string Approximate(long totalSeconds)
    {
        totalSeconds = Math.Max(0, totalSeconds);
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;
        if (hours > 0)
        {
            return minutes > 0 ? $"约 {hours} 小时 {minutes} 分" : $"约 {hours} 小时";
        }

        return minutes > 0 ? $"约 {minutes} 分" : $"约 {seconds} 秒";
    }

    public static string Exact(long totalSeconds)
    {
        totalSeconds = Math.Max(0, totalSeconds);
        var hours = totalSeconds / 3600;
        var minutes = totalSeconds % 3600 / 60;
        var seconds = totalSeconds % 60;
        if (hours > 0)
        {
            return $"{hours} 小时 {minutes} 分 {seconds} 秒";
        }

        return minutes > 0 ? $"{minutes} 分 {seconds} 秒" : $"{seconds} 秒";
    }
}
