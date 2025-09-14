using Markdig;
using System.IO;
using System.Text.RegularExpressions;
using LiteMD.Models;

namespace LiteMD.Services
{
    public interface IMarkdownService
    {
        string ConvertToHtml(string markdown, string fileName, bool isDarkTheme, int fontSize);
        List<TocItem> GenerateTableOfContents(string markdown);
    }

    public class MarkdownService : IMarkdownService
    {
        private readonly MarkdownPipeline _pipeline;

        public MarkdownService()
        {
            _pipeline = new MarkdownPipelineBuilder()
                .UseAdvancedExtensions()
                .Build();
        }

        public string ConvertToHtml(string markdown, string fileName, bool isDarkTheme, int fontSize)
        {
            var html = Markdown.ToHtml(markdown, _pipeline);
            return GenerateHtmlContent(html, fileName, isDarkTheme, fontSize);
        }

        public List<TocItem> GenerateTableOfContents(string markdown)
        {
            var tocItems = new List<TocItem>();
            var headingRegex = new Regex(@"^(#{1,6})\s+(.+)$", RegexOptions.Multiline);
            var matches = headingRegex.Matches(markdown);

            foreach (Match match in matches)
            {
                var level = match.Groups[1].Value.Length;
                var title = match.Groups[2].Value.Trim();
                var anchor = GenerateAnchor(title);

                tocItems.Add(new TocItem
                {
                    Title = title,
                    Level = level,
                    Anchor = anchor
                });
            }

            return tocItems;
        }

        private string GenerateAnchor(string title)
        {
            var anchor = title.ToLower()
                .Replace(" ", "-")
                .Replace("　", "-")
                .Replace("\t", "");
            return Regex.Replace(anchor, @"[^\w\-\u3040-\u309F\u30A0-\u30FF\u4E00-\u9FAF]", "");
        }

        private string GenerateHtmlContent(string markdownHtml, string fileName, bool isDarkTheme, int fontSize)
        {
            var theme = isDarkTheme ? "dark" : "light";

            return $@"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1.0'>
    <title>{fileName}</title>
    <link rel='stylesheet' href='https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/styles/{(isDarkTheme ? "github-dark" : "github")}.min.css'>
    <script src='https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.9.0/highlight.min.js'></script>
    <style>
        :root {{
            --bg-color: {(isDarkTheme ? "#1e1e1e" : "#ffffff")};
            --text-color: {(isDarkTheme ? "#d4d4d4" : "#333333")};
            --border-color: {(isDarkTheme ? "#404040" : "#e1e4e8")};
            --code-bg: {(isDarkTheme ? "#2d2d30" : "#f6f8fa")};
            --blockquote-border: {(isDarkTheme ? "#4a4a4a" : "#dfe2e5")};
        }}

        body {{
            font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', 'Noto Sans', Helvetica, Arial, sans-serif, 'Apple Color Emoji', 'Segoe UI Emoji';
            font-size: {fontSize}px;
            line-height: 1.6;
            color: var(--text-color);
            background-color: var(--bg-color);
            max-width: none;
            margin: 0;
            padding: 20px 40px;
            overflow-x: auto;
        }}

        h1, h2, h3, h4, h5, h6 {{
            margin-top: 24px;
            margin-bottom: 16px;
            font-weight: 600;
            line-height: 1.25;
            scroll-margin-top: 20px;
        }}

        h1 {{ font-size: 2em; border-bottom: 1px solid var(--border-color); padding-bottom: 10px; }}
        h2 {{ font-size: 1.5em; border-bottom: 1px solid var(--border-color); padding-bottom: 8px; }}
        h3 {{ font-size: 1.25em; }}
        h4 {{ font-size: 1em; }}
        h5 {{ font-size: 0.875em; }}
        h6 {{ font-size: 0.85em; color: #6a737d; }}

        p {{ margin-bottom: 16px; }}

        code {{
            background-color: var(--code-bg);
            padding: 2px 4px;
            border-radius: 3px;
            font-family: 'SFMono-Regular', Consolas, 'Liberation Mono', Menlo, monospace;
            font-size: 85%;
        }}

        pre {{
            background-color: var(--code-bg);
            padding: 16px;
            border-radius: 6px;
            overflow-x: auto;
            margin-bottom: 16px;
        }}

        pre code {{
            background-color: transparent;
            padding: 0;
        }}

        blockquote {{
            margin: 0 0 16px 0;
            padding: 0 1em;
            color: #6a737d;
            border-left: 4px solid var(--blockquote-border);
        }}

        table {{
            border-spacing: 0;
            border-collapse: collapse;
            margin-bottom: 16px;
            width: 100%;
        }}

        table th, table td {{
            padding: 6px 13px;
            border: 1px solid var(--border-color);
        }}

        table th {{
            font-weight: 600;
            background-color: var(--code-bg);
        }}

        ul, ol {{
            margin-bottom: 16px;
            padding-left: 2em;
        }}

        li {{
            margin-bottom: 4px;
        }}

        img {{
            max-width: 100%;
            height: auto;
            border-radius: 6px;
            margin: 16px 0;
        }}

        a {{
            color: {(isDarkTheme ? "#58a6ff" : "#0969da")};
            text-decoration: none;
        }}

        a:hover {{
            text-decoration: underline;
        }}

        hr {{
            height: 1px;
            background-color: var(--border-color);
            border: none;
            margin: 24px 0;
        }}

        .highlight {{
            background-color: #ffff00;
            color: #000;
            padding: 0 2px;
        }}

        ::-webkit-scrollbar {{
            width: 8px;
        }}

        ::-webkit-scrollbar-track {{
            background: var(--bg-color);
        }}

        ::-webkit-scrollbar-thumb {{
            background: var(--border-color);
            border-radius: 4px;
        }}

        ::-webkit-scrollbar-thumb:hover {{
            background: #888;
        }}
    </style>
</head>
<body>
    {markdownHtml}
    <script>
        hljs.highlightAll();

        document.addEventListener('DOMContentLoaded', function() {{
            if (window.location.hash) {{
                const element = document.getElementById(window.location.hash.substring(1));
                if (element) {{
                    element.scrollIntoView({{ behavior: 'smooth' }});
                }}
            }}
        }});

        function highlightSearch(term) {{
            if (!term) return;

            const walker = document.createTreeWalker(
                document.body,
                NodeFilter.SHOW_TEXT,
                null,
                false
            );

            const textNodes = [];
            let node;
            while (node = walker.nextNode()) {{
                textNodes.push(node);
            }}

            textNodes.forEach(textNode => {{
                const parent = textNode.parentNode;
                if (parent.tagName === 'SCRIPT' || parent.tagName === 'STYLE') return;

                const text = textNode.textContent;
                const regex = new RegExp(`(${{term.replace(/[.*+?^${{}}()|[\\]\\\\]/g, '\\\\$&')}})`, 'gi');

                if (regex.test(text)) {{
                    const highlightedHtml = text.replace(regex, '<span class=""highlight"">$1</span>');
                    const wrapper = document.createElement('div');
                    wrapper.innerHTML = highlightedHtml;

                    while (wrapper.firstChild) {{
                        parent.insertBefore(wrapper.firstChild, textNode);
                    }}
                    parent.removeChild(textNode);
                }}
            }});
        }}

        function clearHighlight() {{
            const highlights = document.querySelectorAll('.highlight');
            highlights.forEach(highlight => {{
                const parent = highlight.parentNode;
                parent.insertBefore(document.createTextNode(highlight.textContent), highlight);
                parent.removeChild(highlight);
            }});
        }}

        window.searchTerm = '';
        window.currentSearchIndex = 0;
    </script>
</body>
</html>";
        }
    }
}