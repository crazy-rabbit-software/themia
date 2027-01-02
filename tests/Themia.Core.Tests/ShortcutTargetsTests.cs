using System.Buffers.Binary;
using System.Text;
using Themia.Sdk;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>[S-25002] What a shortcut points to, read from its own bytes: links built here by [MS-SHLLINK], and damaged ones.</summary>
public sealed class ShortcutTargetsTests
{
    private const int HasIdList = 1, HasLinkInfo = 2, HasName = 4, HasArguments = 0x20, IsUnicode = 0x80;

    private static byte[] Link(int flags, params byte[][] parts)
    {
        var header = new byte[0x4C];
        BinaryPrimitives.WriteInt32LittleEndian(header, 0x4C);
        new byte[] { 0x01, 0x14, 0x02, 0, 0, 0, 0, 0, 0xC0, 0, 0, 0, 0, 0, 0, 0x46 }.CopyTo(header, 4);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(0x14), flags);
        return [.. header, .. parts.SelectMany(p => p)];
    }

    private static byte[] U32(params int[] numbers) => [.. numbers.SelectMany(BitConverter.GetBytes)];

    private static byte[] Ansi(string text) => [.. Encoding.Latin1.GetBytes(text), 0];

    private static byte[] Wide(string text) => [.. Encoding.Unicode.GetBytes(text), 0, 0];

    private static byte[] Local(string path)
    {
        var body = Ansi(path);
        return [.. U32(0x1C + body.Length + 1, 0x1C, 1, 0, 0x1C, 0, 0x1C + body.Length), .. body, 0];
    }

    private static byte[] LocalWide(string path)
    {
        var (narrow, wide) = (Ansi("C:\\?"), Wide(path));
        var size = 0x24 + narrow.Length + wide.Length + 2;
        return [.. U32(size, 0x24, 1, 0, 0x24, 0, 0x24 + narrow.Length - 1, 0x24 + narrow.Length, 0x24 + narrow.Length + wide.Length), .. narrow, .. wide, 0, 0];
    }

    private static byte[] Share(string share, string rest)
    {
        byte[] net = [.. U32(0x14 + share.Length + 1, 2, 0x14, 0, 0x20000), .. Ansi(share)];
        return [.. U32(0x1C + net.Length + rest.Length + 1, 0x1C, 2, 0, 0, 0x1C, 0x1C + net.Length), .. net, .. Ansi(rest)];
    }

    private static byte[] Text(string text) => [.. BitConverter.GetBytes((ushort)text.Length), .. Encoding.Unicode.GetBytes(text)];

    private static byte[] Variables(string path)
    {
        var block = new byte[0x314];
        BinaryPrimitives.WriteInt32LittleEndian(block, 0x314);
        BinaryPrimitives.WriteUInt32LittleEndian(block.AsSpan(4), 0xA0000001);
        Encoding.Unicode.GetBytes(path).CopyTo(block, 268);
        return block;
    }

    [Fact]
    public void S25002_a_link_names_its_path_on_a_drive_or_a_share()
    {
        Assert.Equal(@"C:\Tools\app.exe", ShortcutTargets.Link(Link(HasLinkInfo, Local(@"C:\Tools\app.exe"))));
        Assert.Equal(@"C:\Tools\app.exe", ShortcutTargets.Link(Link(HasIdList | HasLinkInfo, [4, 0, 9, 9, 0, 0], Local(@"C:\Tools\app.exe"))));
        Assert.Equal("C:\\\u30B2\u30FC\u30E0\\a.exe", ShortcutTargets.Link(Link(HasLinkInfo, LocalWide("C:\\\u30B2\u30FC\u30E0\\a.exe"))));
        Assert.Equal(@"\\gone\files\plan.docx", ShortcutTargets.Link(Link(HasLinkInfo, Share(@"\\gone\files", "plan.docx"))));
        Assert.Equal(@"\\gone\files", ShortcutTargets.Link(Link(HasLinkInfo, Share(@"\\gone\files", string.Empty))));
    }

    [Fact]
    public void S25002_without_one_its_path_with_variables_is_told_as_it_stands()
    {
        var link = Link(HasName | HasArguments | IsUnicode, Text("A note"), Text("/x"), U32(12, 0x11111111, 0), Variables(@"%windir%\notepad.exe"), U32(0));
        Assert.Equal(@"%windir%\notepad.exe", ShortcutTargets.Link(link));
    }

    [Fact]
    public void S25002_a_link_that_names_no_path_or_is_damaged_has_no_target()
    {
        Assert.Empty(ShortcutTargets.Link([]));
        Assert.Empty(ShortcutTargets.Link("not a link at all, but long enough to be looked at: 76 bytes and then some more"u8));
        Assert.Empty(ShortcutTargets.Link(Link(HasIdList, [4, 0, 9, 9, 0, 0])));

        // Cut anywhere, and every length in it wrong: an answer, never an exception.
        var whole = Link(HasIdList | HasLinkInfo | HasName | IsUnicode, [4, 0, 9, 9, 0, 0], Share(@"\\gone\files", "plan.docx"), Text("x"), Variables("%a%"));
        for (var i = 0; i < whole.Length; i++)
        {
            _ = ShortcutTargets.Link(whole.AsSpan(0, i));
            var bad = (byte[])whole.Clone();
            bad[i] = 0xFF;
            _ = ShortcutTargets.Link(bad);
        }
    }

    [Theory]
    [InlineData("[InternetShortcut]\r\nURL=steam://rungameid/440\r\nIconIndex=0", "steam://rungameid/440")]
    [InlineData("\uFEFF[internetshortcut]\nurl = x\nurl=https://example.com/?a=b ", "https://example.com/?a=b")]
    [InlineData("[Other]\nURL=https://no.example\n[InternetShortcut]\nURL=https://yes.example", "https://yes.example")]
    [InlineData("[InternetShortcut]\nURL=file:///C:/My%20Files/a.txt", @"C:\My Files\a.txt")]
    [InlineData("[InternetShortcut]\nIconIndex=0", "")]
    [InlineData("", "")]
    public void S25002_an_address_file_names_its_address(string text, string target)
    {
        Assert.Equal(target, ShortcutTargets.Url(Encoding.UTF8.GetBytes(text)));
        Assert.Equal(target, ShortcutTargets.Url([0xFF, 0xFE, .. Encoding.Unicode.GetBytes(text)]));
    }
}
