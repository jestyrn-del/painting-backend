using System.Xml;
using System.Xml.Linq;

namespace Engineering_backend.Services.Email;

internal static class ReplyMarkup
{
    // Rebuild only the formatting supported by the request editor.
    public static string? Clean(string? html)
    {
        if (string.IsNullOrWhiteSpace(html)) return null;
        var source = "<body>" + html.Replace("<br>", "<br/>").Replace("&nbsp;", "&#160;") + "</body>";
        using var reader = XmlReader.Create(new StringReader(source), new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });
        var root = XElement.Load(reader, LoadOptions.PreserveWhitespace);
        foreach (var node in root.Descendants())
        {
            if (node.Name.Namespace != XNamespace.None || node.Name.LocalName is not
                ("p" or "strong" or "em" or "s" or "u" or "br" or "a" or "ul" or "ol" or "li"
                or "h1" or "h2" or "h3" or "h4" or "h5" or "h6" or "blockquote" or "code" or "pre"))
                throw new XmlException();
            var href = (string?)node.Attribute("href");
            var style = ((string?)node.Attribute("style"))?.TrimEnd(';');
            node.RemoveAttributes();
            if (style is "text-align: left" or "text-align: right" or "text-align: center")
                node.SetAttributeValue("style", style);
            if (node.Name == "a")
            {
                if (!Uri.TryCreate(href, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https" or "mailto"))
                    throw new XmlException();
                node.SetAttributeValue("href", uri.AbsoluteUri);
                node.SetAttributeValue("style", "color:#F6A71A;text-decoration:underline");
            }
        }
        if (root.DescendantNodes().Any(n => n is not XElement && n.GetType() != typeof(XText)) ||
            string.IsNullOrWhiteSpace(root.Value) || root.Value.Length > 5000)
            throw new XmlException();
        return string.Concat(root.Nodes().Select(n => n.ToString(SaveOptions.DisableFormatting)));
    }
}
