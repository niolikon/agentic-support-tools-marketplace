using System;
using System.Collections.Generic;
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

    internal sealed class Violation : Exception
    {
        internal readonly string Code;

        internal Violation(string code)
        {
            Code = code;
        }
    }

    internal sealed class Json
    {
        internal const int ByteLimit = 1024 * 1024;
        private const int StringLimit = 16384;
        private const int CollectionLimit = 256;
        private const int ValueLimit = 32768;
        private const int DepthLimit = 32;
        internal static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        private readonly string input;
        private int position;
        private int values;

        private Json(string input)
        {
            this.input = input;
        }

        internal static Record Parse(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf)
                throw new Violation("JSON_ENCODING");
            string text;
            try { text = Utf8.GetString(bytes); }
            catch (DecoderFallbackException) { throw new Violation("JSON_ENCODING"); }

            var parser = new Json(text);
            parser.Space();
            var record = parser.Value(1) as Record;
            parser.Space();
            if (parser.position != text.Length)
                throw new Violation("JSON_SYNTAX");
            if (record == null)
                throw new Violation("SCHEMA_INVALID");
            return record;
        }

        private char Peek { get { return position < input.Length ? input[position] : '\0'; } }

        private bool Take(char expected)
        {
            if (Peek != expected)
                return false;
            position++;
            return true;
        }

        private void Require(char expected)
        {
            if (!Take(expected))
                throw new Violation("JSON_SYNTAX");
        }

        private void Space()
        {
            while (Peek == ' ' || Peek == '\n' || Peek == '\r' || Peek == '\t')
                position++;
        }

        private object Value(int depth)
        {
            if (depth > DepthLimit || ++values > ValueLimit)
                throw new Violation("LIMIT_EXCEEDED");
            switch (Peek)
            {
                case '{': return Object(depth);
                case '[': return Array(depth);
                case '"': return String();
                case 't': Literal("true"); return true;
                case 'f': Literal("false"); return false;
                case 'n': Literal("null"); return null;
                default: return Integer();
            }
        }

        private Record Object(int depth)
        {
            var record = new Record(StringComparer.Ordinal);
            Require('{');
            Space();
            if (Take('}'))
                return record;
            do
            {
                Space();
                string key = String();
                if (record.ContainsKey(key))
                    throw new Violation("JSON_DUPLICATE_KEY");
                if (record.Count == CollectionLimit)
                    throw new Violation("LIMIT_EXCEEDED");
                Space();
                Require(':');
                Space();
                record.Add(key, Value(depth + 1));
                Space();
            } while (Take(','));
            Require('}');
            return record;
        }

        private Sequence Array(int depth)
        {
            var items = new Sequence();
            Require('[');
            Space();
            if (Take(']'))
                return items;
            do
            {
                if (items.Count == CollectionLimit)
                    throw new Violation("LIMIT_EXCEEDED");
                Space();
                items.Add(Value(depth + 1));
                Space();
            } while (Take(','));
            Require(']');
            return items;
        }

        private string String()
        {
            Require('"');
            var value = new StringBuilder();
            while (!Take('"'))
            {
                if (position >= input.Length || Peek < ' ')
                    throw new Violation("JSON_SYNTAX");
                char ch = input[position++];
                if (ch == '\\')
                    ch = Escape();
                value.Append(ch);
                if (value.Length > StringLimit)
                    throw new Violation("LIMIT_EXCEEDED");
            }

            string decoded = value.ToString();
            try
            {
                if (Utf8.GetByteCount(decoded) > StringLimit)
                    throw new Violation("LIMIT_EXCEEDED");
            }
            catch (EncoderFallbackException) { throw new Violation("JSON_ENCODING"); }
            return decoded;
        }

        private char Escape()
        {
            char escape = Peek;
            position++;
            switch (escape)
            {
                case '"': case '\\': case '/': return escape;
                case 'b': return '\b';
                case 'f': return '\f';
                case 'n': return '\n';
                case 'r': return '\r';
                case 't': return '\t';
                case 'u':
                    int value = 0;
                    for (int index = 0; index < 4; index++)
                    {
                        char digit = Peek;
                        int number = Digit(digit) ? digit - '0'
                            : digit >= 'a' && digit <= 'f' ? digit - 'a' + 10
                            : digit >= 'A' && digit <= 'F' ? digit - 'A' + 10 : -1;
                        if (number < 0)
                            throw new Violation("JSON_SYNTAX");
                        position++;
                        value = value * 16 + number;
                    }
                    return (char)value;
                default: throw new Violation("JSON_SYNTAX");
            }
        }

        private static bool Digit(char digit)
        {
            return digit >= '0' && digit <= '9';
        }

        private void Digits()
        {
            if (!Digit(Peek))
                throw new Violation("JSON_SYNTAX");
            while (Digit(Peek))
                position++;
        }

        private int Integer()
        {
            int start = position;
            Take('-');
            if (Take('0'))
            {
                if (Digit(Peek))
                    throw new Violation("JSON_SYNTAX");
            }
            else
                Digits();

            bool isInteger = true;
            if (Take('.'))
            {
                isInteger = false;
                Digits();
            }
            if (Take('e') || Take('E'))
            {
                isInteger = false;
                if (!Take('+'))
                    Take('-');
                Digits();
            }
            if (!isInteger)
                throw new Violation("JSON_SYNTAX");

            int value;
            if (position - start > 11 || !int.TryParse(input.Substring(start, position - start),
                NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value))
                throw new Violation("LIMIT_EXCEEDED");
            return value;
        }

        private void Literal(string literal)
        {
            foreach (char ch in literal)
                Require(ch);
        }

        internal static byte[] Write(Record record)
        {
            var output = new StringBuilder();
            WriteValue(output, record);
            output.Append('\n');
            string text = output.ToString();
            if (Utf8.GetByteCount(text) > ByteLimit)
                throw new Violation("LIMIT_EXCEEDED");
            byte[] bytes = Utf8.GetBytes(text);
            Parse(bytes); // Also apply the collection, depth and value bounds to a computed view.
            return bytes;
        }

        private static void WriteValue(StringBuilder output, object value)
        {
            var record = value as Record;
            var sequence = value as Sequence;
            if (record != null)
            {
                output.Append('{');
                bool first = true;
                foreach (string key in record.Keys.OrderBy(key => key, StringComparer.Ordinal))
                {
                    if (!first)
                        output.Append(',');
                    first = false;
                    WriteString(output, key);
                    output.Append(':');
                    WriteValue(output, record[key]);
                }
                output.Append('}');
            }
            else if (sequence != null)
            {
                output.Append('[');
                for (int index = 0; index < sequence.Count; index++)
                {
                    if (index > 0)
                        output.Append(',');
                    WriteValue(output, sequence[index]);
                }
                output.Append(']');
            }
            else if (value is string)
                WriteString(output, (string)value);
            else if (value == null)
                output.Append("null");
            else if (value is int)
                output.Append(((int)value).ToString(CultureInfo.InvariantCulture));
            else
                throw new InvalidOperationException("Unexpected view value type.");
            if (output.Length > ByteLimit)
                throw new Violation("LIMIT_EXCEEDED");
        }

        private static void WriteString(StringBuilder output, string value)
        {
            output.Append('"');
            foreach (char ch in value)
            {
                if (ch == '"' || ch == '\\')
                    output.Append('\\').Append(ch);
                else if (ch < ' ')
                    output.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                else
                    output.Append(ch);
            }
            output.Append('"');
        }
    }

    // The distributed schemas are trusted assets. This is their closed local subset,
    // applied to shape only. Parsing limits and cross-record checks belong elsewhere.
    internal sealed class Shape
    {
        private readonly Record definitions;
        private readonly Dictionary<string, Regex> patterns = new Dictionary<string, Regex>(StringComparer.Ordinal);

        internal Shape(Record schema)
        {
            definitions = (Record)schema["$defs"];
        }

        internal bool Matches(object value, Record schema)
        {
            object rule;
            if (schema.TryGetValue("$ref", out rule))
            {
                string reference = (string)rule;
                if (!reference.StartsWith("#/$defs/", StringComparison.Ordinal))
                    throw new InvalidOperationException("Nonlocal schema reference.");
                return Matches(value, (Record)definitions[reference.Substring(8)]);
            }
            if (schema.TryGetValue("oneOf", out rule))
                return ((Sequence)rule).Cast<Record>().Count(item => Matches(value, item)) == 1;
            if (schema.TryGetValue("enum", out rule))
                return ((Sequence)rule).Any(item => object.Equals(item, value));

            switch ((string)schema["type"])
            {
                case "null": return value == null;
                case "string":
                    if (!(value is string))
                        return false;
                    if (!schema.TryGetValue("pattern", out rule))
                        return true;
                    string pattern = (string)rule;
                    Regex regex;
                    if (!patterns.TryGetValue(pattern, out regex))
                    {
                        // Treat the end anchor as absolute, including when a value ends in LF.
                        if (pattern.EndsWith("$", StringComparison.Ordinal))
                            pattern = pattern.Substring(0, pattern.Length - 1) + "\\z";
                        regex = new Regex(pattern, RegexOptions.CultureInvariant);
                        patterns.Add((string)rule, regex);
                    }
                    return regex.IsMatch((string)value);
                case "integer":
                    return value is int && (!schema.TryGetValue("minimum", out rule) || (int)value >= (int)rule);
                case "array":
                    var items = value as Sequence;
                    return items != null && items.All(item => Matches(item, (Record)schema["items"]));
                case "object":
                    var record = value as Record;
                    var properties = (Record)schema["properties"];
                    return record != null && ((Sequence)schema["required"]).Cast<string>().All(record.ContainsKey)
                        && record.All(entry => properties.ContainsKey(entry.Key) &&
                            Matches(entry.Value, (Record)properties[entry.Key]));
                default: throw new InvalidOperationException("Unexpected schema type.");
            }
        }

        internal bool MatchesDefinition(object value, string name)
        {
            return Matches(value, (Record)definitions[name]);
        }
    }

    internal static class LocalFiles
    {
        internal const int TotalSourceLimit = 8 * Json.ByteLimit;
        private static readonly Regex DrivePath = new Regex(@"\A[A-Za-z]:\\", RegexOptions.CultureInvariant);
        private static readonly Regex DrivePrefix = new Regex(@"\A[A-Za-z]:", RegexOptions.CultureInvariant);
        private static readonly Regex Device = new Regex(
            @"\A(?:CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|(?:COM|LPT)[1-9\u00b9\u00b2\u00b3])\z",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        [StructLayout(LayoutKind.Sequential)]
        private struct FileInformation
        {
            public FileAttributes Attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME Created;
            public System.Runtime.InteropServices.ComTypes.FILETIME Accessed;
            public System.Runtime.InteropServices.ComTypes.FILETIME Modified;
            public uint Volume;
            public uint SizeHigh;
            public uint SizeLow;
            public uint Links;
            public uint IdHigh;
            public uint IdLow;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation info);

        [DllImport("kernel32.dll")]
        private static extern uint GetFileType(SafeFileHandle handle);

        internal static string[] RelativeParts(string name)
        {
            if (name.StartsWith("/", StringComparison.Ordinal) ||
                name.StartsWith("\\", StringComparison.Ordinal) || DrivePrefix.IsMatch(name))
                throw new Violation("SOURCE_PATH_ABSOLUTE");
            string[] parts = name.Replace('\\', '/').Split('/');
            foreach (string part in parts)
                CheckName(part);
            if (name.IndexOf('\\') >= 0)
                throw new Violation("SOURCE_PATH_ALIAS");
            return parts;
        }

        private static void CheckName(string part)
        {
            if (part == "..")
                throw new Violation("SOURCE_PATH_TRAVERSAL");
            if (part.IndexOf(':') >= 0)
                throw new Violation("SOURCE_PATH_ADS");
            if (part.Length == 0 || part.EndsWith(".", StringComparison.Ordinal) ||
                part.EndsWith(" ", StringComparison.Ordinal) || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new Violation("SOURCE_PATH_ALIAS");
            if (Device.IsMatch(part.Split('.')[0].TrimEnd(' ')))
                throw new Violation("SOURCE_PATH_RESERVED");
        }

        internal static string ResolveAbsolute(string path, bool directory)
        {
            path = path.Replace('/', '\\');
            if (!DrivePath.IsMatch(path))
                throw new Violation("SOURCE_PATH_ABSOLUTE");
            if (!char.IsUpper(path[0]))
                throw new Violation("SOURCE_PATH_ALIAS");

            string driveRoot = path.Substring(0, 3);
            string suffix = path.Substring(3);
            string[] parts = suffix.Length == 0 ? new string[0] : suffix.Split('\\');
            foreach (string part in parts)
                CheckName(part);
            DriveType type = new DriveInfo(driveRoot).DriveType;
            if (type == DriveType.NoRootDirectory)
                throw new DirectoryNotFoundException();
            if (type != DriveType.Fixed && type != DriveType.Removable && type != DriveType.Ram &&
                type != DriveType.CDRom)
                throw new UnauthorizedAccessException();
            CheckAttributes(File.GetAttributes(driveRoot), true);
            return ResolveParts(driveRoot, parts, directory);
        }

        private static void CheckAttributes(FileAttributes attributes, bool directory)
        {
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new Violation("SOURCE_REPARSE_POINT");
            if ((attributes & FileAttributes.Device) != 0 || directory != attributes.HasFlag(FileAttributes.Directory))
                throw new Violation("SOURCE_PATH_ALIAS");
        }

        private static string ResolveParts(string parent, string[] parts, bool directory)
        {
            for (int index = 0; index < parts.Length; index++)
            {
                string part = parts[index];
                string requested = Path.Combine(parent, part);
                string matching = null;
                foreach (string entry in Directory.EnumerateFileSystemEntries(parent, part))
                {
                    if (matching != null || !String.Equals(Path.GetFileName(entry), part, StringComparison.Ordinal))
                        throw new Violation("SOURCE_PATH_ALIAS");
                    matching = entry;
                }
                if (matching == null)
                {
                    // Some file systems omit an existing short-name alias from enumeration.
                    File.GetAttributes(requested);
                    throw new Violation("SOURCE_PATH_ALIAS");
                }
                CheckAttributes(File.GetAttributes(matching), index < parts.Length - 1 || directory);
                parent = matching;
            }
            return parent;
        }

        internal static string ResolveSource(string root, string[] parts)
        {
            return ResolveParts(ResolveAbsolute(root, true), parts, false);
        }

        private static FileInformation Describe(FileStream stream, bool source)
        {
            FileInformation info;
            if (!GetFileInformationByHandle(stream.SafeFileHandle, out info))
                throw new IOException("The file handle could not be inspected.");
            CheckAttributes(info.Attributes, false);
            if (GetFileType(stream.SafeFileHandle) != 1 || (source && info.Links != 1))
                throw new Violation("SOURCE_PATH_ALIAS");
            return info;
        }

        private static bool Unchanged(FileInformation before, FileInformation after)
        {
            return before.Volume == after.Volume && before.IdHigh == after.IdHigh && before.IdLow == after.IdLow
                && before.Attributes == after.Attributes && before.Links == after.Links
                && before.SizeHigh == after.SizeHigh && before.SizeLow == after.SizeLow
                && before.Modified.dwHighDateTime == after.Modified.dwHighDateTime
                && before.Modified.dwLowDateTime == after.Modified.dwLowDateTime
                && before.Created.dwHighDateTime == after.Created.dwHighDateTime
                && before.Created.dwLowDateTime == after.Created.dwLowDateTime;
        }

        internal static byte[] Read(Func<string> resolve, bool source, ref int remaining)
        {
            string path = resolve();
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
            {
                FileInformation before = Describe(stream, source);
                if (before.SizeHigh != 0 || before.SizeLow > Math.Min(Json.ByteLimit, remaining))
                    throw new Violation("LIMIT_EXCEEDED");

                var bytes = new byte[(int)before.SizeLow];
                int offset = 0;
                while (offset < bytes.Length)
                {
                    int count = stream.Read(bytes, offset, Math.Min(bytes.Length - offset, 65536));
                    if (count == 0)
                        throw new Violation(source ? "SOURCE_CHANGED" : "INPUT_CHANGED");
                    offset += count;
                    remaining -= count;
                }

                if (!Unchanged(before, Describe(stream, source)))
                    throw new Violation(source ? "SOURCE_CHANGED" : "INPUT_CHANGED");
                try
                {
                    // Revalidate path spelling and attributes and compare the reopened file identity.
                    using (var current = new FileStream(resolve(), FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                        if (!Unchanged(before, Describe(current, source)))
                            throw new Violation(source ? "SOURCE_CHANGED" : "INPUT_CHANGED");
                }
                catch (FileNotFoundException) { throw new Violation(source ? "SOURCE_CHANGED" : "INPUT_CHANGED"); }
                catch (DirectoryNotFoundException) { throw new Violation(source ? "SOURCE_CHANGED" : "INPUT_CHANGED"); }
                return bytes;
            }
        }

        internal static string Digest(byte[] input)
        {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
        }
    }

    public sealed class Validator
    {
        private const string Version = "1.0.0";
        private static readonly string[] Dimensions = { "requirements", "guidelines", "technical" };
        private static readonly Dictionary<string, string> RoleKinds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "item", "work_item" }, { "guide", "guideline" }, { "base", "base_file" },
            { "head", "head_file" }, { "tests", "test_evidence" }
        };

        private enum Phase { Structure, Binding, Evidence, Citations, Semantics, Coverage, Output }

        private sealed class Check
        {
            internal Phase Phase;
            internal string Status;
            internal string Code;
            internal readonly SortedSet<string> References = new SortedSet<string>(StringComparer.Ordinal);
        }

        private sealed class Line
        {
            internal int Start;
            internal int End;
            internal string Value;
        }

        private sealed class Evidence
        {
            internal readonly byte[] Bytes;
            private readonly Dictionary<string, Line> lines = new Dictionary<string, Line>(StringComparer.Ordinal);

            internal Evidence(byte[] bytes)
            {
                Bytes = bytes;
            }

            // LF determines line boundaries. Exclude CR from a CRLF line's payload,
            // without modifying the buffer used for hashes, offsets and quotations.
            internal Line Find(string prefix, bool wholeLine)
            {
                string key = (wholeLine ? "=" : "^") + prefix;
                Line result;
                if (lines.TryGetValue(key, out result))
                    return result;

                byte[] needle = Json.Utf8.GetBytes(prefix);
                for (int start = 0; start < Bytes.Length;)
                {
                    int lf = System.Array.IndexOf(Bytes, (byte)'\n', start);
                    int end = lf < 0 ? Bytes.Length : lf;
                    if (lf > start && Bytes[lf - 1] == '\r')
                        end--;
                    if (end - start >= needle.Length && (!wholeLine || end - start == needle.Length)
                        && PrefixAt(needle, start))
                    {
                        if (result != null)
                        {
                            result = null; // Ambiguous input cannot establish a rule value.
                            break;
                        }
                        int valueStart = start + needle.Length;
                        result = new Line { Start = start, End = end,
                            Value = Json.Utf8.GetString(Bytes, valueStart, end - valueStart) };
                    }
                    start = lf < 0 ? Bytes.Length : lf + 1;
                }
                lines.Add(key, result);
                return result;
            }

            private bool PrefixAt(byte[] needle, int start)
            {
                for (int index = 0; index < needle.Length; index++)
                    if (Bytes[start + index] != needle[index])
                        return false;
                return true;
            }

            internal bool Boundary(int index)
            {
                return index == Bytes.Length || (Bytes[index] & 0xc0) != 0x80;
            }

            internal int LineAt(int offset)
            {
                int line = 1;
                for (int i = 0; i < offset; i++)
                    if (Bytes[i] == '\n')
                        line++;
                return line;
            }
        }

        private readonly List<Check> checks = new List<Check>();
        private readonly Record inputDigests = new Record(StringComparer.Ordinal);
        private readonly Dictionary<string, Record> expected = new Dictionary<string, Record>(StringComparer.Ordinal);
        private readonly Dictionary<string, Record> criteria = new Dictionary<string, Record>(StringComparer.Ordinal);
        private readonly Dictionary<string, Record> acquired = new Dictionary<string, Record>(StringComparer.Ordinal);
        private readonly Dictionary<string, Evidence> bound = new Dictionary<string, Evidence>(StringComparer.Ordinal);
        private readonly HashSet<string> missing = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, Record> citations = new Dictionary<string, Record>(StringComparer.Ordinal);
        private readonly Dictionary<string, Record> results = new Dictionary<string, Record>(StringComparer.Ordinal);
        private readonly Dictionary<string, Record> coverage = new Dictionary<string, Record>(StringComparer.Ordinal);
        private readonly HashSet<string> validCitations = new HashSet<string>(StringComparer.Ordinal);
        private readonly string root;
        private string reviewId;
        private string itemId;
        private string workItemId;
        private bool failed;
        private bool incomplete;

        private Validator(string root)
        {
            this.root = root;
        }

        public static byte[] Evaluate(string candidatePath, string manifestPath, string root, string assets)
        {
            var validator = new Validator(root);
            return validator.Run(candidatePath, manifestPath, assets);
        }

        private static Record Map(Record parent, string key)
        {
            return (Record)parent[key];
        }

        private static string Get(Record record, string key)
        {
            return (string)record[key];
        }

        private static IEnumerable<Record> Records(Record record, string key)
        {
            return ((Sequence)record[key]).Cast<Record>();
        }

        private static string Id(Record record)
        {
            return Get(record, "id");
        }

        private static bool SameFields(Record from, Record other, string ignored = null)
        {
            return from.All(pair => pair.Key == ignored ||
                (other.ContainsKey(pair.Key) && EqualValue(pair.Value, other[pair.Key])));
        }

        private static bool EqualValue(object left, object right)
        {
            var leftMap = left as Record;
            var rightMap = right as Record;
            if (leftMap != null && rightMap != null)
                return leftMap.Count == rightMap.Count && SameFields(leftMap, rightMap);
            return object.Equals(left, right);
        }

        private void Note(Phase phase, string status, string code, params string[] references)
        {
            var check = checks.Find(entry => entry.Phase == phase && entry.Status == status && entry.Code == code);
            if (check == null)
            {
                check = new Check { Phase = phase, Status = status, Code = code };
                checks.Add(check);
            }
            check.References.UnionWith(references);
            if (status == "fail")
                failed = true;
        }

        private void Fail(Phase phase, string code, params string[] references)
        {
            Note(phase, "fail", code, references);
        }

        private void Block(Phase phase, string code, bool required, params string[] references)
        {
            Note(phase, "blocked", code, references);
            incomplete |= required;
        }

        private bool Unique(Dictionary<string, Record> destination, string key, Record item, Phase phase, string code)
        {
            if (destination.ContainsKey(key))
            {
                Fail(phase, code, key);
                return false;
            }
            destination.Add(key, item);
            return true;
        }

        private Record ReadInput(string path, string input, Record schema)
        {
            string upper = input.ToUpperInvariant();
            try
            {
                int remaining = Json.ByteLimit;
                byte[] bytes = LocalFiles.Read(() => LocalFiles.ResolveAbsolute(path, false), false, ref remaining);
                inputDigests.Add(input + "_sha256", LocalFiles.Digest(bytes));
                var record = Json.Parse(bytes);
                object version;
                if (record.TryGetValue("schema_version", out version) && version is int && (int)version != 1)
                    throw new Violation("SCHEMA_VERSION_UNSUPPORTED");
                var shape = new Shape(schema);
                bool valid = input == "candidate" ? shape.MatchesDefinition(record, "candidate") : shape.Matches(record, schema);
                if (!valid)
                    throw new Violation("SCHEMA_INVALID");
                Note(Phase.Structure, "pass", "INPUT_SHAPE_VALID", input);
                return record;
            }
            catch (Violation e) { Fail(Phase.Structure, e.Code, input); }
            catch (FileNotFoundException) { Block(Phase.Structure, upper + "_MISSING", true, input); }
            catch (DirectoryNotFoundException) { Block(Phase.Structure, upper + "_MISSING", true, input); }
            catch (UnauthorizedAccessException) { Block(Phase.Structure, upper + "_UNAVAILABLE", true, input); }
            catch (IOException) { Block(Phase.Structure, upper + "_UNAVAILABLE", true, input); }
            return null;
        }

        private static Record LoadSchema(string assets, string filename)
        {
            int remaining = Json.ByteLimit;
            return Json.Parse(LocalFiles.Read(() => Path.Combine(assets, filename), false, ref remaining));
        }

        private byte[] Run(string candidatePath, string manifestPath, string assets)
        {
            var manifest = ReadInput(manifestPath, "manifest", LoadSchema(assets, "manifest.schema.json"));
            var candidate = ReadInput(candidatePath, "candidate", LoadSchema(assets, "review.schema.json"));
            bool manifestReady = false;
            if (manifest != null)
            {
                // The preceding input may have failed. Assess the manifest independently.
                manifestReady = CheckManifest(manifest);
                if (manifestReady)
                    reviewId = Get(manifest, "review_id");
            }
            if (candidate != null)
                CheckCandidate(candidate);
            if (!manifestReady || candidate == null)
            {
                Note(Phase.Evidence, "not_run", "EVIDENCE_NOT_EVALUATED");
                Note(Phase.Semantics, "not_run", "CLAIMS_NOT_EVALUATED");
                return Emit(null);
            }

            Bind(candidate, manifest);
            ReadSources();
            CheckCitations();
            CheckClaims(candidate);
            CheckCoverage();
            if (failed)
                return Emit(null);

            candidate["sources"] = Records(candidate, "sources").Where(source => bound.ContainsKey(Id(source)))
                .Cast<object>().ToList();
            return Emit(candidate);
        }

        private bool CheckManifest(Record manifest)
        {
            bool valid = true;
            foreach (var source in Records(manifest, "sources"))
                valid &= Unique(expected, Id(source), source, Phase.Binding, "DUPLICATE_ID");
            foreach (var criterion in Records(manifest, "criteria"))
                valid &= Unique(criteria, Id(criterion), criterion, Phase.Binding, "DUPLICATE_ID");
            valid &= CheckPaths(expected.Values);

            var scope = Map(manifest, "scope");
            var item = Map(scope, "work_item");
            var target = Map(scope, "target");
            itemId = Get(item, "source_id");
            workItemId = Get(item, "id");
            Record itemSource;
            if (!expected.TryGetValue(itemId, out itemSource))
            {
                Fail(Phase.Binding, "REFERENCE_UNKNOWN", "manifest", itemId);
                valid = false;
            }
            else if (Get(itemSource, "kind") != "work_item" || Get(itemSource, "sha256") != Get(item, "sha256"))
            {
                Fail(Phase.Binding, "WORK_ITEM_BINDING_MISMATCH", itemId);
                valid = false;
            }

            foreach (var source in expected.Values)
            {
                string kind = Get(source, "kind");
                string id = Id(source);
                DateTimeOffset captured;
                if (!DateTimeOffset.TryParseExact(Get(source, "captured_at_utc"),
                    new[] { "yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'" },
                    CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out captured))
                {
                    Fail(Phase.Binding, "SCHEMA_INVALID", "manifest", id);
                    valid = false;
                }
                if ((int)source["bytes"] > Json.ByteLimit)
                {
                    Fail(Phase.Evidence, "LIMIT_EXCEEDED", id);
                    valid = false;
                }
                bool repositorySource = source.ContainsKey("repository_id");
                string revision = repositorySource ? Get(target, kind == "base_file" ? "base" : "head")
                    : Get(source, "sha256");
                if (Get(source, "revision") != revision ||
                    (repositorySource && Get(source, "repository_id") != Get(target, "repository_id")) ||
                    (source.ContainsKey("side") && Get(source, "side") != (kind == "base_file" ? "base" : "head")))
                {
                    Fail(Phase.Binding, "SOURCE_BINDING_MISMATCH", id);
                    valid = false;
                }
            }

            foreach (var criterion in criteria.Values)
            {
                foreach (var role in Map(criterion, "roles"))
                {
                    string sourceId = (string)role.Value;
                    Record source;
                    if (!expected.TryGetValue(sourceId, out source))
                    {
                        Fail(Phase.Binding, "REFERENCE_UNKNOWN", "manifest", Id(criterion), sourceId);
                        valid = false;
                    }
                    else if (Get(source, "kind") != RoleKinds[role.Key] || (role.Key == "item" && sourceId != itemId))
                    {
                        Fail(Phase.Binding, "SOURCE_BINDING_MISMATCH", Id(criterion), sourceId);
                        valid = false;
                    }
                }
            }
            foreach (var source in expected.Values.Where(source => source.ContainsKey("limitations")))
                valid &= CheckLimitations(Records(source, "limitations"), false);
            if (valid)
                Note(Phase.Binding, "pass", "MANIFEST_REFERENCES_BOUND", "manifest");
            return valid;
        }

        private bool CheckPaths(IEnumerable<Record> sources)
        {
            bool valid = true;
            var spellings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var filePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var parents = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var source in sources)
            {
                string path = Get(source, "relative_path");
                string id = Id(source);
                try
                {
                    string[] parts = LocalFiles.RelativeParts(path);
                    string prefix = String.Empty;
                    foreach (string part in parts)
                    {
                        prefix = prefix.Length == 0 ? part : prefix + "/" + part;
                        string existing;
                        if (spellings.TryGetValue(prefix, out existing) && existing != prefix)
                            throw new Violation("SOURCE_PATH_ALIAS");
                        spellings[prefix] = prefix;

                        if (prefix == path)
                        {
                            if (parents.Contains(prefix) || !filePaths.Add(prefix))
                                throw new Violation("SOURCE_PATH_ALIAS");
                        }
                        else
                        {
                            if (filePaths.Contains(prefix))
                                throw new Violation("SOURCE_PATH_ALIAS");
                            parents.Add(prefix);
                        }
                    }
                }
                catch (Violation e)
                {
                    Fail(Phase.Binding, e.Code, id);
                    valid = false;
                }
            }
            return valid;
        }

        private void CheckCandidate(Record candidate)
        {
            foreach (var source in Records(candidate, "sources"))
                Unique(acquired, Id(source), source, Phase.Binding, "DUPLICATE_ID");
            CheckPaths(acquired.Values);

            var footprints = new HashSet<Tuple<string, int, int>>();
            foreach (var citation in Records(candidate, "citations"))
            {
                string id = Id(citation);
                string source = Get(citation, "source_id");
                if (!Unique(citations, id, citation, Phase.Citations, "DUPLICATE_ID"))
                    continue;
                var footprint = Footprint(citation);
                if (!footprints.Add(footprint))
                    Fail(Phase.Citations, "DUPLICATE_CITATION", id);
                if (footprint.Item2 < 0 || footprint.Item3 <= footprint.Item2)
                    Fail(Phase.Citations, "CITATION_RANGE", id);
                if (!acquired.ContainsKey(source))
                    Fail(Phase.Citations, "REFERENCE_UNKNOWN", id, source);
            }

            var groups = Map(candidate, "results");
            foreach (string dimension in Dimensions)
            {
                foreach (var result in Records(groups, dimension))
                {
                    string id = Id(result);
                    var ids = ((Sequence)result["citation_ids"]).Cast<string>().ToList();
                    var seen = new HashSet<string>(StringComparer.Ordinal);
                    foreach (string citation in ids)
                    {
                        if (!seen.Add(citation))
                            Fail(Phase.Semantics, "DUPLICATE_CITATION", id, citation);
                        if (!citations.ContainsKey(citation))
                            Fail(Phase.Semantics, "REFERENCE_UNKNOWN", id, citation);
                    }

                    Record previous;
                    if (results.TryGetValue(id, out previous))
                    {
                        string[] previousIds = ((Sequence)previous["citation_ids"]).Cast<string>().ToArray();
                        bool sameEvidence = seen.SetEquals(previousIds) ||
                            EvidenceFootprints(ids).SetEquals(EvidenceFootprints(previousIds));
                        Fail(Phase.Semantics, sameEvidence ? "DUPLICATE_FINDING" : "DUPLICATE_ID", id);
                    }
                    else
                        results.Add(id, result);
                }
            }
            foreach (var row in Records(groups, "coverage"))
            {
                string id = Get(row, "criterion_id");
                Unique(coverage, id, row, Phase.Coverage, "DUPLICATE_ID");
                string result = Get(row, "result_id");
                if (result != null && !results.ContainsKey(result))
                    Fail(Phase.Coverage, "REFERENCE_UNKNOWN", id, result);
            }

            if (candidate.ContainsKey("validation"))
            {
                var supplied = new Dictionary<string, Record>(StringComparer.Ordinal);
                foreach (var check in Records(Map(candidate, "validation"), "checks"))
                    Unique(supplied, Id(check), check, Phase.Structure, "DUPLICATE_ID");
            }
        }

        private static Tuple<string, int, int> Footprint(Record citation)
        {
            return Tuple.Create(Get(citation, "source_id"), (int)citation["start_byte"], (int)citation["end_byte"]);
        }

        private HashSet<Tuple<string, int, int>> EvidenceFootprints(IEnumerable<string> ids)
        {
            return new HashSet<Tuple<string, int, int>>(ids.Where(citations.ContainsKey).Select(id => Footprint(citations[id])));
        }

        private bool CheckLimitations(IEnumerable<Record> limits, bool candidate)
        {
            bool valid = true;
            foreach (var limit in limits)
            {
                string reference = Get(limit, "reference");
                if (!expected.ContainsKey(reference) && !criteria.ContainsKey(reference)
                    && !(candidate && citations.ContainsKey(reference))
                    && reference != "manifest" && reference != "candidate" && reference != "source_root")
                {
                    Fail(Phase.Binding, "REFERENCE_UNKNOWN", reference);
                    valid = false;
                }
                var criterionIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (string criterion in ((Sequence)limit["criterion_ids"]).Cast<string>())
                {
                    if (!criteria.ContainsKey(criterion))
                    {
                        Fail(Phase.Binding, "REFERENCE_UNKNOWN", reference, criterion);
                        valid = false;
                    }
                    if (!criterionIds.Add(criterion))
                    {
                        Fail(Phase.Binding, "DUPLICATE_ID", reference, criterion);
                        valid = false;
                    }
                }
            }
            return valid;
        }

        private void Bind(Record candidate, Record manifest)
        {
            var candidateScope = Map(candidate, "scope");
            var manifestScope = Map(manifest, "scope");
            if (!EqualValue(Map(candidateScope, "work_item"), Map(manifestScope, "work_item")))
                Fail(Phase.Binding, "WORK_ITEM_BINDING_MISMATCH", itemId);
            if (!EqualValue(Map(candidateScope, "target"), Map(manifestScope, "target")))
                Fail(Phase.Binding, "TARGET_BINDING_MISMATCH", "candidate");

            var provenance = Map(candidate, "provenance");
            if (Get(candidate, "review_id") != reviewId
                || !EqualValue(provenance["manifest_sha256"], inputDigests["manifest_sha256"])
                || !SameFields(Map(manifest, "provenance"), provenance))
                Fail(Phase.Binding, "MANIFEST_BINDING_MISMATCH", "candidate", "manifest");
            else
                Note(Phase.Binding, "pass", "MANIFEST_BINDING_VALID", "candidate", "manifest");

            foreach (var source in acquired.Values)
            {
                string id = Id(source);
                Record trusted;
                if (!expected.TryGetValue(id, out trusted))
                {
                    Fail(Phase.Binding, "REFERENCE_UNKNOWN", "candidate", id);
                    Fail(Phase.Binding, "SOURCE_BINDING_MISMATCH", id);
                }
                else if (!MatchesSource(trusted, source))
                {
                    string trustedPath = Get(trusted, "relative_path");
                    string candidatePath = Get(source, "relative_path");
                    if (trustedPath != candidatePath && String.Equals(trustedPath, candidatePath, StringComparison.OrdinalIgnoreCase))
                        Fail(Phase.Binding, "SOURCE_PATH_ALIAS", id);
                    Fail(Phase.Binding, "SOURCE_BINDING_MISMATCH", id);
                }
                if (source.ContainsKey("limitations"))
                    CheckLimitations(Records(source, "limitations"), true);
            }
            CheckLimitations(Records(candidate, "limitations"), true);
        }

        private static bool MatchesSource(Record expectedSource, Record provided)
        {
            // Limitations are attributed to their producer. All identity fields are fixed.
            return SameFields(expectedSource, provided, "limitations") && SameFields(provided, expectedSource, "limitations");
        }

        private void ReadSources()
        {
            var requiredSources = new HashSet<string>(StringComparer.Ordinal) { itemId };
            foreach (var criterion in criteria.Values.Where(item => Get(item, "applicability") == "required"))
                requiredSources.UnionWith(Map(criterion, "roles").Values.Cast<string>());

            int remaining = LocalFiles.TotalSourceLimit;
            foreach (var entry in expected.OrderBy(entry => entry.Key, StringComparer.Ordinal))
            {
                string id = entry.Key;
                bool required = requiredSources.Contains(id);
                var source = entry.Value;
                byte[] bytes;
                try
                {
                    string[] parts = LocalFiles.RelativeParts(Get(source, "relative_path"));
                    bytes = LocalFiles.Read(() => LocalFiles.ResolveSource(root, parts), true, ref remaining);
                }
                catch (Violation e) { Fail(Phase.Evidence, e.Code, id); continue; }
                catch (FileNotFoundException) { MissingSource(id, required); continue; }
                catch (DirectoryNotFoundException) { MissingSource(id, required); continue; }
                catch (UnauthorizedAccessException) { Block(Phase.Evidence, "SOURCE_UNAVAILABLE", required, id); continue; }
                catch (IOException) { Block(Phase.Evidence, "SOURCE_UNAVAILABLE", required, id); continue; }

                bool valid = true;
                if (bytes.Length != (int)source["bytes"])
                {
                    Fail(Phase.Evidence, "SOURCE_SIZE_MISMATCH", id);
                    valid = false;
                }
                if (LocalFiles.Digest(bytes) != Get(source, "sha256"))
                {
                    Fail(Phase.Evidence, "SOURCE_DIGEST_MISMATCH", id);
                    valid = false;
                }
                try { Json.Utf8.GetCharCount(bytes); }
                catch (DecoderFallbackException)
                {
                    Fail(Phase.Evidence, "SOURCE_ENCODING", id);
                    valid = false;
                }
                if (!valid)
                    continue;

                Record provided;
                if (!acquired.TryGetValue(id, out provided))
                    Block(Phase.Evidence, "SOURCE_NOT_ACQUIRED", required, id);
                else if (MatchesSource(source, provided))
                {
                    bound.Add(id, new Evidence(bytes));
                    Note(Phase.Evidence, "pass", "SOURCE_VERIFIED", id);
                }
            }
        }

        private void MissingSource(string id, bool required)
        {
            missing.Add(id);
            Block(Phase.Evidence, "SOURCE_MISSING", required, id);
        }

        private void CheckCitations()
        {
            foreach (var citation in citations.Values)
            {
                var location = Footprint(citation);
                string id = Id(citation);
                string source = location.Item1;
                if (!acquired.ContainsKey(source))
                    continue;

                Evidence evidence;
                if (!bound.TryGetValue(source, out evidence))
                {
                    if (missing.Contains(source))
                        Fail(Phase.Citations, "CITATION_SOURCE_MISSING", id, source);
                    else
                        Note(Phase.Citations, "blocked", "CITATION_SOURCE_UNBOUND", id, source);
                    continue;
                }

                int start = location.Item2;
                int end = location.Item3;
                if (start < 0 || end <= start || end > evidence.Bytes.Length)
                    Fail(Phase.Citations, "CITATION_RANGE", id, source);
                else if (!evidence.Boundary(start) || !evidence.Boundary(end))
                    Fail(Phase.Citations, "CITATION_UTF8_BOUNDARY", id, source);
                else if (Get(citation, "quote") != Json.Utf8.GetString(evidence.Bytes, start, end - start))
                    Fail(Phase.Citations, "CITATION_QUOTE_MISMATCH", id, source);
                else
                {
                    citation["start_line"] = evidence.LineAt(start);
                    citation["end_line"] = evidence.LineAt(end - 1);
                    validCitations.Add(id);
                    Note(Phase.Citations, "pass", "CITATION_VERIFIED", id);
                }
            }
        }

        private void CheckClaims(Record candidate)
        {
            var groups = Map(candidate, "results");
            foreach (string dimension in Dimensions)
            {
                foreach (var result in Records(groups, dimension))
                {
                    string id = Id(result);
                    Record criterion;
                    if (!criteria.TryGetValue(id, out criterion))
                    {
                        Fail(Phase.Semantics, "REFERENCE_UNKNOWN", id);
                        continue;
                    }
                    if (dimension != Get(criterion, "dimension") || Get(result, "statement") != Get(criterion, "statement"))
                    {
                        Fail(Phase.Semantics, "CLAIM_BINDING_MISMATCH", id);
                        continue;
                    }

                    string applicability = Get(criterion, "applicability");
                    string status = Get(result, "status");
                    var evidenceIds = ((Sequence)result["citation_ids"]).Cast<string>().ToArray();
                    if (applicability == "excluded" || status == "not_applicable")
                    {
                        if (status != "not_applicable" || applicability != "excluded" || evidenceIds.Length != 0)
                            Fail(Phase.Semantics, "CLAIM_STATUS_MISMATCH", id);
                        else
                            Note(Phase.Semantics, "pass", "CLAIM_NOT_APPLICABLE", id);
                        continue;
                    }
                    if (status == "unverified")
                    {
                        Block(Phase.Semantics, "CLAIM_UNVERIFIED", applicability == "required", id);
                        continue;
                    }

                    string actual;
                    string reason;
                    if (!evidenceIds.All(validCitations.Contains) ||
                        !EvaluateRule(criterion, workItemId, evidenceIds, out actual, out reason))
                        Fail(Phase.Semantics, "CLAIM_UNSUPPORTED", id);
                    else if (actual != status)
                        Fail(Phase.Semantics, "CLAIM_STATUS_MISMATCH", id);
                    else if (dimension == "technical" && Get(result, "severity") != "info")
                        Fail(Phase.Semantics, "CLAIM_SEVERITY_UNSUPPORTED", id);
                    else
                    {
                        result["reason"] = reason;
                        Note(Phase.Semantics, "pass", actual == "supported" ? "CLAIM_SUPPORTED" : "CLAIM_CONTRADICTED", id);
                    }
                }
            }
        }

        private bool Cites(string source, Line line, IEnumerable<string> evidenceIds, HashSet<string> relevant)
        {
            if (line == null)
                return false;
            bool cited = false;
            foreach (string id in evidenceIds)
            {
                var citation = citations[id];
                if (Get(citation, "source_id") == source && (int)citation["start_byte"] <= line.Start
                    && (int)citation["end_byte"] >= line.End)
                {
                    relevant.Add(id);
                    cited = true;
                }
            }
            return cited;
        }

        private static bool Nonempty(string value)
        {
            return Regex.IsMatch(value, @"\A[A-Za-z0-9_-]+(?:,[A-Za-z0-9_-]+)*\z", RegexOptions.CultureInvariant);
        }

        private bool EvaluateRule(Record criterion, string workItem, string[] evidenceIds,
            out string outcome, out string reason)
        {
            outcome = null;
            reason = null;
            var roles = Map(criterion, "roles");
            string rule = Get(criterion, "rule");
            if (rule == "manual" || roles.Values.Cast<string>().Any(id => !bound.ContainsKey(id)))
                return false;

            string head = Get(roles, "head");
            var relevant = new HashSet<string>(StringComparer.Ordinal);
            bool supports;
            switch (rule)
            {
                case "rv01.empty":
                case "rv01.nonempty":
                    bool empty = rule == "rv01.empty";
                    string key = empty ? "empty" : "nonempty";
                    string normative = empty ? "R1: export empty input as []."
                        : "R2: preserve header for nonempty input.";
                    string item = Get(roles, "item");
                    string tests = Get(roles, "tests");
                    var headLine = bound[head].Find(key + "=", false);
                    var logLine = bound[tests].Find(key + ": ", false);
                    if (bound[item].Find(workItem, true) == null
                        || !Cites(item, bound[item].Find(normative, true), evidenceIds, relevant)
                        || !Cites(head, headLine, evidenceIds, relevant) || !Cites(tests, logLine, evidenceIds, relevant)
                        || headLine.Value != logLine.Value)
                        return false;
                    if (empty ? headLine.Value != "[]" && headLine.Value != "null" : !Nonempty(headLine.Value))
                        return false;

                    supports = empty ? headLine.Value == "[]" : headLine.Value.Split(',')[0] == "header";
                    string logOrigin = Get(expected[tests], "origin") == "synthetic_fixture"
                        ? "the supplied synthetic log" : "the supplied local log";
                    reason = "The bound head snapshot and " + logOrigin + " agree on the " + key
                        + " value. It " + (supports ? "satisfies" : "contradicts") + " the cited requirement.";
                    break;
                case "rv01.encoding":
                    string guide = Get(roles, "guide");
                    var encoding = bound[head].Find("encoding=", false);
                    if (!Cites(guide, bound[guide].Find("G1: require UTF-8 export.", true), evidenceIds, relevant)
                        || !Cites(head, encoding, evidenceIds, relevant)
                        || !Regex.IsMatch(encoding.Value, @"\A[A-Za-z0-9._-]+\z", RegexOptions.CultureInvariant))
                        return false;

                    supports = encoding.Value == "UTF-8";
                    reason = "The encoding value declared in the head snapshot "
                        + (supports ? "matches" : "contradicts") + " the cited guideline.";
                    break;
                case "rv01.nonempty_equal":
                    string baseline = Get(roles, "base");
                    var oldValue = bound[baseline].Find("nonempty=", false);
                    var newValue = bound[head].Find("nonempty=", false);
                    if (!Cites(baseline, oldValue, evidenceIds, relevant) || !Cites(head, newValue, evidenceIds, relevant)
                        || !Nonempty(oldValue.Value) || !Nonempty(newValue.Value))
                        return false;

                    supports = oldValue.Value == newValue.Value;
                    reason = "The nonempty values in the bound base and head snapshots "
                        + (supports ? "are identical." : "differ.");
                    break;
                default: throw new InvalidOperationException("Unknown distributed rule.");
            }
            if (relevant.Count != evidenceIds.Length)
                return false;
            outcome = supports ? "supported" : "contradicted";
            return true;
        }

        private void CheckCoverage()
        {
            foreach (string id in coverage.Keys.Where(id => !criteria.ContainsKey(id)))
                Fail(Phase.Coverage, "REFERENCE_UNKNOWN", id);

            foreach (var criterion in criteria.Values)
            {
                string id = Id(criterion);
                string applicability = Get(criterion, "applicability");
                Record row;
                if (!coverage.TryGetValue(id, out row))
                {
                    Fail(Phase.Coverage, "COVERAGE_MISSING", id);
                    continue;
                }
                string result = Get(row, "result_id");
                if (result == null)
                {
                    if (results.ContainsKey(id))
                        Fail(Phase.Coverage, "COVERAGE_RESULT_MISMATCH", id);
                    else if (applicability == "excluded")
                        Note(Phase.Coverage, "pass", "COVERAGE_EXCLUDED", id);
                    else
                        Block(Phase.Coverage, "COVERAGE_GAP", applicability == "required", id);
                }
                else if (result != id || !results.ContainsKey(result))
                    Fail(Phase.Coverage, "COVERAGE_RESULT_MISMATCH", id, result);
                else
                    Note(Phase.Coverage, "pass", "COVERAGE_LINKED", id);
            }
        }

        private Record Validation(bool compact)
        {
            var rows = new Sequence();
            foreach (var check in checks.OrderBy(entry => entry.Phase)
                .ThenBy(entry => entry.Code, StringComparer.Ordinal)
                .ThenBy(entry => entry.Status, StringComparer.Ordinal))
            {
                string[] references = compact ? new string[0] : check.References.ToArray();
                for (int start = 0; start < Math.Max(1, references.Length); start += 256)
                {
                    rows.Add(new Record(StringComparer.Ordinal)
                    {
                        { "id", "check-" + (rows.Count + 1).ToString("D3", CultureInfo.InvariantCulture) },
                        { "scope", check.Phase.ToString().ToLowerInvariant() },
                        { "status", check.Status }, { "code", check.Code },
                        { "references", references.Skip(start).Take(256).Cast<object>().ToList() }
                    });
                }
            }
            return new Record(StringComparer.Ordinal) { { "validator_version", Version }, { "checks", rows } };
        }

        private byte[] Emit(Record view)
        {
            if (view != null)
            {
                view["citations"] = Records(view, "citations").Where(item => validCitations.Contains(Id(item)))
                    .Cast<object>().ToList();
                foreach (var result in results.Values)
                    result["citation_ids"] = ((Sequence)result["citation_ids"])
                        .Where(id => validCitations.Contains((string)id)).ToList();
            }
            Record output = view ?? Diagnostic();
            output["state"] = failed ? "rejected" : incomplete ? "incomplete" : "complete";
            output["validation"] = Validation(false);
            try { return Json.Write(output); }
            catch (Violation e)
            {
                if (e.Code != "LIMIT_EXCEEDED")
                    throw;
                Fail(Phase.Output, "LIMIT_EXCEEDED", "view");
                output = Diagnostic();
                output["state"] = "rejected";
                output["validation"] = Validation(true);
                return Json.Write(output);
            }
        }

        private Record Diagnostic()
        {
            var result = new Record(StringComparer.Ordinal) { { "schema_version", 1 } };
            if (reviewId != null)
                result["review_id"] = reviewId;
            if (inputDigests.Count != 0)
                result["input_digests"] = inputDigests;
            return result;
        }
    }
}
