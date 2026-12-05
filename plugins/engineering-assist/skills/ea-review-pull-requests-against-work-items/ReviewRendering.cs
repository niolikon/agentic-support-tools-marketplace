using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace Codex.Review
{
    using Record = Dictionary<string, object>;
    using Sequence = List<object>;

    public static class Renderer
    {
        private const string Version = "1.0.0";
        private static readonly StringComparer Ord = StringComparer.Ordinal;
        private static readonly string[] Dimensions = { "requirements", "guidelines", "technical" };
        private static readonly string[] Phases = { "structure", "binding", "evidence", "citations",
            "semantics", "coverage", "output" };

        public static int Run(string input, string workspace, string assets, Stream output, TextWriter error)
        {
            return Execute(input, workspace, assets, output, error, DateTime.UtcNow, null);
        }

        // Fixed clocks and checkpoints are available only to the in-process test bank.
        internal static int Execute(string input, string workspace, string assets, Stream output,
            TextWriter error, DateTime utc, Action<string> checkpoint)
        {
            try
            {
                byte[] json = Read(input);
                Record view = Parse(json, assets);
                string digest = LocalFiles.Digest(json);
                string state = Get(view, "state");
                var html = new Html(2 * Json.ByteLimit - json.Length);
                Project(html, view, digest);
                if (String.IsNullOrEmpty(workspace))
                    html.WriteTo(output);
                else
                {
                    string path = Publisher.Save(workspace, Slug(view), utc, json, html, checkpoint);
                    byte[] receipt = Json.Write(new Record(Ord) {
                        { "path", path }, { "state", state }, { "renderer_version", Version },
                        { "review_sha256", digest }, { "report_sha256", html.Digest() }
                    });
                    output.Write(receipt, 0, receipt.Length);
                }
                output.Flush();
                return 0;
            }
            catch (Violation e) { error.WriteLine(e.Code + " Review rendering could not complete."); }
            catch (IOException) { error.WriteLine("RENDER_IO Review rendering could not complete."); }
            catch (UnauthorizedAccessException) { error.WriteLine("RENDER_IO Review rendering could not complete."); }
            catch (Win32Exception) { error.WriteLine("RENDER_IO Review rendering could not complete."); }
            catch (ArgumentException) { error.WriteLine("RENDER_PATH Review rendering could not complete."); }
            catch (Exception) { error.WriteLine("RENDER_FAILURE Review rendering could not complete."); }
            return 1;
        }

        private static byte[] Read(string path)
        {
            int remaining = Json.ByteLimit;
            return LocalFiles.Read(() => LocalFiles.ResolveAbsolute(path, false), true, ref remaining);
        }

        private static Record Parse(byte[] bytes, string assets)
        {
            Need(bytes.Length > 1 && bytes[0] == '{' && bytes[bytes.Length - 2] == '}' &&
                bytes[bytes.Length - 1] == '\n', "VIEW_FRAMING");
            Record view = Json.Parse(bytes);
            var shape = new Shape(Json.Parse(Read(Path.Combine(assets, "review.schema.json"))));
            bool full = shape.MatchesDefinition(view, "view");
            Need(full != shape.MatchesDefinition(view, "diagnostic"), "VIEW_SHAPE");
            Record validation = (Record)view["validation"];
            Need(Get(validation, "validator_version") == "1.0.0", "VIEW_VERSION");
            var checks = Rows(validation, "checks").ToArray();
            string state = Get(view, "state");
            Need(checks.Length > 0 &&
                (state == "rejected") == checks.Any(c => Get(c, "status") == "fail") &&
                (state != "incomplete" || checks.Any(c => Get(c, "status") == "blocked")), "VIEW_SHAPE");
            if (view.ContainsKey("input_digests"))
                Need(((Record)view["input_digests"]).Count > 0, "VIEW_SHAPE");
            int priorPhase = -1;
            string priorCode = "";
            string priorStatus = "";
            for (int i = 0; i < checks.Length; i++)
            {
                Record check = checks[i];
                int phase = Array.IndexOf(Phases, Get(check, "scope"));
                Need(phase >= 0 && Get(check, "id") ==
                    "check-" + (i + 1).ToString("D3", CultureInfo.InvariantCulture), "VIEW_ORDER");
                string code = Get(check, "code");
                string status = Get(check, "status");
                int codeOrder = Ord.Compare(priorCode, code);
                bool ordered = priorPhase < phase || (priorPhase == phase &&
                    (codeOrder < 0 || (codeOrder == 0 && Ord.Compare(priorStatus, status) <= 0)));
                var refs = Strings(check, "references");
                Need(ordered &&
                    refs.SequenceEqual(refs.Distinct(Ord).OrderBy(x => x, Ord)), "VIEW_ORDER");
                priorPhase = phase;
                priorCode = code;
                priorStatus = status;
            }
            if (full)
                ValidateProjection(view);
            CheckNul(view);
            return view;
        }

        private static void ValidateProjection(Record view)
        {
            var sources = Index(Rows(view, "sources"), "id");
            var citations = Index(Rows(view, "citations"), "id");
            var results = (Record)view["results"];
            var criteria = Index(Dimensions.SelectMany(d => Rows(results, d)), "id");
            var coverage = Index(Rows(results, "coverage"), "criterion_id");
            foreach (Record citation in citations.Values)
                Need(sources.ContainsKey(Get(citation, "source_id")) &&
                    (int)citation["start_byte"] >= 0 && (int)citation["end_byte"] > (int)citation["start_byte"] &&
                    (int)citation["end_line"] >= (int)citation["start_line"], "VIEW_REFERENCE");
            foreach (var entry in criteria)
            {
                var ids = Strings(entry.Value, "citation_ids");
                Need(ids.Distinct(Ord).Count() == ids.Length && ids.All(citations.ContainsKey) &&
                    coverage.ContainsKey(entry.Key), "VIEW_REFERENCE");
            }
            foreach (var row in coverage)
            {
                string link = Get(row.Value, "result_id");
                Need(link == null ? !criteria.ContainsKey(row.Key) :
                    link == row.Key && criteria.ContainsKey(link), "VIEW_REFERENCE");
            }
            foreach (Record limit in Rows(view, "limitations").Concat(sources.Values
                .Where(row => row.ContainsKey("limitations")).SelectMany(row => Rows(row, "limitations"))))
            {
                var ids = Strings(limit, "criterion_ids");
                Need(ids.Length == ids.Distinct(Ord).Count(), "VIEW_REFERENCE");
            }
        }

        private static Dictionary<string, Record> Index(IEnumerable<Record> rows, string key)
        {
            var index = new Dictionary<string, Record>(Ord);
            foreach (Record row in rows)
            {
                string id = Get(row, key);
                Need(!index.ContainsKey(id), "VIEW_DUPLICATE_ID");
                index.Add(id, row);
            }
            return index;
        }

        private static void CheckNul(object value)
        {
            if (value is string)
                Need(((string)value).IndexOf('\0') < 0, "VIEW_UNREPRESENTABLE_NUL");
            else if (value is Record)
                foreach (var entry in ((Record)value).Values)
                    CheckNul(entry);
            else if (value is Sequence)
                foreach (var entry in (Sequence)value)
                    CheckNul(entry);
        }

        private static string Slug(Record view)
        {
            if (!view.ContainsKey("scope"))
                return "diagnostic";
            var item = (Record)((Record)view["scope"])["work_item"];
            if (!Rows(view, "sources").Any(row => Get(row, "id") == Get(item, "source_id") &&
                Get(row, "kind") == "work_item" && Get(row, "sha256") == Get(item, "sha256")))
                return "diagnostic";
            string slug = Get(item, "id").ToLowerInvariant();
            Need(Regex.IsMatch(slug, @"\A[a-z0-9][a-z0-9._-]{0,63}\z", RegexOptions.CultureInvariant), "PUBLISH_PATH");
            Publisher.Component(slug);
            return slug;
        }

        private static void Project(Html html, Record view, string digest)
        {
            string state = Get(view, "state");
            string title = state == "complete" ? "Review completa" : state == "incomplete" ?
                "Review diagnostica \u2014 input incompleti" : "Review diagnostica \u2014 input rifiutati";
            html.Raw("<!doctype html>\n<html lang=\"it\"><head><meta charset=\"utf-8\"><title>");
            html.Text(title);
            html.Raw("</title><style>body{font:16px/1.5 system-ui,sans-serif;margin:2rem auto;max-width:72rem;padding:0 1rem;color:#172033;background:#fff}section{border-top:1px solid #cbd5e1;padding:.5rem 0}dt{font-weight:600}dd{margin:0 0 .5rem 1rem}span[data-path],a[data-path]{white-space:pre-wrap;overflow-wrap:anywhere}article{border-left:3px solid #cbd5e1;padding:0 1rem;margin:1rem 0}a{color:#163d8a}.notice{border-left:4px solid #92400e;background:#fff7e6;padding:1rem}</style></head><body><main>\n<h1>");
            html.Text(title);
            html.Raw("</h1>\n");
            if (state == "incomplete" && view.ContainsKey("scope"))
                html.Raw("<p class=\"notice\">Fornire gli input mancanti indicati in Limiti e Controlli e acquisire una nuova vista. Le dichiarazioni attribuite e le righe unverified restano visibili.</p>\n");

            var metadata = new Record(Ord) { { "schema_version", view["schema_version"] },
                { "renderer_version", Version }, { "review_sha256", digest }, { "state", state } };
            if (view.ContainsKey("review_id"))
                metadata.Add("review_id", view["review_id"]);
            html.ObjectSection("metadata", "Dati della coppia", metadata, "");
            if (view.ContainsKey("input_digests"))
                html.ObjectSection("input-digests", "Digest degli ingressi", view["input_digests"], "/input_digests");
            if (view.ContainsKey("scope"))
            {
                html.ObjectSection("scope", "Scope", view["scope"], "/scope");
                html.ObjectSection("provenance", "Provenienza attribuita al produttore", view["provenance"], "/provenance");
                html.Collection("sources", "Fonti verificate", Rows(view, "sources"), "id", "source", "/sources");
                Record results = (Record)view["results"];
                string[] labels = { "Requisiti", "Guideline", "Tecnica" };
                for (int i = 0; i < Dimensions.Length; i++)
                {
                    string name = Dimensions[i];
                    html.Collection(name, labels[i], Rows(results, name), "id", "result", "/results/" + name);
                }
                html.Collection("coverage", "Collegamenti di copertura e lacune", Rows(results, "coverage"),
                    "criterion_id", "coverage", "/results/coverage");
                html.ObjectSection("limitations", "Limiti", view["limitations"], "/limitations");
                var sourceIndex = Index(Rows(view, "sources"), "id");
                var citationRows = Rows(view, "citations").Select(citation => new Record(citation, Ord) {
                    { "source_revision", sourceIndex[Get(citation, "source_id")]["revision"] }
                });
                html.Collection("citations", "Citazioni verificate", citationRows, "id", "citation", "/citations");
            }

            Record validation = (Record)view["validation"];
            html.Section("validation", "Controlli del validatore");
            html.Raw("<dl>\n");
            html.Field("validator_version", "/validation/validator_version", validation["validator_version"]);
            html.Raw("</dl>\n");
            html.Articles(Rows(validation, "checks"), "id", "check", "/validation/checks");
            html.Raw("</section>\n</main></body></html>\n");
        }

        internal static void Need(bool valid, string code)
        {
            if (!valid)
                throw new Violation(code);
        }

        internal static string Get(Record row, string key) { return (string)row[key]; }
        private static IEnumerable<Record> Rows(Record row, string key) { return ((Sequence)row[key]).Cast<Record>(); }
        internal static string[] Strings(Record row, string key) { return ((Sequence)row[key]).Cast<string>().ToArray(); }
    }

    internal sealed class Html
    {
        private static readonly StringComparer Ord = StringComparer.Ordinal;
        private readonly byte[] bytes;
        private int length;

        internal Html(int budget) { bytes = new byte[budget]; }

        internal void Raw(string markup)
        {
            int size = Json.Utf8.GetByteCount(markup);
            Renderer.Need(size <= bytes.Length - length, "PAIR_LIMIT");
            length += Json.Utf8.GetBytes(markup, 0, markup.Length, bytes, length);
        }

        internal void Text(string text)
        {
            var escaped = new StringBuilder(text.Length);
            foreach (char ch in text)
            {
                switch (ch)
                {
                    case '&': escaped.Append("&amp;"); break;
                    case '<': escaped.Append("&lt;"); break;
                    case '>': escaped.Append("&gt;"); break;
                    case '"': escaped.Append("&quot;"); break;
                    case '\'': escaped.Append("&#39;"); break;
                    case '\r': escaped.Append("&#13;"); break;
                    default: escaped.Append(ch); break;
                }
            }
            Raw(escaped.ToString());
        }

        internal void Section(string id, string label)
        {
            Raw("<section id=\"section-"); Text(id); Raw("\"><h2>"); Text(label); Raw("</h2>\n");
        }

        internal void ObjectSection(string id, string label, object value, string path)
        {
            Section(id, label);
            if (value is Record)
            {
                Raw("<dl>\n"); Fields((Record)value, path); Raw("</dl>\n");
            }
            else
                Items((Sequence)value, path);
            Raw("</section>\n");
        }

        internal void Collection(string id, string label, IEnumerable<Record> rows, string key,
            string prefix, string path)
        {
            Section(id, label);
            Articles(rows, key, prefix, path);
            Raw("</section>\n");
        }

        internal void Articles(IEnumerable<Record> rows, string key, string prefix, string path)
        {
            foreach (var row in rows.OrderBy(r => Renderer.Get(r, key), Ord))
            {
                string id = Renderer.Get(row, key);
                Raw("<article id=\""); Text(prefix + "-" + id); Raw("\" data-row=\""); Text(id);
                Raw("\"><h3>"); Text(id); Raw("</h3><dl>\n");
                Fields(row, path + "/" + id);
                Raw("</dl></article>\n");
            }
        }

        private void Fields(Record row, string path)
        {
            foreach (string key in row.Keys.OrderBy(k => k, Ord))
                Field(key, path + "/" + key, row[key]);
        }

        internal void Field(string label, string path, object value)
        {
            Raw("<dt>"); Text(label); Raw("</dt><dd>");
            if (value is Record)
            {
                Raw("<dl>"); Fields((Record)value, path); Raw("</dl>");
            }
            else if (value is Sequence)
                Items((Sequence)value, path);
            else
            {
                string anchor = null;
                if (path.StartsWith("/citations/", StringComparison.Ordinal) && label == "source_id")
                    anchor = "source";
                if (label == "result_id" && value != null)
                    anchor = "result";
                Leaf(path, value, anchor);
            }
            Raw("</dd>\n");
        }

        private void Items(Sequence list, string path)
        {
            Raw("<ol data-path=\""); Text(path); Raw("\">\n");
            IEnumerable<object> sorted;
            if (list.All(value => value is string))
                sorted = list.Cast<string>().OrderBy(value => value, Ord);
            else
                sorted = list.Cast<Record>().OrderBy(row => Renderer.Get(row, "code"), Ord)
                    .ThenBy(row => Renderer.Get(row, "reference"), Ord)
                    .ThenBy(row => Renderer.Get(row, "reason"), Ord)
                    .ThenBy(row => String.Join(",", Renderer.Strings(row, "criterion_ids").OrderBy(id => id, Ord)), Ord);

            int index = 0;
            foreach (object item in sorted)
            {
                string position = path + "/" + (index++).ToString(CultureInfo.InvariantCulture);
                Raw("<li>");
                if (item is Record)
                {
                    Raw("<dl>"); Fields((Record)item, position); Raw("</dl>");
                }
                else
                    Leaf(position, item, path.EndsWith("/citation_ids", StringComparison.Ordinal) ? "citation" : null);
                Raw("</li>\n");
            }
            Raw("</ol>\n");
        }

        private void Leaf(string path, object value, string anchor)
        {
            string text = value == null ? "null" : Convert.ToString(value, CultureInfo.InvariantCulture);
            if (anchor != null)
            {
                Raw("<a href=\"#"); Text(anchor + "-" + text); Raw("\"");
            }
            else
                Raw("<span");
            Raw(" data-path=\""); Text(path); Raw("\"");
            if (value == null)
                Raw(" data-null=\"true\"");
            Raw(">"); Text(text); Raw(anchor == null ? "</span>" : "</a>");
        }

        internal void WriteTo(Stream output) { output.Write(bytes, 0, length); }
        internal void Verify(string path) { Publisher.VerifyBytes(path, bytes, length); }
        internal string Digest()
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(bytes, 0, length)).Replace("-", "").ToLowerInvariant();
        }
    }

    internal static class Publisher
    {
        private const int Exists = 183;
        private const int FileExists = 80;
        private const int Eof = 38;
        private static readonly Regex Device = new Regex(
            @"\A(?:CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[1-9\u00b9\u00b2\u00b3])\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal static void Component(string name)
        {
            Renderer.Need(name.Length > 0 && !name.EndsWith(".", StringComparison.Ordinal) &&
                !name.EndsWith(" ", StringComparison.Ordinal) &&
                name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
                !Device.IsMatch(name.Split('.')[0].TrimEnd(' ')), "PUBLISH_PATH");
        }

        internal static string Save(string root, string slug, DateTime utc, byte[] json, Html html,
            Action<string> checkpoint)
        {
            Renderer.Need(Regex.IsMatch(root, @"\A[A-Z]:\\[^\\/]+(?:\\[^\\/]+)*\z", RegexOptions.CultureInvariant)
                && new DriveInfo(root.Substring(0, 3)).DriveType == DriveType.Fixed, "PUBLISH_PATH");
            string[] components = root.Substring(3).Split('\\');
            foreach (string component in components)
                Component(component);

            string name = slug + "--" + utc.ToUniversalTime().ToString("yyyyMMdd'T'HHmmssfffffff'Z'",
                CultureInfo.InvariantCulture);
            var handles = new List<SafeFileHandle>();
            try
            {
                string current = root.Substring(0, 3);
                handles.Add(Hold(current));
                foreach (string component in components)
                {
                    current = Path.Combine(current, component);
                    handles.Add(Hold(current));
                }

                string sessions = Ensure(root, "session_data", handles);
                string reviews = Ensure(sessions, "reviews", handles);
                string final = Path.Combine(reviews, name);
                Vacant(reviews, name);
                string stage = Path.Combine(reviews, ".stage-" + Guid.NewGuid().ToString("N"));
                Create(stage, false);
                using (SafeFileHandle stageHandle = Hold(stage, true))
                {
                    string jsonPath = Path.Combine(stage, "review.json");
                    Write(jsonPath, stream =>
                    {
                        Point(checkpoint, "write-json");
                        stream.Write(json, 0, json.Length);
                    });
                    string htmlPath = Path.Combine(stage, "report.html");
                    Write(htmlPath, stream =>
                    {
                        Point(checkpoint, "write-html");
                        html.WriteTo(stream);
                    });
                    Point(checkpoint, "verify-staging");
                    string[] names = Directory.EnumerateFileSystemEntries(stage).Select(Path.GetFileName).Take(3)
                        .OrderBy(file => file, StringComparer.Ordinal).ToArray();
                    Renderer.Need(names.SequenceEqual(new[] { "report.html", "review.json" }), "PUBLISH_VERIFY");
                    VerifyBytes(jsonPath, json, json.Length);
                    html.Verify(htmlPath);
                    Point(checkpoint, "before-rename");
                    Resolve(stage, true);
                    Streams(stage);
                    Vacant(reviews, name);
                    Point(checkpoint, "rename-boundary");
                    Rename(stageHandle, reviews, name, final);
                }
                Point(checkpoint, "after-rename");
                return final;
            }
            finally
            {
                for (int i = handles.Count - 1; i >= 0; i--)
                    handles[i].Dispose();
            }
        }

        private static void Point(Action<string> checkpoint, string step)
        {
            if (checkpoint != null)
                checkpoint(step);
        }

        private static void Write(string path, Action<Stream> write)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(true);
            }
        }

        internal static void VerifyBytes(string path, byte[] expected, int length)
        {
            Resolve(path, false);
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                VerifyHandle(stream.SafeFileHandle, path, false);
                Streams(path);
                Renderer.Need(stream.Length == length, "PUBLISH_VERIFY");
                var block = new byte[16384];
                int offset = 0;
                while (offset < length)
                {
                    int count = stream.Read(block, 0, Math.Min(block.Length, length - offset));
                    Renderer.Need(count > 0, "PUBLISH_VERIFY");
                    for (int i = 0; i < count; i++)
                        if (block[i] != expected[offset + i])
                            throw new Violation("PUBLISH_VERIFY");
                    offset += count;
                }
            }
        }

        private static void Resolve(string path, bool directory)
        {
            try { LocalFiles.ResolveAbsolute(path, directory); }
            catch (Violation) { throw new Violation("PUBLISH_PATH"); }
            catch (FileNotFoundException) { throw new Violation("PUBLISH_PATH"); }
            catch (DirectoryNotFoundException) { throw new Violation("PUBLISH_PATH"); }
        }

        private static SafeFileHandle Hold(string path, bool rename = false)
        {
            Resolve(path, true);
            CheckFoldedName(path);
            // READ_ATTRIBUTES and optional DELETE, share read/write only, OPEN_EXISTING.
            // BACKUP_SEMANTICS | OPEN_REPARSE_POINT allow opening directories as objects.
            uint access = rename ? 0x10080u : 0x80u;
            SafeFileHandle handle = CreateFile(path, access, 3, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero);
            if (handle.IsInvalid)
            {
                int code = Marshal.GetLastWin32Error();
                handle.Dispose();
                throw new Win32Exception(code);
            }
            try
            {
                VerifyHandle(handle, path, true);
                Streams(path);
                return handle;
            }
            catch
            {
                handle.Dispose();
                throw;
            }
        }

        private static void CheckFoldedName(string path)
        {
            string parent = Path.GetDirectoryName(path);
            if (parent == null)
                return;
            string name = Path.GetFileName(path);
            string[] matches = Directory.EnumerateFileSystemEntries(parent).Select(Path.GetFileName)
                .Where(entry => String.Equals(entry, name, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
            Renderer.Need(matches.Length == 1 && matches[0] == name, "PUBLISH_PATH");
        }

        private static void Rename(SafeFileHandle stage, string parent, string name, string final)
        {
            byte[] target = Encoding.Unicode.GetBytes(final);
            int rootOffset = IntPtr.Size;
            int lengthOffset = 2 * IntPtr.Size;
            int nameOffset = lengthOffset + sizeof(int);
            int size = nameOffset + target.Length + sizeof(char);
            IntPtr info = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.WriteInt32(info, 0, 0); // ReplaceIfExists is false.
                Marshal.WriteIntPtr(info, rootOffset, IntPtr.Zero);
                Marshal.WriteInt32(info, lengthOffset, target.Length);
                Marshal.Copy(target, 0, IntPtr.Add(info, nameOffset), target.Length);
                Marshal.WriteInt16(info, nameOffset + target.Length, 0);
                const int fileRenameInfo = 3;
                if (SetFileInformationByHandle(stage, fileRenameInfo, info, (uint)size))
                    return;
                int error = Marshal.GetLastWin32Error();
                if (error == Exists || error == FileExists || Occupied(parent, name))
                    throw new Violation("PUBLISH_COLLISION");
                throw new Win32Exception(error);
            }
            finally { Marshal.FreeHGlobal(info); }
        }

        private static void VerifyHandle(SafeFileHandle handle, string path, bool directory)
        {
            FileInformation info;
            if (!GetFileInformationByHandle(handle, out info))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            var actual = new StringBuilder(32768);
            uint count = GetFinalPathNameByHandle(handle, actual, (uint)actual.Capacity, 0);
            Renderer.Need(count > 0 && count < actual.Capacity &&
                String.Equals(actual.ToString(), @"\\?\" + path, StringComparison.Ordinal) &&
                (info.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Device)) == 0 &&
                directory == ((info.Attributes & FileAttributes.Directory) != 0) &&
                (directory || info.Links == 1), "PUBLISH_PATH");
        }

        private static void Create(string path, bool shared)
        {
            if (!CreateDirectory(path, IntPtr.Zero))
            {
                int code = Marshal.GetLastWin32Error();
                if (code == Exists || code == FileExists)
                {
                    if (shared)
                        return;
                    throw new Violation("PUBLISH_STAGING_COLLISION");
                }
                throw new Win32Exception(code);
            }
        }

        private static string Ensure(string parent, string component, List<SafeFileHandle> handles)
        {
            string path = Path.Combine(parent, component);
            if (!Occupied(parent, component))
                Create(path, true);
            handles.Add(Hold(path));
            return path;
        }

        private static void Vacant(string parent, string name)
        {
            Renderer.Need(!Occupied(parent, name), "PUBLISH_COLLISION");
        }

        private static bool Occupied(string parent, string name)
        {
            // Enumerate folded aliases even on a case-sensitive directory.
            foreach (string path in Directory.EnumerateFileSystemEntries(parent))
                if (String.Equals(Path.GetFileName(path), name, StringComparison.OrdinalIgnoreCase))
                    return true;
            if (GetFileAttributes(Path.Combine(parent, name)) != 0xffffffff)
                return true;
            int code = Marshal.GetLastWin32Error();
            if (code != 2 && code != 3)
                throw new Win32Exception(code);
            return false;
        }

        private static void Streams(string path)
        {
            StreamData stream;
            IntPtr search = FindFirstStream(path, 0, out stream, 0);
            if (search == new IntPtr(-1))
            {
                int code = Marshal.GetLastWin32Error();
                if (code == Eof)
                    return;
                throw new Win32Exception(code);
            }

            try
            {
                do
                    Renderer.Need(stream.Name == "::$DATA", "PUBLISH_PATH");
                while (FindNextStream(search, out stream));
                int status = Marshal.GetLastWin32Error();
                if (status != Eof)
                    throw new Win32Exception(status);
            }
            finally { FindClose(search); }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FileInformation
        {
            public FileAttributes Attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME Created, Accessed, Modified;
            public uint Volume, SizeHigh, SizeLow, Links, IdHigh, IdLow;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct StreamData
        {
            public long Length;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 296)]
            public string Name;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
            uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateDirectory(string path, IntPtr attributes);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint GetFileAttributes(string path);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int kind, IntPtr info, uint size);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation info);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder path, uint length, uint flags);
        [DllImport("kernel32.dll", EntryPoint = "FindFirstStreamW", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr FindFirstStream(string path, int level, out StreamData stream, uint flags);
        [DllImport("kernel32.dll", EntryPoint = "FindNextStreamW", ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool FindNextStream(IntPtr search, out StreamData stream);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FindClose(IntPtr search);
    }
}
