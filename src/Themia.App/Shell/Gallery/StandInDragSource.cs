#if DEBUG
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace Themia.App.Shell.Gallery;

/// <summary>
/// Debug only: an <c>IDataObject</c> that offers what a named kind of program offers ([S-23740]), for the checks: no program is
/// started and nothing is dragged. A format may be <b>held back</b>, as Chromium holds back a download's files (a mail of the new
/// Outlook, a Gmail attachment): <c>QueryGetData</c> says it is there, <c>GetData</c> fails until <see cref="LetGo"/>.
/// </summary>
internal sealed unsafe partial class StandInDragSource : IDisposable
{
    public const ushort Hdrop = 15;
    public const ushort UnicodeText = 13;
    public const ushort Dib = 8;

    private const int Ok = 0;
    private const int NoInterface = unchecked((int)0x80004002);
    private const int NotImplemented = unchecked((int)0x80004001);
    private const int NoFormat = unchecked((int)0x80040064);
    private const int Unexpected = unchecked((int)0x8000FFFF);
    private const uint TymedHGlobal = 1;
    private const uint TymedStream = 4;
    private const uint TymedStorage = 8;

    private static readonly Guid IidUnknown = new("00000000-0000-0000-C000-000000000046");
    private static readonly Guid IidDataObject = new("0000010E-0000-0000-C000-000000000046");
    private static readonly nint* Table = MakeTable();

    private readonly List<Offer> _offers = [];
    private readonly GCHandle _self;
    private Instance* _instance;

    public StandInDragSource()
    {
        _self = GCHandle.Alloc(this);
        _instance = (Instance*)NativeMemory.Alloc((nuint)sizeof(Instance));
        *_instance = new Instance { Table = Table, Owner = GCHandle.ToIntPtr(_self) };
    }

    public nint Pointer => (nint)_instance;

    /// <summary>The button was let go: what was held back is handed out from now on.</summary>
    public bool LetGo { get; set; }

    public static ushort Format(string name) => (ushort)RegisterClipboardFormatW(name);

    public StandInDragSource With(ushort format, byte[] bytes, int index = -1, bool heldBack = false)
    {
        _offers.Add(new Offer(format, index, bytes, TymedHGlobal, heldBack));
        return this;
    }

    /// <summary>A format handed out as a stream, or (<paramref name="storage"/>) as a compound document, as Outlook hands out a mail.</summary>
    public StandInDragSource WithObject(ushort format, byte[] bytes, int index, bool storage)
    {
        _offers.Add(new Offer(format, index, bytes, storage ? TymedStorage : TymedStream, HeldBack: false));
        return this;
    }

    public void Dispose()
    {
        if (_instance is not null)
        {
            // The shell may still hold it: the owner goes, the small native block stays for its last calls.
            _instance->Owner = 0;
            _instance = null;
            _self.Free();
        }
    }

    public static byte[] Text(string text) => Encoding.Unicode.GetBytes(text + "\0");

    /// <summary>A <c>FILEGROUPDESCRIPTOR</c> of <paramref name="names"/>: 592 bytes an entry in Unicode, 332 in ANSI.</summary>
    public static byte[] Descriptor(bool unicode, params string[] names)
    {
        var size = unicode ? 592 : 332;
        var bytes = new byte[4 + (size * names.Length)];
        BitConverter.TryWriteBytes(bytes, names.Length);
        for (var i = 0; i < names.Length; i++)
        {
            var name = unicode ? Encoding.Unicode.GetBytes(names[i]) : Encoding.Latin1.GetBytes(names[i]);
            name.CopyTo(bytes, 4 + (size * i) + 72);
        }

        return bytes;
    }

    private int Get(FormatEtc* asked, StgMedium* medium)
    {
        if (Find(asked) is not { } offer)
        {
            return NoFormat;
        }

        if (offer.HeldBack && !LetGo)
        {
            return NoFormat;
        }

        *medium = new StgMedium { Tymed = offer.Tymed };
        switch (offer.Tymed)
        {
            case TymedStream:
                fixed (byte* bytes = offer.Bytes)
                {
                    medium->Value = SHCreateMemStream(bytes, (uint)offer.Bytes.Length);
                }

                return medium->Value == 0 ? Unexpected : Ok;
            case TymedStorage:
                // STGM_CREATE | STGM_READWRITE | STGM_SHARE_EXCLUSIVE | STGM_DELETEONRELEASE: a temporary file of its own.
                nint storage;
                var made = StgCreateDocfile(null, 0x04001012, 0, &storage);
                medium->Value = storage;
                return made;
            default:
                var memory = GlobalAlloc(0x2, (nuint)offer.Bytes.Length);
                var at = GlobalLock(memory);
                offer.Bytes.CopyTo(new Span<byte>((void*)at, offer.Bytes.Length));
                _ = GlobalUnlock(memory);
                medium->Value = memory;
                return Ok;
        }
    }

    private Offer? Find(FormatEtc* asked)
        => _offers.Find(o => o.Format == asked->Format && (o.Index < 0 || asked->Index < 0 ? o.Index <= 0 : o.Index == asked->Index) && (asked->Tymed & o.Tymed) != 0);

    private static StandInDragSource? Of(Instance* self) => self->Owner == 0 ? null : GCHandle.FromIntPtr(self->Owner).Target as StandInDragSource;

    private static nint* MakeTable()
    {
        var table = (nint*)NativeMemory.Alloc((nuint)(12 * sizeof(nint)));
        table[0] = (nint)(delegate* unmanaged[Stdcall]<Instance*, Guid*, nint*, int>)&QueryInterface;
        table[1] = (nint)(delegate* unmanaged[Stdcall]<Instance*, uint>)&Count;
        table[2] = (nint)(delegate* unmanaged[Stdcall]<Instance*, uint>)&Count;
        table[3] = (nint)(delegate* unmanaged[Stdcall]<Instance*, FormatEtc*, StgMedium*, int>)&GetData;
        table[4] = (nint)(delegate* unmanaged[Stdcall]<Instance*, FormatEtc*, StgMedium*, int>)&GetDataHere;
        table[5] = (nint)(delegate* unmanaged[Stdcall]<Instance*, FormatEtc*, int>)&QueryGetData;
        table[6] = (nint)(delegate* unmanaged[Stdcall]<Instance*, FormatEtc*, FormatEtc*, int>)&Canonical;
        table[7] = (nint)(delegate* unmanaged[Stdcall]<Instance*, FormatEtc*, StgMedium*, int, int>)&SetData;
        table[8] = (nint)(delegate* unmanaged[Stdcall]<Instance*, uint, nint*, int>)&EnumFormats;
        table[9] = (nint)(delegate* unmanaged[Stdcall]<Instance*, nint, uint, nint, nint, int>)&Advise;
        table[10] = (nint)(delegate* unmanaged[Stdcall]<Instance*, uint, int>)&Unadvise;
        table[11] = (nint)(delegate* unmanaged[Stdcall]<Instance*, nint*, int>)&EnumAdvise;
        return table;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int QueryInterface(Instance* self, Guid* iid, nint* result)
    {
        var known = *iid == IidUnknown || *iid == IidDataObject;
        *result = known ? (nint)self : 0;
        return known ? Ok : NoInterface;
    }

    /// <summary>Nothing is counted: the block is a few bytes of a check that ends.</summary>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Count(Instance* self) => 1;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetData(Instance* self, FormatEtc* asked, StgMedium* medium)
    {
        try
        {
            return Of(self)?.Get(asked, medium) ?? Unexpected;
        }
        catch (Exception ex)
        {
            Themia.Core.Diagnostics.Log.Error("drop-check", "the stand-in drag source failed", ex);
            return Unexpected;
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetDataHere(Instance* self, FormatEtc* asked, StgMedium* medium) => NoFormat;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int QueryGetData(Instance* self, FormatEtc* asked) => Of(self)?.Find(asked) is null ? NoFormat : Ok;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Canonical(Instance* self, FormatEtc* asked, FormatEtc* result) => NotImplemented;

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int SetData(Instance* self, FormatEtc* format, StgMedium* medium, int release)
    {
        if (release != 0)
        {
            ReleaseStgMedium(medium);
        }

        return Ok;
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EnumFormats(Instance* self, uint direction, nint* result)
    {
        *result = 0;
        if (direction != 1 || Of(self) is not { } owner)
        {
            return NotImplemented;
        }

        var formats = owner._offers.Select(o => new FormatEtc { Format = o.Format, Aspect = 1, Index = -1, Tymed = o.Tymed }).ToArray();
        fixed (FormatEtc* first = formats)
        {
            return SHCreateStdEnumFmtEtc((uint)formats.Length, first, result);
        }
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Advise(Instance* self, nint format, uint flags, nint sink, nint connection) => unchecked((int)0x80040003);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Unadvise(Instance* self, uint connection) => unchecked((int)0x80040003);

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EnumAdvise(Instance* self, nint* result) => unchecked((int)0x80040003);

    [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial uint RegisterClipboardFormatW(string name);

    [LibraryImport("kernel32.dll")]
    private static partial nint GlobalAlloc(uint flags, nuint bytes);

    [LibraryImport("kernel32.dll")]
    private static partial nint GlobalLock(nint memory);

    [LibraryImport("kernel32.dll")]
    private static partial int GlobalUnlock(nint memory);

    [LibraryImport("shlwapi.dll")]
    private static partial nint SHCreateMemStream(byte* bytes, uint length);

    [LibraryImport("ole32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int StgCreateDocfile(string? name, uint mode, uint reserved, nint* storage);

    [LibraryImport("ole32.dll")]
    private static partial void ReleaseStgMedium(StgMedium* medium);

    [LibraryImport("shell32.dll")]
    private static partial int SHCreateStdEnumFmtEtc(uint count, FormatEtc* formats, nint* result);

    private sealed record Offer(ushort Format, int Index, byte[] Bytes, uint Tymed, bool HeldBack);

    [StructLayout(LayoutKind.Sequential)]
    private struct Instance
    {
        public nint* Table;
        public nint Owner;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FormatEtc
    {
        public ushort Format;
        public nint Device;
        public uint Aspect;
        public int Index;
        public uint Tymed;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct StgMedium
    {
        public uint Tymed;
        public nint Value;
        public nint Release;
    }
}
#endif
