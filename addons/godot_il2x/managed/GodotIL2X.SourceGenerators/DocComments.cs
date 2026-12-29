using System;
using System.Collections.Generic;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GodotIL2X.SourceGenerators;

/// <summary>
/// Turns the XML doc comments of C# (<c>/// &lt;summary&gt;</c>) into the text of Godot's
/// class reference, which the editor's help shows. Godot's text has its own marks
/// (<c>[code]</c>, <c>[param name]</c>), and a line break in it starts a new paragraph.
/// </summary>
internal static class DocComments
{
    /// <summary>
    /// The doc comment in front of the declaration of <paramref name="symbol"/>, as one
    /// element that holds its parts (summary, remarks, param, returns), or null.
    ///
    /// The comment is read from the source text, and not asked of the compiler: a project
    /// that writes no documentation file is compiled without doc comments, and the
    /// compiler then has none to give.
    /// </summary>
    public static XElement? Read(ISymbol symbol)
    {
        foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
        {
            SyntaxNode node = reference.GetSyntax();
            // A field: the comment stands in front of the whole declaration.
            if (node is VariableDeclaratorSyntax && node.Parent?.Parent is SyntaxNode declaration)
            {
                node = declaration;
            }
            string text = CommentText(node.GetLeadingTrivia().ToFullString());
            if (text.Length == 0)
            {
                continue;
            }
            try
            {
                return XElement.Parse("<doc>" + text + "</doc>", LoadOptions.PreserveWhitespace);
            }
            catch (XmlException)
            {
                // A comment that is not XML is not documentation Godot could show.
                return null;
            }
        }
        return null;
    }

    /// <summary>The lines that start with <c>///</c> directly in front of a declaration, without the slashes.</summary>
    private static string CommentText(string trivia)
    {
        string[] lines = trivia.Replace("\r\n", "\n").Split('\n');
        int last = lines.Length - 1;
        while (last >= 0 && lines[last].Trim().Length == 0)
        {
            last--;
        }
        int first = last + 1;
        while (first > 0 && IsDocLine(lines[first - 1]))
        {
            first--;
        }
        var text = new StringBuilder();
        for (int i = first; i <= last; i++)
        {
            string line = lines[i].TrimStart().Substring(3);
            text.Append(line.StartsWith(" ", StringComparison.Ordinal) ? line.Substring(1) : line).Append('\n');
        }
        return text.ToString();
    }

    private static bool IsDocLine(string line)
    {
        string trimmed = line.TrimStart();
        return trimmed.StartsWith("///", StringComparison.Ordinal) && !trimmed.StartsWith("////", StringComparison.Ordinal);
    }

    /// <summary>The summary: the short description of a class.</summary>
    public static string Summary(XElement? doc) => Part(doc, "summary");

    /// <summary>The remarks: the long description of a class.</summary>
    public static string Remarks(XElement? doc) => Part(doc, "remarks");

    /// <summary>
    /// The one description Godot keeps for a property, method, signal or constant: the summary,
    /// the remarks, and for a method or signal what the comment says about each parameter and
    /// the result.
    /// </summary>
    public static string Description(ISymbol symbol)
    {
        XElement? doc = Read(symbol);
        if (doc == null)
        {
            return "";
        }
        var lines = new List<string>();
        Add(lines, Summary(doc));
        Add(lines, Remarks(doc));
        foreach (XElement parameter in doc.Elements("param"))
        {
            string name = (string?)parameter.Attribute("name") ?? "";
            string text = Render(parameter);
            if (name.Length > 0 && text.Length > 0)
            {
                lines.Add("[param " + GodotNaming.Member(name) + "]: " + text);
            }
        }
        string returns = Part(doc, "returns");
        if (returns.Length > 0)
        {
            lines.Add("[b]Returns:[/b] " + returns);
        }
        return string.Join("\n", lines);
    }

    private static void Add(List<string> lines, string text)
    {
        if (text.Length > 0)
        {
            lines.Add(text);
        }
    }

    private static string Part(XElement? doc, string name)
    {
        XElement? element = doc?.Element(name);
        return element == null ? "" : Render(element);
    }

    // ---- From the elements of a C# comment to Godot's marks ----

    private static string Render(XElement element)
    {
        var writer = new Writer();
        RenderChildren(element, writer);
        return writer.Finish();
    }

    private static void RenderChildren(XElement element, Writer writer)
    {
        foreach (XNode node in element.Nodes())
        {
            if (node is XText text)
            {
                writer.Text(text.Value);
            }
            else if (node is XElement child)
            {
                RenderElement(child, writer);
            }
        }
    }

    private static void RenderElement(XElement element, Writer writer)
    {
        switch (element.Name.LocalName)
        {
            case "para":
                writer.Break();
                RenderChildren(element, writer);
                writer.Break();
                break;
            case "br":
                writer.Break();
                break;
            case "c":
                writer.Raw("[code]" + Collapse(element.Value).Trim() + "[/code]");
                break;
            case "code":
                writer.Code(element.Value);
                break;
            case "see":
            case "seealso":
                if (element.Attribute("cref") is XAttribute cref)
                {
                    writer.Raw("[code]" + ReferenceName(cref.Value) + "[/code]");
                }
                else if (element.Attribute("langword") is XAttribute word)
                {
                    writer.Raw("[code]" + word.Value + "[/code]");
                }
                else if (element.Attribute("href") is XAttribute link)
                {
                    string shown = Collapse(element.Value).Trim();
                    writer.Raw("[url=" + link.Value + "]" + (shown.Length > 0 ? Escape(shown) : link.Value) + "[/url]");
                }
                else
                {
                    RenderChildren(element, writer);
                }
                break;
            case "paramref":
            case "typeparamref":
                string name = (string?)element.Attribute("name") ?? "";
                writer.Raw(element.Name.LocalName == "paramref" ? "[param " + GodotNaming.Member(name) + "]" : "[code]" + name + "[/code]");
                break;
            case "b":
            case "strong":
                writer.Raw("[b]");
                RenderChildren(element, writer);
                writer.Raw("[/b]");
                break;
            case "i":
            case "em":
                writer.Raw("[i]");
                RenderChildren(element, writer);
                writer.Raw("[/i]");
                break;
            case "list":
                foreach (XElement item in element.Elements("item"))
                {
                    writer.Break();
                    writer.Raw("- ");
                    XElement? term = item.Element("term");
                    XElement? description = item.Element("description");
                    if (term == null && description == null)
                    {
                        RenderChildren(item, writer);
                        continue;
                    }
                    if (term != null)
                    {
                        RenderChildren(term, writer);
                        if (description != null)
                        {
                            writer.Raw(": ");
                        }
                    }
                    if (description != null)
                    {
                        RenderChildren(description, writer);
                    }
                }
                writer.Break();
                break;
            default:
                RenderChildren(element, writer);
                break;
        }
    }

    /// <summary>What a reader calls the thing a <c>cref</c> names: <c>M:Game.Enemy.Hit(System.Int32)</c> and <c>Enemy.Hit</c> are both <c>Enemy.Hit</c>.</summary>
    private static string ReferenceName(string cref)
    {
        string name = cref;
        if (name.Length > 2 && name[1] == ':')
        {
            name = name.Substring(2);
        }
        int arguments = name.IndexOf('(');
        if (arguments >= 0)
        {
            name = name.Substring(0, arguments);
        }
        return name.Trim();
    }

    private static string Collapse(string text)
    {
        var result = new StringBuilder(text.Length);
        bool space = false;
        foreach (char c in text)
        {
            if (char.IsWhiteSpace(c))
            {
                space = true;
                continue;
            }
            if (space)
            {
                result.Append(' ');
                space = false;
            }
            result.Append(c);
        }
        if (space)
        {
            result.Append(' ');
        }
        return result.ToString();
    }

    /// <summary>A square bracket would start a mark of Godot's text.</summary>
    private static string Escape(string text)
    {
        if (text.IndexOf('[') < 0 && text.IndexOf(']') < 0)
        {
            return text;
        }
        var result = new StringBuilder(text.Length + 8);
        foreach (char c in text)
        {
            if (c == '[')
            {
                result.Append("[lb]");
            }
            else if (c == ']')
            {
                result.Append("[rb]");
            }
            else
            {
                result.Append(c);
            }
        }
        return result.ToString();
    }

    /// <summary>Collects paragraphs: in Godot's text every line is one.</summary>
    private sealed class Writer
    {
        private readonly List<string> _lines = new List<string>();
        private readonly StringBuilder _current = new StringBuilder();

        public void Text(string text)
        {
            string collapsed = Escape(Collapse(text));
            if (_current.Length == 0)
            {
                collapsed = collapsed.TrimStart();
            }
            _current.Append(collapsed);
        }

        public void Raw(string text) => _current.Append(text);

        public void Break()
        {
            string line = _current.ToString().Trim();
            _current.Clear();
            if (line.Length > 0)
            {
                _lines.Add(line);
            }
        }

        /// <summary>A block of code keeps its lines, without the indentation they share.</summary>
        public void Code(string code)
        {
            Break();
            var lines = new List<string>(code.Replace("\r\n", "\n").Replace("\t", "    ").Split('\n'));
            while (lines.Count > 0 && lines[0].Trim().Length == 0)
            {
                lines.RemoveAt(0);
            }
            while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }
            int indent = int.MaxValue;
            foreach (string line in lines)
            {
                if (line.Trim().Length > 0)
                {
                    indent = Math.Min(indent, line.Length - line.TrimStart().Length);
                }
            }
            _lines.Add("[codeblock]");
            foreach (string line in lines)
            {
                _lines.Add(line.Trim().Length == 0 ? "" : line.Substring(indent).TrimEnd());
            }
            _lines.Add("[/codeblock]");
        }

        public string Finish()
        {
            Break();
            return string.Join("\n", _lines);
        }
    }

    // ---- The class reference of one class, as Godot reads it ----

    /// <summary>Godot's names of the types of a Variant, for the type a property is listed with.</summary>
    private static readonly string[] s_typeNames =
    {
        "Variant", "bool", "int", "float", "String", "Vector2", "Vector2i", "Rect2", "Rect2i", "Vector3", "Vector3i",
        "Transform2D", "Vector4", "Vector4i", "Plane", "Quaternion", "AABB", "Basis", "Transform3D", "Projection",
        "Color", "StringName", "NodePath", "RID", "Object", "Callable", "Signal", "Dictionary", "Array",
        "PackedByteArray", "PackedInt32Array", "PackedInt64Array", "PackedFloat32Array", "PackedFloat64Array",
        "PackedStringArray", "PackedVector2Array", "PackedVector3Array", "PackedColorArray", "PackedVector4Array",
    };

    public static string TypeName(int variantType, string className)
    {
        if (variantType == 24 && className.Length > 0)
        {
            return className;
        }
        return variantType >= 0 && variantType < s_typeNames.Length ? s_typeNames[variantType] : "Variant";
    }

    public static void Open(StringBuilder xml, string className, string inherits, string brief, string description)
    {
        xml.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" ?>\n");
        xml.Append("<class name=\"").Append(Xml(className)).Append("\" inherits=\"").Append(Xml(inherits)).Append("\">\n");
        xml.Append("<brief_description>\n").Append(Xml(brief)).Append("\n</brief_description>\n");
        xml.Append("<description>\n").Append(Xml(description)).Append("\n</description>\n");
        xml.Append("<tutorials>\n</tutorials>\n");
    }

    public static void Close(StringBuilder xml) => xml.Append("</class>\n");

    public static string Xml(string text)
    {
        return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    }
}
