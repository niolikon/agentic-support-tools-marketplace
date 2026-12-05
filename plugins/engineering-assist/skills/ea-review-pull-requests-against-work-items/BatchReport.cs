using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Codex.Review
{
    using Record = Dictionary<string, object>;
    using Sequence = List<object>;

    internal static class BatchReport
    {
        private static readonly string[] Sections = { "pull_requests", "work_items", "correlations",
            "operations", "findings", "sources", "gaps" };

        internal static string Text(Record review)
        {
            var text = new StringBuilder("# Review report\n\n");
            foreach (string field in Metadata(review))
                WriteText(text, field, review[field], 4);
            foreach (string section in Sections)
            {
                text.Append("\n## ").Append(Label(section)).Append("\n\n");
                WriteText(text, null, review[section], 4);
            }
            return text.ToString();
        }

        private static void WriteText(StringBuilder text, string label, object value, int indent)
        {
            text.Append(' ', indent);
            if (label != null) text.Append(label).Append(": ");
            var row = value as Record;
            var list = value as Sequence;
            if (row != null)
            {
                text.Append('\n');
                foreach (string field in Fields(row))
                    WriteText(text, field, row[field], indent + 2);
            }
            else if (list != null && list.Count > 0)
            {
                text.Append('\n');
                for (int i = 0; i < list.Count; i++)
                    WriteText(text, Ordinal(i + 1), list[i], indent + 2);
            }
            else
            {
                WriteTextValue(text, list != null ? "[]" : Scalar(value), indent + 2);
                text.Append('\n');
            }
        }

        private static void WriteTextValue(StringBuilder text, string value, int indent)
        {
            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                text.Append(ch);
                if (ch == '\r' && i + 1 < value.Length && value[i + 1] == '\n')
                    text.Append(value[++i]);
                if (ch == '\r' || ch == '\n')
                    text.Append(' ', indent);
            }
        }

        internal static Html Html(Record review, byte[] json)
        {
            var html = new Html(2 * Json.ByteLimit - json.Length);
            html.Raw("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\">" +
                "<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'; " +
                "base-uri 'none'; form-action 'none'\">" +
                "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">" +
                "<title>Review report</title><style>body{font:1rem system-ui;max-width:75rem;margin:2rem auto;" +
                "padding:0 1rem}nav a{margin-right:1rem}section{margin:2rem 0}article{border-top:1px solid #999;" +
                "padding:.75rem 0}dt{font-weight:600}dd{margin:0 0 .65rem 1rem;overflow-wrap:anywhere}" +
                "[data-path]{white-space:pre-wrap}</style></head><body><main><h1>Review report</h1><nav>");
            foreach (string section in Sections)
            {
                html.Raw("<a href=\"#section-" + section + "\">");
                html.Text(Label(section));
                html.Raw("</a>");
            }
            html.Raw("</nav><dl>");
            foreach (string field in Metadata(review))
                WriteField(html, field, "/" + field, review[field]);
            WriteField(html, "review_sha256", "/review_sha256", LocalFiles.Digest(json));
            html.Raw("</dl>");
            foreach (string section in Sections)
            {
                html.Section(section, Label(section));
                var rows = ((Sequence)review[section]).Cast<Record>();
                int index = 0;
                foreach (Record row in rows)
                {
                    index++;
                    string path = "/" + section + "/" + Ordinal(index - 1);
                    string prefix = section == "findings" ? "finding-" : "source-";
                    bool linked = section == "findings" || section == "sources";
                    html.Raw("<article");
                    if (linked)
                    {
                        html.Raw(" id=\"");
                        html.Text(prefix + (string)row["id"]);
                        html.Raw("\"");
                    }
                    html.Raw("><h3>");
                    html.Text(linked ? (string)row["id"] : Label(section) + " " + Ordinal(index));
                    html.Raw("</h3><dl>");
                    foreach (string field in Fields(row))
                        WriteField(html, field, path + "/" + field, row[field]);
                    html.Raw("</dl></article>");
                }
                html.Raw("</section>");
            }
            html.Raw("</main></body></html>\n");
            return html;
        }

        private static void WriteField(Html html, string field, string path, object value)
        {
            html.Raw("<dt>");
            html.Text(field);
            html.Raw("</dt><dd>");
            WriteValue(html, field, path, value);
            html.Raw("</dd>");
        }

        private static void WriteValue(Html html, string field, string path, object value)
        {
            var row = value as Record;
            var list = value as Sequence;
            if (row != null)
            {
                html.Raw("<dl>");
                foreach (string key in Fields(row))
                    WriteField(html, key, path + "/" + key, row[key]);
                html.Raw("</dl>");
            }
            else if (list != null)
            {
                html.Raw("<ol data-path=\"");
                html.Text(path);
                html.Raw("\">");
                for (int i = 0; i < list.Count; i++)
                {
                    html.Raw("<li>");
                    WriteValue(html, null, path + "/" + Ordinal(i), list[i]);
                    html.Raw("</li>");
                }
                html.Raw("</ol>");
            }
            else
            {
                string anchor = field == "source_id" ? "source-" : field == "finding" ? "finding-" : null;
                if (anchor == null)
                    html.Raw("<span");
                else
                {
                    html.Raw("<a href=\"#");
                    html.Text(anchor + (string)value);
                    html.Raw("\"");
                }
                html.Raw(" data-path=\"");
                html.Text(path);
                html.Raw(value == null ? "\" data-null=\"true\">" : "\">");
                html.Text(Scalar(value));
                html.Raw(anchor == null ? "</span>" : "</a>");
            }
        }

        private static IEnumerable<string> Metadata(Record review)
        {
            return Fields(review).Where(field => !Sections.Contains(field));
        }

        private static IEnumerable<string> Fields(Record row)
        {
            return row.Keys.OrderBy(key => key, StringComparer.Ordinal);
        }

        private static string Scalar(object value)
        {
            return value == null ? "null" : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static string Ordinal(int index) { return index.ToString(CultureInfo.InvariantCulture); }

        private static string Label(string field)
        {
            return field == "pull_requests" ? "Pull requests" : field == "work_items" ? "Work items" :
                Char.ToUpperInvariant(field[0]) + field.Substring(1);
        }
    }
}
