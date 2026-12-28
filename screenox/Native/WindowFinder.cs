using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text;

namespace ScreenOx.Native;

public sealed record WindowInfo(
    IntPtr Handle,
    string Title,
    string ClassName,
    uint ProcessId,
    string ProcessName,
    Rectangle Bounds,
    bool Minimized)
{
    public string HandleHex => $"0x{Handle.ToInt64():X}";
}

public static class WindowFinder
{
    public static List<WindowInfo> Enumerate(bool includeHidden = false, bool includeTitleless = false)
    {
        var list = new List<WindowInfo>();
        NativeMethods.EnumWindows((hWnd, _) =>
        {
            try
            {
                if (NativeMethods.IsCloaked(hWnd))
                    return true;
                if (!includeHidden && !NativeMethods.IsWindowVisible(hWnd))
                    return true;

                var title = GetWindowText(hWnd);
                if (!includeHidden && !includeTitleless && string.IsNullOrEmpty(title))
                    return true;

                NativeMethods.GetWindowThreadProcessId(hWnd, out var pid);
                list.Add(new WindowInfo(
                    hWnd,
                    title,
                    GetClassName(hWnd),
                    pid,
                    GetProcessName(pid),
                    NativeMethods.GetExtendedBounds(hWnd),
                    NativeMethods.IsIconic(hWnd)));
            }
            catch
            {
                // Window vanished mid-enumeration; skip it.
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    /// <summary>
    /// Finds a single top-level window. The query may be a handle (0x1A2B or decimal),
    /// a process id, or a case-insensitive substring of the title or process name.
    /// </summary>
    public static WindowInfo Find(string query, bool includeHidden = false)
    {
        var matches = Enumerate(includeHidden).Where(w => MatchesQuery(w, query)).ToArray();

        if (matches.Length == 0)
            throw new InvalidOperationException($"no window matches '{query}'. Run 'screenox list windows' to see candidates.");
        if (matches.Length > 1)
            throw new InvalidOperationException(
                $"multiple windows match '{query}': " +
                string.Join("; ", matches.Select(m => $"{m.HandleHex} pid={m.ProcessId} '{m.Title}'")));
        return matches[0];
    }

    /// <summary>Pure query matching, kept separate from window enumeration so it is unit-testable.</summary>
    public static bool MatchesQuery(WindowInfo w, string query)
    {
        if (query.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            && long.TryParse(query[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var handleValue))
            return w.Handle.ToInt64() == handleValue;
        if (long.TryParse(query, out var number))
            return w.Handle.ToInt64() == number || w.ProcessId == number;
        return w.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
            || w.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    public static WindowInfo? FindByProcessOrTitle(Func<WindowInfo, bool> predicate)
    {
        return Enumerate()
            .Where(predicate)
            .OrderByDescending(w => (long)w.Bounds.Width * w.Bounds.Height)
            .FirstOrDefault();
    }

    private static string GetWindowText(IntPtr hWnd)
    {
        var sb = new StringBuilder(512);
        NativeMethods.GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string GetClassName(IntPtr hWnd)
    {
        var sb = new StringBuilder(256);
        NativeMethods.GetClassName(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    private static string GetProcessName(uint pid)
    {
        try
        {
            return Process.GetProcessById((int)pid).ProcessName;
        }
        catch
        {
            return "";
        }
    }
}
