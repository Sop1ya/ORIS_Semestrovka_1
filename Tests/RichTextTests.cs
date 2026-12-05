using System.Text.Json;
using Semestrovka_1.Framework;
using Xunit;
namespace Semestrovka_1.Tests;

public class RichTextTests
{
    [Fact]
    public void FormattingAndOneWordSurviveNormalization()
    {
        string json = RichText.Normalize("""[{"Tag":"b","Text":"Правила","Color":"#ff0000","Size":"5"}]""");
        using var result = JsonDocument.Parse(json);
        var node = result.RootElement[0];
        Assert.Equal("Правила", node.GetProperty("Text").GetString());
        Assert.Equal("#ff0000", node.GetProperty("Color").GetString());
        Assert.Equal("5", node.GetProperty("Size").GetString());
    }

    [Theory]
    [InlineData("""[{"Tag":"script","Text":"alert(1)"}]""")]
    [InlineData("""[{"Tag":"p","Text":"Text","Color":"url(evil)"}]""")]
    [InlineData("""[{"Tag":"p","Text":"Text","Size":"999"}]""")]
    [InlineData("""[{"Tag":"p","Text":" "}]""")]
    public void InvalidFormattingIsRejected(string json)
        => Assert.Throws<JsonException>(() => RichText.Normalize(json));
}