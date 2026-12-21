using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace GameTimeRecord.App.Services;

internal sealed record ClipboardWriteResult(bool Success, string FailureDetail)
{
    public static ClipboardWriteResult Written { get; } = new(true, string.Empty);

    public static ClipboardWriteResult Failed(string detail) => new(false, detail);
}

internal static class ClipboardWriter
{
    private const int CfUnicodeText = 13;
    private const uint GmemMoveable = 0x0002;
    private static readonly int[] RetryDelaysInMilliseconds = [40, 120, 280];

    public static async Task<ClipboardWriteResult> WriteTextAsync(string text)
    {
        var failures = new List<string>();
        for (var attempt = 0; attempt <= RetryDelaysInMilliseconds.Length; attempt++)
        {
            var failure = await Task.Run(() => TryWriteOnce(text)).ConfigureAwait(false);
            if (failure is null)
            {
                return ClipboardWriteResult.Written;
            }

            failures.Add(failure);
            if (attempt < RetryDelaysInMilliseconds.Length)
            {
                await Task.Delay(RetryDelaysInMilliseconds[attempt]).ConfigureAwait(false);
            }
        }

        return ClipboardWriteResult.Failed(BuildFailureReport(failures));
    }

    private static string? TryWriteOnce(string text)
    {
        if (!OpenClipboard(IntPtr.Zero))
        {
            return $"打开剪贴板失败（系统错误 {Marshal.GetLastWin32Error()}）";
        }

        var handle = IntPtr.Zero;
        try
        {
            if (!EmptyClipboard())
            {
                return $"清空剪贴板失败（系统错误 {Marshal.GetLastWin32Error()}）";
            }

            var bytes = Encoding.Unicode.GetBytes(text + "\0");
            handle = GlobalAlloc(GmemMoveable, (UIntPtr)bytes.Length);
            if (handle == IntPtr.Zero)
            {
                return $"分配剪贴板内存失败（系统错误 {Marshal.GetLastWin32Error()}）";
            }

            var target = GlobalLock(handle);
            if (target == IntPtr.Zero)
            {
                return $"锁定剪贴板内存失败（系统错误 {Marshal.GetLastWin32Error()}）";
            }

            Marshal.Copy(bytes, 0, target, bytes.Length);
            GlobalUnlock(handle);
            if (SetClipboardData(CfUnicodeText, handle) == IntPtr.Zero)
            {
                return $"写入剪贴板失败（系统错误 {Marshal.GetLastWin32Error()}）";
            }

            handle = IntPtr.Zero;
            return null;
        }
        finally
        {
            if (handle != IntPtr.Zero)
            {
                GlobalFree(handle);
            }

            CloseClipboard();
        }
    }

    private static string BuildFailureReport(IReadOnlyList<string> failures)
    {
        var report = new StringBuilder();
        report.Append($"连续 {failures.Count} 次写入剪贴板失败：{failures[^1]}。");
        if (failures.Count > 1 && failures[0] != failures[^1])
        {
            report.Append($"首次为：{failures[0]}。");
        }

        var opener = DescribeClipboardOpener();
        if (opener is not null)
        {
            report.Append($"\n当前占用剪贴板的窗口：{opener}。关闭该程序或稍后重试。");
        }

        return report.ToString();
    }

    private static string? DescribeClipboardOpener()
    {
        var openerWindow = GetOpenClipboardWindow();
        if (openerWindow == IntPtr.Zero)
        {
            return null;
        }

        GetWindowThreadProcessId(openerWindow, out var processId);
        if (processId == 0)
        {
            return null;
        }

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return $"{process.ProcessName}（PID {processId}）";
        }
        catch (ArgumentException)
        {
            return $"PID {processId}";
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenClipboard(IntPtr newOwner);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint format, IntPtr memoryHandle);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll")]
    private static extern IntPtr GetOpenClipboardWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr memory);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(IntPtr memory);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalFree(IntPtr memory);
}
