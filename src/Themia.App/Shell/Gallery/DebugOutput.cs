#if DEBUG
using System.IO.MemoryMappedFiles;
using System.Text;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// [S-23861] What this process writes to the debugger's output, read as a debug viewer reads it: the only place Windows says which elements a layout
/// cycle goes round. One viewer a desktop can read: of several checks at once each misses lines, so nothing is judged by them.
/// </summary>
internal sealed class DebugOutput : IDisposable
{
    private readonly EventWaitHandle _free = new(false, EventResetMode.AutoReset, "DBWIN_BUFFER_READY");
    private readonly EventWaitHandle _full = new(false, EventResetMode.AutoReset, "DBWIN_DATA_READY");
    private readonly MemoryMappedFile _file = MemoryMappedFile.CreateOrOpen("DBWIN_BUFFER", 4096);
    private readonly List<string> _lines = [];
    private volatile bool _over;
    private readonly Thread _thread;

    public DebugOutput()
    {
        _thread = new Thread(Read) { IsBackground = true, Name = "debug output" };
        _thread.Start();
    }

    /// <summary>The lines since the last call.</summary>
    public List<string> Take()
    {
        lock (_lines)
        {
            List<string> all = [.. _lines];
            _lines.Clear();
            return all;
        }
    }

    private void Read()
    {
        using var view = _file.CreateViewAccessor();
        var bytes = new byte[4092];
        _free.Set();
        while (!_over)
        {
            if (_full.WaitOne(200))
            {
                if (view.ReadInt32(0) == Environment.ProcessId)
                {
                    view.ReadArray(4, bytes, 0, bytes.Length);
                    var end = Array.IndexOf(bytes, (byte)0);
                    var text = Encoding.Latin1.GetString(bytes, 0, end < 0 ? bytes.Length : end).TrimEnd();
                    lock (_lines)
                    {
                        _lines.Add(text);
                    }
                }

                _free.Set();
            }
        }
    }

    public void Dispose()
    {
        _over = true;
        _thread.Join();
        _free.Dispose();
        _full.Dispose();
        _file.Dispose();
    }
}
#endif
