using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Semestrovka_1.Framework.Templating;

public class HtmlTemplateRenderer : IHtmlTemplateRenderer
{
    private const int MaxNestingDepth = 32;
    private abstract record Node;
    private record TextNode(string Text) : Node;
    private record IfNode(string Condition, List<Node> Yes, List<Node> No) : Node;
    private record ForNode(string Collection, List<Node> Children) : Node;

    public string RenderFromString(string htmlTemplate, object dataModel)
    {
        var lines = htmlTemplate.Replace("\r\n", "\n").Split('\n');
        int index = 0;
        var nodes = Parse(lines, ref index, 0);
        if (index != lines.Length) throw new FormatException("Лишняя закрывающая директива.");
        return Render(nodes, new List<object> { dataModel });
    }

    
private static List<Node> Parse(string[] lines, ref int index, int depth)
{
    if (depth > MaxNestingDepth)
        throw new FormatException("Слишком много вложенных блоков.");

    var nodes = new List<Node>();

    while (index < lines.Length)
    {
        string line = lines[index].Trim();

        if (line == "$else" || line == "$endif" || line == "$endfor")
            break;

        index++;

        if (line.StartsWith("$if ", StringComparison.Ordinal))
        {
            var yes = Parse(lines, ref index, depth + 1);
            var no = new List<Node>();

            if (index < lines.Length && lines[index].Trim() == "$else")
            {
                index++;
                no = Parse(lines, ref index, depth + 1);
            }

            Expect(lines, ref index, "$endif");

            nodes.Add(new IfNode(line["$if ".Length..].Trim(), yes, no));
        }
        else if (line.StartsWith("$foreach ", StringComparison.Ordinal))
        {
            var children = Parse(lines, ref index, depth + 1);

            Expect(lines, ref index, "$endfor");

            nodes.Add(new ForNode(line["$foreach ".Length..].Trim(), children));
        }
        else
        {
            nodes.Add(new TextNode(lines[index - 1] + (index < lines.Length ? "\n" : "")));
        }
    }

    return nodes;
}


    private static void Expect(string[] lines, ref int index, string directive)
    {
        if (index >= lines.Length || lines[index].Trim() != directive)
            throw new FormatException($"Ожидается {directive}.");
        index++;
    }

    private static string Render(List<Node> nodes, List<object> scope)
    {
        var output = new StringBuilder();
        foreach (var node in nodes)
        {
            switch (node)
            {
                case TextNode text:
                    output.Append(Regex.Replace(text.Text, @"\$\{([^{}]+)\}", match =>
                        WebUtility.HtmlEncode(Convert.ToString(Value(match.Groups[1].Value, scope), CultureInfo.InvariantCulture) ?? "")));
                    break;
                case IfNode condition:
                    output.Append(Render(Check(condition.Condition, scope) ? condition.Yes : condition.No, scope));
                    break;
                case ForNode loop:
                    if (Value(loop.Collection, scope) is IEnumerable items and not string)
                        foreach (var item in items)
                        {
                            if (item == null) continue;
                            var loopScope = new List<object> { item };
                            loopScope.AddRange(scope);
                            output.Append(Render(loop.Children, loopScope));
                        }
                    break;
            }
        }
        return output.ToString();
    }

    private static object? Value(string expression, List<object> scope)
    {
        var names = expression.Trim().Split('.');
        foreach (var model in scope)
        {
            object? value = model;
            bool found = true;
            foreach (string name in names)
            {
                if (value == null) return null;
                var property = value.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (property == null) { found = false; break; }
                value = property.GetValue(value);
            }
            if (found) return value;
        }
        return null;
    }

   
private static bool Check(string expression, List<object> scope)
{
    var match = Regex.Match(expression, @"^(.+?)\s*(>=|<=|==|!=|>|<)\s*(.+)$");

    if (!match.Success)
        return Value(expression, scope) is bool value && value;

    string left = Convert.ToString(
        Value(match.Groups[1].Value, scope),
        CultureInfo.InvariantCulture) ?? "";

    string right = match.Groups[3].Value.Trim().Trim('"', '\'');

    int comparison;

    bool leftIsNumber = decimal.TryParse(
        left, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal a);

    bool rightIsNumber = decimal.TryParse(
        right, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal b);

    if (leftIsNumber && rightIsNumber)
        comparison = a.CompareTo(b);
    else
        comparison = string.Compare(left, right, StringComparison.OrdinalIgnoreCase);

    switch (match.Groups[2].Value)
    {
        case "==": return comparison == 0;
        case "!=": return comparison != 0;
        case ">": return comparison > 0;
        case "<": return comparison < 0;
        case ">=": return comparison >= 0;
        case "<=": return comparison <= 0;
        default: return false;
    }
}


    public string RenderFromFile(string filePath, object dataModel) => RenderFromString(File.ReadAllText(filePath), dataModel);
    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel)
    {
        string result = RenderFromFile(inputFilePath, dataModel);
        File.WriteAllText(outputFilePath, result);
        return result;
    }
}
