using Semestrovka_1.Framework.Templating;
using Xunit;

namespace Semestrovka_1.Tests;

public class TemplateTests
{
    private readonly HtmlTemplateRenderer renderer = new();

    [Fact]
    public void ValuesAreEncodedIncludingAttributes()
    {
        string html = renderer.RenderFromString("${Name}", new { Name = "<script>\"&" });
        Assert.Equal("&lt;script&gt;&quot;&amp;", html);
    }

    [Fact]
    public void NestedConditionsAndLoopsUseCurrentAndParentModels()
    {
        string template = """
            $if Visible
            $foreach Groups
            ${Title}
            $foreach Children
            $if Value >= 2
            $if Active
            ${Name}:${Title}
            $else
            disabled
            $endif
            $else
            small
            $endif
            $endfor
            $endfor
            $else
            hidden
            $endif
            """;
        var model = new
        {
            Visible = true,
            Groups = new[] { new { Title = "UNO", Children = new[] {
                new { Name = "red", Value = 2, Active = true },
                new { Name = "blue", Value = 1, Active = true },
                new { Name = "green", Value = 4, Active = false }
            } } }
        };
        string html = renderer.RenderFromString(template, model);
        Assert.Contains("red:UNO", html);
        Assert.Contains("small", html);
        Assert.Contains("disabled", html);
        Assert.DoesNotContain("$", html);
        Assert.DoesNotContain("hidden", html);
    }

    [Fact]
    public void EmptyCollectionAndFalseConditionHaveNoOutput()
    {
        Assert.Equal("", renderer.RenderFromString("$foreach Items\n${Name}\n$endfor", new { Items = Array.Empty<object>() }));
        Assert.Equal("no\n", renderer.RenderFromString("$if Visible\nyes\n$else\nno\n$endif", new { Visible = false }));
    }

    [Theory]
    [InlineData("$if Visible\ntext")]
    [InlineData("$foreach Items\ntext\n$endif")]
    [InlineData("$else")]
    public void BrokenTemplateProducesClearError(string template)
        => Assert.Throws<FormatException>(() => renderer.RenderFromString(template, new { Visible = true }));
}
