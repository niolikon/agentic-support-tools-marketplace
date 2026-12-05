using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Codex.Review
{
    using Record = Dictionary<string, object>;
    using Sequence = List<object>;

    public static class ReviewBatch
    {
        private static readonly StringComparer Ord = StringComparer.Ordinal;
        private static readonly Regex Https = new Regex(
            @"\Ahttps://([A-Za-z0-9.-]+)(?::([0-9]{1,5}))?(/[\w/.-]+)\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private const string Segment = "[A-Za-z0-9][A-Za-z0-9._-]{0,99}";
        private const string Number = "[1-9][0-9]{0,17}";
        private static readonly Regex Cloud = new Regex(@"\A/(" + Segment + ")/(" + Segment +
            ")/pull-requests/(" + Number + @")(?:/overview)?\z");
        private static readonly Regex Server = new Regex(@"\A/(projects|users)/(" + Segment +
            ")/repos/(" + Segment + ")/pull-requests/(" + Number + @")(?:/overview)?\z");
        private static readonly Regex Jira = new Regex(@"\A/browse/([A-Z][A-Z0-9_]{0,39}-" + Number + @")\z");
        private static readonly Regex Revision = new Regex(@"\A(?:[a-f0-9]{40}|[a-f0-9]{64})\z");
        private static readonly Regex Identifier = new Regex(@"\A[A-Za-z0-9][A-Za-z0-9._-]{0,63}\z");

        private static readonly string[] PrReads = { "pull_request.read", "pull_request.diff", "pull_request.discussion" };
        private static readonly string[] JiraReads = { "work_item.read", "work_item.requirements", "work_item.discussion" };
        private const string SourceContext = "pull_request.source_context";
        private const string Requirements = "work_item.requirements";

        private sealed class Resource
        {
            internal string Provider;
            internal string Origin;
            internal string Repository;
            internal string Id;
            internal string Base;
            internal string Head;
            internal readonly SortedSet<string> Urls = new SortedSet<string>(Ord);
            internal string Key { get { return Provider + "|" + Origin + "|" + Repository + "|" + Id; } }
            internal bool IsPr { get { return Provider == "bitbucket"; } }
            internal Record Project()
            {
                return Row("provider", Provider, "origin", Origin, "repository", Repository,
                    "id", Id, "key", Key, "urls", List(Urls), "base", Base, "head", Head);
            }
        }

        public static int Run(string input, string format, string outputRoot, Stream output, TextWriter error)
        {
            try
            {
                Renderer.Need(new[] { "Json", "Text", "Html" }.Contains(format) &&
                    (String.IsNullOrEmpty(outputRoot) || format == "Json"), "BATCH_USAGE");
                var request = Json.Parse(Read(input));
                var review = Evaluate(request);
                var json = Json.Write(review);
                if (format == "Text")
                {
                    var bytes = Json.Utf8.GetBytes(BatchReport.Text(review));
                    Renderer.Need(bytes.Length <= 2 * Json.ByteLimit, "PAIR_LIMIT");
                    output.Write(bytes, 0, bytes.Length);
                }
                else if (format == "Html" || !String.IsNullOrEmpty(outputRoot))
                {
                    var html = BatchReport.Html(review, json);
                    if (String.IsNullOrEmpty(outputRoot))
                        html.WriteTo(output);
                    else
                    {
                        Renderer.Need((string)review["state"] == "complete", "BATCH_STATE");
                        string saved = Publisher.Save(outputRoot, "review-batch", DateTime.UtcNow, json, html, null);
                        var receipt = Json.Write(Row("path", saved, "state", review["state"], "renderer_version", "batch-1",
                            "review_sha256", LocalFiles.Digest(json), "report_sha256", html.Digest()));
                        output.Write(receipt, 0, receipt.Length);
                    }
                }
                else
                    output.Write(json, 0, json.Length);
                output.Flush();
                return 0;
            }
            catch (Violation failure) { error.WriteLine(failure.Code + " Review batch could not complete."); }
            catch (Exception) { error.WriteLine("BATCH_FAILURE Review batch could not complete."); }
            return 1;
        }

        private static byte[] Read(string input)
        {
            if (input != "-")
            {
                int remaining = Json.ByteLimit;
                string path = Path.GetFullPath(input);
                return LocalFiles.Read(() => LocalFiles.ResolveAbsolute(path, false), true, ref remaining);
            }
            using (var buffer = new MemoryStream())
            {
                var inputStream = Console.OpenStandardInput();
                var block = new byte[16384];
                int read;
                while ((read = inputStream.Read(block, 0, block.Length)) > 0)
                {
                    Renderer.Need(read <= Json.ByteLimit - buffer.Length, "LIMIT_EXCEEDED");
                    buffer.Write(block, 0, read);
                }
                return buffer.ToArray();
            }
        }

        private static Record Evaluate(Record request)
        {
            Shape(request, "schema_version", "pull_requests", "work_items", "correlations",
                "operations", "sources", "findings");
            Renderer.Need(request["schema_version"] is int && (int)request["schema_version"] == 1, "BATCH_SCHEMA");
            var prs = Resources(Rows(request["pull_requests"]), true);
            var items = Resources(Rows(request["work_items"]), false);
            var resources = prs.Values.Concat(items.Values).ToDictionary(resource => resource.Key, Ord);
            var pairs = Pairs(Rows(request["correlations"]), prs, items);
            var pairedResources = new HashSet<string>(pairs.Values.SelectMany(pair => new[] {
                (string)pair["pull_request"], (string)pair["work_item"] }), Ord);
            var operations = Operations(Rows(request["operations"]), prs, items, pairedResources);
            var sources = Sources(Rows(request["sources"]), prs, items, pairedResources, operations);
            VerifyRequirementInventory(operations, sources);
            var findings = Findings(Rows(request["findings"]), prs, items, pairs, sources);
            var gaps = Gaps(resources.Values, pairs, operations, sources, findings).ToArray();
            return Row("schema_version", 1, "state", gaps.Length > 0 ? "incomplete" : "complete",
                "pull_requests", List(prs.Values.OrderBy(r => r.Key, Ord).Select(r => r.Project())),
                "work_items", List(items.Values.OrderBy(r => r.Key, Ord).Select(r => r.Project())),
                "correlations", List(pairs.Values), "operations", List(operations.Values),
                "sources", List(sources.Values), "findings", List(findings), "gaps", List(gaps),
                "assessment_authority", "Attributed model assessment; citation integrity and bindings checked deterministically.");
        }

        private static Dictionary<string, Resource> Resources(IEnumerable<Record> rows, bool pr)
        {
            var result = new Dictionary<string, Resource>(Ord);
            foreach (var row in rows)
            {
                if (pr) Shape(row, "url", "base", "head");
                else Shape(row, "url");
                string url = Text(row, "url");
                var resource = ParseUrl(url, pr);
                if (pr)
                {
                    resource.Base = OptionalText(row, "base");
                    resource.Head = OptionalText(row, "head");
                    Renderer.Need((resource.Base == null && resource.Head == null) ||
                        (resource.Base != null && resource.Head != null &&
                        Revision.IsMatch(resource.Base) && Revision.IsMatch(resource.Head) &&
                        resource.Base.Length == resource.Head.Length), "BATCH_REVISION");
                }
                Resource previous;
                if (result.TryGetValue(resource.Key, out previous))
                {
                    Renderer.Need(previous.Base == resource.Base && previous.Head == resource.Head, "BATCH_REVISION");
                    resource = previous;
                }
                resource.Urls.Add(url);
                result[resource.Key] = resource;
            }
            Renderer.Need(result.Count > 0, "BATCH_SCOPE");
            return result;
        }

        private static Resource ParseUrl(string url, bool pr)
        {
            var match = Https.Match(url);
            Renderer.Need(match.Success && match.Groups[1].Value.Length <= 253 &&
                match.Groups[1].Value.Split('.').All(label =>
                    Regex.IsMatch(label, @"\A[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\z")), "BATCH_URL");
            string host = match.Groups[1].Value.ToLowerInvariant();
            int port = match.Groups[2].Success ? Int32.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture) : 443;
            Renderer.Need(port > 0 && port <= 65535, "BATCH_URL");
            string origin = "https://" + host + (port == 443 ? "" : ":" + port.ToString(CultureInfo.InvariantCulture));
            string path = match.Groups[3].Value;
            if (!pr)
            {
                var item = Jira.Match(path);
                Renderer.Need(item.Success && host != "bitbucket.org", "BATCH_URL");
                return new Resource { Provider = "jira", Origin = origin, Id = item.Groups[1].Value };
            }
            var cloud = Cloud.Match(path);
            var server = Server.Match(path);
            Renderer.Need((cloud.Success || server.Success) && (host != "bitbucket.org" || cloud.Success),
                "BATCH_URL");
            if (cloud.Success)
                return new Resource { Provider = "bitbucket", Origin = origin,
                    Repository = cloud.Groups[1].Value + "/" + cloud.Groups[2].Value, Id = cloud.Groups[3].Value };
            return new Resource { Provider = "bitbucket", Origin = origin,
                Repository = String.Join("/", server.Groups.Cast<Group>().Skip(1).Take(3).Select(g => g.Value)),
                Id = server.Groups[4].Value };
        }

        private static Resource Requested(string url, Dictionary<string, Resource> scope, bool pr)
        {
            Resource resource;
            Renderer.Need(scope.TryGetValue(ParseUrl(url, pr).Key, out resource) &&
                resource.Urls.Contains(url), "BATCH_BINDING");
            return resource;
        }

        private static Resource ScopedResource(string url, Dictionary<string, Resource> prs,
            Dictionary<string, Resource> items, string capability)
        {
            bool pr = capability.StartsWith("pull_request.", StringComparison.Ordinal);
            return Requested(url, pr ? prs : items, pr);
        }

        private static string PairKey(string pr, string item) { return pr + "\n" + item; }

        private static SortedDictionary<string, Record> Pairs(IEnumerable<Record> rows,
            Dictionary<string, Resource> prs, Dictionary<string, Resource> items)
        {
            var pairs = new SortedDictionary<string, Record>(Ord);
            foreach (var row in rows)
            {
                Shape(row, "pull_request", "work_item");
                var pr = Requested(Text(row, "pull_request"), prs, true);
                var item = Requested(Text(row, "work_item"), items, false);
                pairs[PairKey(pr.Key, item.Key)] = Row("pull_request", pr.Key, "work_item", item.Key);
            }
            return pairs;
        }

        private static string OpKey(string resource, string capability) { return resource + "\n" + capability; }

        private static SortedDictionary<string, Record> Operations(IEnumerable<Record> rows,
            Dictionary<string, Resource> prs, Dictionary<string, Resource> items, HashSet<string> pairedResources)
        {
            var operations = new SortedDictionary<string, Record>(Ord);
            foreach (var row in rows)
            {
                Shape(row, "url", "capability", "status", "binding", "attempts", "reason");
                string capability = Choice(row, "capability", PrReads.Concat(JiraReads).Concat(
                    new[] { SourceContext }).ToArray());
                var resource = ScopedResource(Text(row, "url"), prs, items, capability);
                Renderer.Need(pairedResources.Contains(resource.Key), "BATCH_UNPAIRED_EVIDENCE");
                string binding = OptionalText(row, "binding");
                string status = Choice(row, "status", "OK", "INCOMPLETE", "DENIED", "UNAVAILABLE", "UNSUPPORTED_INPUT");
                string reason = OptionalText(row, "reason");
                var attempts = Rows(row["attempts"]).ToArray();
                var successful = new HashSet<int>();
                var requestedContext = new HashSet<string>(Ord);
                var confirmedContext = new SortedDictionary<string, Record>(Ord);
                var requirementCounts = new SortedDictionary<int, int>();
                var outcomes = new List<string>();
                string paginatedOperation = null;
                int page = 0;
                foreach (var attempt in attempts)
                {
                    if (capability == SourceContext)
                        Shape(attempt, "operation", "page", "outcome", "path", "revision");
                    else if (capability == Requirements)
                        Shape(attempt, "operation", "page", "outcome", "requirement_count");
                    else
                        Shape(attempt, "operation", "page", "outcome");
                    string operation = Text(attempt, "operation");
                    string outcome = Choice(attempt, "outcome", "OK", "INCOMPLETE", "DENIED");
                    int number = attempt["page"] == null ? 0 : Int(attempt, "page");
                    if (capability == SourceContext)
                    {
                        string path = Text(attempt, "path");
                        string revision = Text(attempt, "revision");
                        string context = path + "\n" + revision;
                        Renderer.Need(attempt["page"] == null && SafePath(path) &&
                            (revision == resource.Base || revision == resource.Head) &&
                            requestedContext.Add(context), "BATCH_PROVENANCE");
                        if (outcome == "OK")
                            confirmedContext.Add(context, Row("path", path, "revision", revision));
                    }
                    else if (attempt["page"] != null)
                    {
                        if (paginatedOperation == null) paginatedOperation = operation;
                        Renderer.Need(number == ++page && number <= 20 && operation == paginatedOperation &&
                            !outcomes.Any(x => x != "OK"), "BATCH_PROVENANCE");
                        if (outcome == "OK") successful.Add(number);
                    }
                    else
                    {
                        Renderer.Need(attempts.Length == 1, "BATCH_PROVENANCE");
                        if (outcome == "OK") successful.Add(0);
                    }
                    if (capability == Requirements)
                    {
                        if (outcome == "OK")
                        {
                            int count = Int(attempt, "requirement_count");
                            Renderer.Need(count >= 0 && count <= 256, "BATCH_REQUIREMENTS");
                            requirementCounts.Add(number, count);
                        }
                        else
                            Renderer.Need(attempt["requirement_count"] == null, "BATCH_REQUIREMENTS");
                    }
                    outcomes.Add(outcome);
                }
                Renderer.Need((attempts.Length == 0 || binding != null) &&
                    (status == "OK" ? outcomes.Count > 0 && outcomes.All(x => x == "OK") && reason == null : reason != null) &&
                    (status == "DENIED") == outcomes.Contains("DENIED") &&
                    ((status != "UNAVAILABLE" && status != "UNSUPPORTED_INPUT") || attempts.Length == 0),
                    "BATCH_PROVENANCE");
                string key = OpKey(resource.Key, capability);
                Renderer.Need(!operations.ContainsKey(key), "BATCH_DUPLICATE");
                operations.Add(key, Row("resource", resource.Key, "url", row["url"], "capability", capability,
                    "status", status, "binding", binding, "attempts", row["attempts"], "reason", reason,
                    "confirmed_pages", List(successful.OrderBy(number => number)),
                    "confirmed_paths", List(confirmedContext.Values.Select(c => (string)c["path"]).Distinct(Ord)),
                    "confirmed_context", List(confirmedContext.Values),
                    "confirmed_requirement_counts", List(requirementCounts.Select(c =>
                        Row("page", c.Key, "count", c.Value)))));
            }
            foreach (var pr in prs.Values.Where(r => r.Base != null))
            {
                Record op;
                Renderer.Need(operations.TryGetValue(OpKey(pr.Key, "pull_request.read"), out op) &&
                    ((Sequence)op["confirmed_pages"]).Count > 0, "BATCH_PROVENANCE");
            }
            return operations;
        }

        private static SortedDictionary<string, Record> Sources(IEnumerable<Record> rows,
            Dictionary<string, Resource> prs, Dictionary<string, Resource> items,
            HashSet<string> pairedResources, SortedDictionary<string, Record> operations)
        {
            var sources = new SortedDictionary<string, Record>(Ord);
            foreach (var row in rows)
            {
                string id = Id(row, "id");
                string capability = Text(row, "capability");
                if (capability == "pull_request.diff")
                    Shape(row, "id", "url", "capability", "page", "path", "base_revision", "revision", "text");
                else if (capability == Requirements)
                    Shape(row, "id", "url", "capability", "page", "path", "revision", "text", "record_index");
                else
                    Shape(row, "id", "url", "capability", "page", "path", "revision", "text");
                var resource = ScopedResource(Text(row, "url"), prs, items, capability);
                Renderer.Need(pairedResources.Contains(resource.Key), "BATCH_UNPAIRED_EVIDENCE");
                Record op;
                int page = row["page"] == null ? 0 : Int(row, "page");
                string text = StringValue(row, "text");
                string path = OptionalText(row, "path");
                string revision = OptionalText(row, "revision");
                Renderer.Need(operations.TryGetValue(OpKey(resource.Key, capability), out op), "BATCH_UNCONFIRMED_SOURCE");
                bool confirmed = capability == SourceContext
                    ? row["page"] == null && Rows(op["confirmed_context"]).Any(c =>
                        (string)c["path"] == path && (string)c["revision"] == revision)
                    : (row["page"] == null || page > 0) && ((Sequence)op["confirmed_pages"]).Contains(page);
                Renderer.Need(confirmed, "BATCH_UNCONFIRMED_SOURCE");
                bool code = capability == "pull_request.diff" || capability == SourceContext;
                if (code)
                    Renderer.Need(path != null && SafePath(path) && revision != null &&
                        (capability == "pull_request.diff" ? revision == resource.Head &&
                            Text(row, "base_revision") == resource.Base :
                            revision == resource.Head || revision == resource.Base), "BATCH_REVISION");
                else
                    Renderer.Need(path == null && revision == null, "BATCH_SCHEMA");
                Renderer.Need(capability != Requirements ||
                    (!String.IsNullOrWhiteSpace(text) && Int(row, "record_index") > 0), "BATCH_REQUIREMENTS");
                Renderer.Need(!sources.ContainsKey(id), "BATCH_DUPLICATE");
                var source = new Record(row);
                source.Add("resource", resource.Key);
                source.Add("sha256", LocalFiles.Digest(Json.Utf8.GetBytes(text)));
                sources.Add(id, source);
            }
            return sources;
        }

        private static void VerifyRequirementInventory(SortedDictionary<string, Record> operations,
            SortedDictionary<string, Record> sources)
        {
            var requirements = sources.Values.Where(s => (string)s["capability"] == Requirements)
                .ToLookup(s => (string)s["resource"], Ord);
            foreach (var operation in operations.Values.Where(o => (string)o["capability"] == Requirements))
            {
                var byPage = requirements[(string)operation["resource"]].ToLookup(s => s["page"] == null
                    ? 0 : (int)s["page"]);
                foreach (var count in Rows(operation["confirmed_requirement_counts"]))
                {
                    int page = (int)count["page"];
                    var observed = byPage[page].Select(r => (int)r["record_index"]).OrderBy(index => index);
                    Renderer.Need(observed.SequenceEqual(Enumerable.Range(1, (int)count["count"])),
                        "BATCH_REQUIREMENTS");
                }
            }
        }

        private static bool SafePath(string path)
        {
            return path.Split('/').All(part => part.Length > 0 && part != "." && part != ".." &&
                part.IndexOfAny(new[] { '\\', ':' }) < 0 && !part.Any(Char.IsControl));
        }

        private static Record[] Findings(IEnumerable<Record> rows, Dictionary<string, Resource> prs,
            Dictionary<string, Resource> items, SortedDictionary<string, Record> pairs,
            SortedDictionary<string, Record> sources)
        {
            var findings = new SortedDictionary<string, Record>(Ord);
            foreach (var row in rows)
            {
                Shape(row, "id", "pull_request", "work_item", "dimension", "status", "severity",
                    "statement", "reason", "citations");
                string id = Id(row, "id");
                Renderer.Need(!findings.ContainsKey(id), "BATCH_DUPLICATE");
                var pr = Requested(Text(row, "pull_request"), prs, true);
                var item = Requested(Text(row, "work_item"), items, false);
                Renderer.Need(pairs.ContainsKey(PairKey(pr.Key, item.Key)), "BATCH_CORRELATION");
                Choice(row, "dimension", "requirements", "guidelines", "technical");
                string status = Choice(row, "status", "supported", "contradicted", "unverified");
                Choice(row, "severity", "info", "low", "medium", "high", "critical");
                Text(row, "statement");
                Text(row, "reason");
                bool requirement = false;
                bool change = false;
                var citations = new Sequence();
                var intervals = new HashSet<string>(Ord);
                foreach (var citation in Rows(row["citations"]))
                {
                    Shape(citation, "source_id", "start_byte", "end_byte", "quote");
                    string sourceId = Id(citation, "source_id");
                    Record source;
                    Renderer.Need(sources.TryGetValue(sourceId, out source), "BATCH_CITATION");
                    string resource = (string)source["resource"];
                    Renderer.Need(resource == pr.Key || resource == item.Key, "BATCH_CORRELATION");
                    string capability = (string)source["capability"];
                    int start = Int(citation, "start_byte");
                    int end = Int(citation, "end_byte");
                    byte[] bytes = Json.Utf8.GetBytes((string)source["text"]);
                    Renderer.Need(start >= 0 && end > start && end <= bytes.Length &&
                        (bytes[start] & 0xC0) != 0x80 && (end == bytes.Length || (bytes[end] & 0xC0) != 0x80),
                        "BATCH_CITATION");
                    Renderer.Need(Json.Utf8.GetString(bytes, start, end - start) == Text(citation, "quote") &&
                        intervals.Add(sourceId + ":" + start + ":" + end), "BATCH_CITATION");
                    var projected = new Record(citation);
                    projected.Add("start_line", 1 + bytes.Take(start).Count(ch => ch == 10));
                    projected.Add("end_line", 1 + bytes.Take(end - 1).Count(ch => ch == 10));
                    citations.Add(projected);
                    requirement |= resource == item.Key && capability == Requirements;
                    change |= resource == pr.Key && (capability == "pull_request.diff" || capability == SourceContext) &&
                        (string)source["revision"] == pr.Head;
                }
                Renderer.Need(status == "unverified" || (requirement && change), "BATCH_UNSUPPORTED_CLAIM");
                var result = new Record(row);
                result["pull_request"] = pr.Key;
                result["work_item"] = item.Key;
                result["citations"] = citations;
                findings.Add(id, result);
            }
            return findings.Values.ToArray();
        }

        private static IEnumerable<Record> Gaps(IEnumerable<Resource> resources,
            SortedDictionary<string, Record> pairs, SortedDictionary<string, Record> ops,
            SortedDictionary<string, Record> sources, Record[] findings)
        {
            foreach (var resource in resources.OrderBy(r => r.Key, Ord))
            {
                string kind = resource.IsPr ? "pull_request" : "work_item";
                if (!pairs.Values.Any(p => (string)p[kind] == resource.Key))
                {
                    yield return Row("code", "unpaired", "resource", resource.Key);
                    continue;
                }
                if (resource.IsPr && resource.Base == null)
                    yield return Row("code", "missing_revision", "resource", resource.Key);
                foreach (string capability in resource.IsPr ? PrReads : JiraReads)
                {
                    Record op;
                    if (!ops.TryGetValue(OpKey(resource.Key, capability), out op) || (string)op["status"] != "OK")
                        yield return Row("code", "required_read", "resource", resource.Key, "capability", capability);
                }
                if (resource.IsPr)
                {
                    Record op;
                    if (ops.TryGetValue(OpKey(resource.Key, SourceContext), out op) && (string)op["status"] != "OK")
                        yield return Row("code", "required_read", "resource", resource.Key, "capability", SourceContext);
                }
                string metadata = kind + ".read";
                if (!sources.Values.Any(s => (string)s["resource"] == resource.Key && (string)s["capability"] == metadata &&
                    !String.IsNullOrWhiteSpace((string)s["text"])))
                    yield return Row("code", "missing_metadata", "resource", resource.Key);
            }

            foreach (var pair in pairs.Values)
            {
                string pr = (string)pair["pull_request"];
                string item = (string)pair["work_item"];
                var results = findings.Where(f => (string)f["pull_request"] == pr && (string)f["work_item"] == item)
                    .ToArray();
                if (results.Length == 0 || results.All(f => (string)f["dimension"] != "technical"))
                    yield return Row("code", "missing_technical_assessment", "pull_request", pr, "work_item", item);
                foreach (var result in results.Where(f => (string)f["status"] == "unverified"))
                    yield return Row("code", "unverified_finding", "finding", result["id"]);
                var covered = new HashSet<string>(results.Where(f => (string)f["dimension"] == "requirements" &&
                    (string)f["status"] != "unverified").SelectMany(f => Rows(f["citations"])).Select(c =>
                        (string)c["source_id"]), Ord);
                foreach (var requirement in sources.Values.Where(s => (string)s["resource"] == item &&
                    (string)s["capability"] == Requirements && !covered.Contains((string)s["id"])))
                    yield return Row("code", "uncovered_requirement", "pull_request", pr,
                        "work_item", item, "source_id", requirement["id"]);
            }
        }

        private static IEnumerable<Record> Rows(object value)
        {
            var rows = value as Sequence;
            Renderer.Need(rows != null && rows.All(r => r is Record), "BATCH_SCHEMA");
            return rows.Cast<Record>();
        }

        private static void Shape(Record row, params string[] fields)
        {
            Renderer.Need(row.Count == fields.Length && fields.All(row.ContainsKey), "BATCH_SCHEMA");
        }

        private static string StringValue(Record row, string key)
        {
            object raw;
            string value = row.TryGetValue(key, out raw) ? raw as string : null;
            Renderer.Need(value != null && value.All(ch => !Char.IsControl(ch) || ch == '\t' || ch == '\n' || ch == '\r'),
                "BATCH_SCHEMA");
            return value;
        }

        private static string Text(Record row, string key)
        {
            string value = StringValue(row, key);
            Renderer.Need(!String.IsNullOrWhiteSpace(value), "BATCH_SCHEMA");
            return value;
        }

        private static string OptionalText(Record row, string key) { return row[key] == null ? null : Text(row, key); }

        private static int Int(Record row, string key)
        {
            Renderer.Need(row[key] is int, "BATCH_SCHEMA");
            return (int)row[key];
        }

        private static string Choice(Record row, string key, params string[] allowed)
        {
            string value = Text(row, key);
            Renderer.Need(allowed.Contains(value, Ord), "BATCH_SCHEMA");
            return value;
        }

        private static string Id(Record row, string key)
        {
            string value = Text(row, key);
            Renderer.Need(Identifier.IsMatch(value), "BATCH_SCHEMA");
            return value;
        }

        internal static Record Row(params object[] entries)
        {
            var result = new Record(Ord);
            for (int i = 0; i < entries.Length; i += 2)
                result.Add((string)entries[i], entries[i + 1]);
            return result;
        }

        private static Sequence List<T>(IEnumerable<T> rows) { return rows.Cast<object>().ToList(); }
    }
}
