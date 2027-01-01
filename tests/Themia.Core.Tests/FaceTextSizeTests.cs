using Themia.Tests;
using Xunit;

namespace Themia.Core.Tests;

/// <summary>
/// [S-24896] A face's text is as large as its box lets it be, so Windows' own text size may not enlarge it once more: a time that filled its box was cut.
/// The texts are WinUI's, so this reads the source.
/// </summary>
public sealed class FaceTextSizeTests
{
    [Theory]
    [InlineData("Faces", "FacePanel.cs", "IsTextScaleFactorEnabled = false")]
    [InlineData("Faces", "FacePanel.cs", "TextRuler _ruler = new(boxed: true)")]
    [InlineData("Faces", "ArtPanel.cs", "IsTextScaleFactorEnabled = false")]
    [InlineData("Faces", "ArtPanel.cs", "TextRuler _ruler = new(boxed: true)")]
    [InlineData("Widgets", "FlipPart.cs", "IsTextScaleFactorEnabled = false")]
    public void S24896_windows_text_size_does_not_enlarge_a_faces_text(string folder, string file, string says)
        => Assert.Contains(says, File.ReadAllText(RepoFiles.At("src", "Themia.Sdk.WinUI", folder, file)), StringComparison.Ordinal);
}
