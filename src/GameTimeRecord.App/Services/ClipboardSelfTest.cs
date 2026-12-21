using System.Runtime.InteropServices;

namespace GameTimeRecord.App.Services;

internal static class ClipboardSelfTest
{
    private const int CfUnicodeText = 13;

    public static async Task<int> RunAsync()
    {
        var hadPrevious = TryReadText(out var previous);
        var marker = $"GameTimeRecord clipboard selftest {Guid.NewGuid():N}";
        var result = await ClipboardWriter.WriteTextAsync(marker);
        string? readBack = null;
        var readSucceeded = false;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            readSucceeded = TryReadText(out readBack);
            if (readSucceeded && readBack == marker)
            {
                break;
            }

            await Task.Delay(40 * (attempt + 1));
        }

        var passed = result.Success && readSucceeded && readBack == marker;
        Console.WriteLine(passed
            ? "clipboard selftest: ok"
            : $"clipboard selftest: failed (write={result.FailureDetail}; readSucceeded={readSucceeded}; readBack={readBack ?? "<null>"})");

        if (hadPrevious && previous is not null)
        {
            var restore = await ClipboardWriter.WriteTextAsync(previous);
            Console.WriteLine(restore.Success ? "clipboard selftest: previous text restored" : $"clipboard selftest: restore failed ({restore.FailureDetail})");
        }
        else
        {
            Console.WriteLine("clipboard selftest: no previous text to restore");
        }

        return passed ? 0 : 1;
    }

    private static bool TryReadText(out string? text)
    {
        text = null;
        if (!OpenClipboard(IntPtr.Zero))
        {
            return false;
        }

        try
        {
            if (!IsClipboardFormatAvailable(CfUnicodeText))
            {
                return true;
            }

            var handle = GetClipboardData(CfUnicodeText);
            if (handle == IntPtr.Zero)
            {
                return false;
            }

            var pointer = GlobalLock(handle);
            if (pointer == IntPtr.Zero)
            {
                return false;
            }

            try
            {
                text = Marshal.PtrToStringUni(pointer);
                return true;
            }
            finally
            {
                GlobalUnlock(handle);
            }
        }
        finally
        {
            CloseClipboard();
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenClipboard(IntPtr newOwner);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsClipboardFormatAvailable(uint format);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetClipboardData(uint format);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseClipboard();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr memory);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(IntPtr memory);
}
