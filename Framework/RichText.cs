using System.Text.Json;

namespace Semestrovka_1.Framework;

// Храним дерево текста, а не произвольный HTML.
public static class RichText
{
    public const int MaxTextLength = 20000;
    private const int MaxStoredLength = 240000;

    public sealed class Node
    {
        public string Tag { get; set; } = "span";
        public string Text { get; set; } = "";
        public string Color { get; set; } = "";
        public string Size { get; set; } = "";
        public List<Node> Children { get; set; } = new();
    }

    private static readonly HashSet<string> Tags = new() { "span", "div", "p", "br", "b", "strong", "i", "em", "u", "s", "strike", "ul", "ol", "li", "font" };
    public static string Normalize(string json)
    {
        var nodes = JsonSerializer.Deserialize<List<Node>>(json, new JsonSerializerOptions { MaxDepth = 32 })
            ?? throw new JsonException();
        int count = 0;
        int textLength = 0;
        bool hasText = false;
        void Check(List<Node> list, int depth)
        {
            if (depth > 12) throw new JsonException();
            foreach (var node in list)
            {
                if (node == null || ++count > 1000 || !Tags.Contains(node.Tag) || node.Text == null || node.Children == null)
                    throw new JsonException();
                textLength += node.Text.Length;
                if (textLength > MaxTextLength) throw new JsonException();
                hasText |= !string.IsNullOrWhiteSpace(node.Text);
                if (node.Color != "" && !System.Text.RegularExpressions.Regex.IsMatch(node.Color ?? "", "^#[0-9a-fA-F]{6}$"))
                    throw new JsonException();
                if (node.Size != "" && node.Size is not ("1" or "2" or "3" or "4" or "5" or "6" or "7"))
                    throw new JsonException();
                Check(node.Children, depth + 1);
            }
        }
        Check(nodes, 0);
        if (!hasText) throw new JsonException();
        string result = JsonSerializer.Serialize(nodes);
        if (result.Length > MaxStoredLength) throw new JsonException();
        return result;
    }
}