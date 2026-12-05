using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace Codex.Review
{
    using Record = Dictionary<string, object>;
    using Sequence = List<object>;

    public sealed class SinglePrReviewHooks
    {
        public Action<string, string> BeforeRead { get; set; }
        public Action<string> AfterClaim { get; set; }
        public Func<string, string, string, string> Writer { get; set; }
    }

    public sealed class SinglePrReview
    {
        private const string Persist = "persist_local_review";
        private const int ControlLimit = 64 * 1024;
        private const int MaxClaims = 256;
        private static readonly StringComparer Ord = StringComparer.Ordinal;
        private static readonly string[] Target = { "repository_id", "pr_id", "algorithm", "base", "head" };
        private static readonly string[] Selection = { "work_item_id", "repository_id", "pr_id" };
        private static readonly string[] Context = Target.Concat(new[] { "work_item_id", "session_id", "generation", "action" }).ToArray();
        private static readonly string[] ReceiptBinding = Context.Concat(new[] { "schema_version", "preview_id",
            "review_id", "work_item_sha256", "destination", "index_sha256", "manifest_sha256" }).ToArray();
        private static readonly string[] PreviewKeys = ReceiptBinding.Concat(new[] { "review_state", "request_sha256",
            "candidate_sha256", "diff_sha256", "sources", "view_sha256", "report_sha256" }).ToArray();
        private static readonly string[] ReceiptKeys = ReceiptBinding.Concat(new[] { "receipt_id", "type", "decision",
            "preview_sha256" }).ToArray();

        private readonly string phase, root, assets;
        private readonly SinglePrReviewHooks hooks;
        private readonly Record result;
        private Record request, selected, manifest, preview;
        private string destination, inputs, control, evidence, registry, viewPath;
        private string previewId, previewPin, requestPin, receiptPin;
        private byte[] priorPreview;
        private DateTime previewWritten;

        private SinglePrReview(string phase, string root, string assets, SinglePrReviewHooks hooks)
        {
            this.phase = phase;
            this.root = root;
            this.assets = assets;
            this.hooks = hooks ?? new SinglePrReviewHooks();
            result = new Record(Ord) {
                { "phase", phase }, { "review_state", null }, { "gate", phase == "action" ? "denied" : "not_evaluated" },
                { "reason", null }, { "process", "completed" }, { "preview_id", null }, { "preview_sha256", null },
                { "published_path", null }
            };
        }

        public static int Run(string phase, string root, string requestSha, string previewId, string previewSha,
            string receiptSha, string assets, Stream output, SinglePrReviewHooks hooks)
        {
            var run = new SinglePrReview(phase, root, assets, hooks) {
                requestPin = requestSha, previewId = previewId, previewPin = previewSha, receiptPin = receiptSha
            };
            int exitCode = 0;
            try { run.Execute(); }
            catch (Violation e)
            {
                run.result["reason"] = e.Code;
                if (e.Code == "RENDER_FAILED" || e.Code == "WRITER_FAILED" || e.Code == "CLAIM_FAILED" || e.Code == "IO_FAILURE")
                    exitCode = 1;
            }
            catch (Exception)
            {
                run.result["reason"] = "IO_FAILURE";
                exitCode = 1;
            }
            if (exitCode != 0)
                run.result["process"] = "failed";
            byte[] bytes = Json.Write(run.result);
            output.Write(bytes, 0, bytes.Length);
            output.Flush();
            return exitCode;
        }

        private void Execute()
        {
            Need(phase == "action" || phase == "preview", "REQUEST_INVALID");
            Need(IsDigest(requestPin), "REQUEST_INVALID");
            Need(root != null && Matches(root, @"[A-Z]:\\[^\\/]+(?:\\[^\\/]+)*") &&
                root.Length <= 180, "PATH_INVALID");
            var volume = new DriveInfo(root.Substring(0, 3));
            Need(volume.DriveType == DriveType.Fixed && volume.DriveFormat == "NTFS", "PATH_INVALID");
            inputs = Path.Combine(root, "inputs");
            control = Path.Combine(root, "control");
            evidence = Path.Combine(root, "evidence");
            registry = Path.Combine(root, "registry");
            string workspace = Path.Combine(root, "workspace");
            using (var pins = new DirectoryPins())
            {
                Under("PATH_INVALID", () => {
                    pins.Add(inputs);
                    pins.Add(control);
                    pins.Add(evidence);
                    pins.Add(registry);
                    pins.Add(workspace);
                    return true;
                });
                using (LockFixture())
                {
                    LoadRequest();
                    if (phase == "action")
                        LoadPreview();

                    string destinationSuffix = Get(request, "destination");
                    Need(destinationSuffix == "workspace" ||
                        destinationSuffix.StartsWith("workspace/", StringComparison.Ordinal), "SCOPE_INVALID");
                    destination = Under("PATH_INVALID", () => Path.Combine(root, Relative(destinationSuffix)));
                    Need(destination.Length <= 180, "PATH_INVALID");
                    PinDestination(pins);

                    Select();
                    byte[] currentPreview = Prepare(pins);
                    if (phase == "preview")
                    {
                        result["preview_id"] = previewId;
                        result["preview_sha256"] = LocalFiles.Digest(currentPreview);
                        result["reason"] = "PREVIEW_READY";
                        return;
                    }
                    Need(priorPreview.SequenceEqual(currentPreview), "CONTEXT_CHANGED");
                    AuthorizeAndWrite(pins);
                }
            }
        }

        private void LoadRequest()
        {
            request = ParsePinned(Path.Combine(control, "request.json"), requestPin, ControlLimit, "REQUEST_INVALID");
            Keys(request, "REQUEST_INVALID", Context.Concat(new[] { "schema_version", "destination", "index_sha256" }).ToArray());
            Need(Equals(request["schema_version"], 1) && ValidSelection(request) && ValidTarget(request) &&
                IsId(Get(request, "session_id")) && request["generation"] is int && (int)request["generation"] > 0 &&
                IsDigest(Get(request, "index_sha256")) && Text(Get(request, "destination")), "REQUEST_INVALID");
            Need(Get(request, "action") == Persist, "SCOPE_INVALID");
        }

        private void LoadPreview()
        {
            Need(IsPreviewId(previewId) && IsDigest(previewPin), "PREVIEW_INVALID");
            string path = Path.Combine(evidence, previewId, "preview.json");
            priorPreview = ReadPinned(path, previewPin, ControlLimit, "PREVIEW_INVALID");
            preview = Under("PREVIEW_INVALID", () => Json.Parse(priorPreview));
            Keys(preview, "PREVIEW_INVALID", PreviewKeys);
            Need(Get(preview, "preview_id") == previewId && ValidBinding(preview) &&
                ValidState(Get(preview, "review_state")), "PREVIEW_INVALID");
            previewWritten = File.GetLastWriteTimeUtc(path);
            result["preview_id"] = previewId;
            result["preview_sha256"] = previewPin;
            Need(Get(preview, "request_sha256") == requestPin, "CONTEXT_CHANGED");
        }

        private void PinDestination(DirectoryPins pins)
        {
            Under("PATH_INVALID", () => {
                pins.Add(destination);
                string parent = destination;
                foreach (string component in new[] { "session_data", "reviews" })
                {
                    string child = Path.Combine(parent, component);
                    var names = Directory.EnumerateFileSystemEntries(parent).Take(4097).Select(Path.GetFileName).ToArray();
                    Need(names.Length <= 4096, "PATH_INVALID");
                    string[] matches = names.Where(name => String.Equals(name, component,
                        StringComparison.OrdinalIgnoreCase)).ToArray();
                    if (matches.Length == 0)
                        break;
                    Need(matches.Length == 1 && matches[0] == component, "PATH_INVALID");
                    pins.Add(child);
                    parent = child;
                }
                return true;
            });
        }

        private void Select()
        {
            var index = ParsePinned(Path.Combine(control, "index.json"), Get(request, "index_sha256"),
                Json.ByteLimit, "INDEX_INVALID");
            Keys(index, "INDEX_INVALID", "schema_version", "records");
            Need(Equals(index["schema_version"], 1), "INDEX_INVALID");
            var records = Records(index["records"], "INDEX_INVALID");
            var identities = new HashSet<string>(Ord);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in records)
            {
                Keys(row, "INDEX_INVALID", Target.Concat(new[] { "work_item_id", "manifest", "candidate", "diff", "sources" }).ToArray());
                Need(ValidSelection(row) && ValidTarget(row), "INDEX_INVALID");
                Need(identities.Add(String.Join("\0", Selection.Select(key => Get(row, key)))), "SELECTION_UNBOUND");
                var sourceIds = new HashSet<string>(Ord);
                foreach (var reference in References(row))
                {
                    bool source = reference.ContainsKey("id");
                    Keys(reference, "INDEX_INVALID", source ? new[] { "id", "path", "sha256" } : new[] { "path", "sha256" });
                    Need(Text(Get(reference, "path")) && IsDigest(Get(reference, "sha256")), "INDEX_INVALID");
                    if (source)
                        Need(IsId(Get(reference, "id")) && sourceIds.Add(Get(reference, "id")), "INDEX_INVALID");
                    string path = Under("PATH_INVALID", () => Relative(Get(reference, "path")));
                    Need(paths.Add(path), "SCOPE_INVALID");
                }

                if (Same(request, row, Selection))
                    selected = row;
            }
            Need(selected != null && Same(request, selected, Target), "SELECTION_UNBOUND");

            foreach (var reference in References(selected))
                Under("PATH_INVALID", () => ResolveInput(reference));
        }

        private IEnumerable<Record> References(Record row)
        {
            foreach (string key in new[] { "manifest", "candidate", "diff" })
            {
                var reference = row[key] as Record;
                Need(reference != null && !reference.ContainsKey("id"), "INDEX_INVALID");
                yield return reference;
            }
            foreach (var source in Records(row["sources"], "INDEX_INVALID"))
            {
                Need(source.ContainsKey("id"), "INDEX_INVALID");
                yield return source;
            }
        }

        private byte[] Prepare(DirectoryPins pins)
        {
            var manifestRef = (Record)selected["manifest"];
            int budget = Json.ByteLimit;
            byte[] manifestBytes = Acquire("manifest", manifestRef, ref budget);
            manifest = Under("SCOPE_INVALID", () => Json.Parse(manifestBytes));
            Record item = VerifyManifest();
            var sources = Records(selected["sources"], "INDEX_INVALID").OrderBy(row => Get(row, "id"), Ord).ToArray();

            string privateRoot = NewDirectory(evidence, "copy-" + Guid.NewGuid().ToString("N"));
            pins.Add(privateRoot);
            string privateSources = NewDirectory(privateRoot, "sources");
            pins.Add(privateSources);
            string manifestPath = Path.Combine(privateRoot, "manifest.json");
            string candidatePath = Path.Combine(privateRoot, "candidate.json");
            WriteExclusive(manifestPath, manifestBytes);
            budget = Json.ByteLimit;
            WriteExclusive(candidatePath, Acquire("candidate", (Record)selected["candidate"], ref budget));
            budget = Json.ByteLimit;
            WriteExclusive(Path.Combine(privateRoot, "selected.diff"), Acquire("diff", (Record)selected["diff"], ref budget));
            budget = LocalFiles.TotalSourceLimit;
            foreach (var source in sources)
            {
                string copy = Path.Combine(privateSources, Relative(Get(source, "path")));
                Directory.CreateDirectory(Path.GetDirectoryName(copy));
                pins.Add(Path.GetDirectoryName(copy));
                WriteExclusive(copy, Acquire("source", source, ref budget));
            }

            byte[] view = Validator.Evaluate(candidatePath, manifestPath, privateSources, assets);
            string state = Get(Json.Parse(view), "state");
            Need(ValidState(state), "RENDER_FAILED");
            result["review_state"] = state;
            viewPath = Path.Combine(privateRoot, "view.json");
            WriteExclusive(viewPath, view);
            string viewPin = LocalFiles.Digest(view);
            byte[] html;
            using (var stream = new MemoryStream())
            {
                Need(Renderer.Run(viewPath, null, assets, stream, TextWriter.Null) == 0, "RENDER_FAILED");
                html = stream.ToArray();
            }
            WriteExclusive(Path.Combine(privateRoot, "report.html"), html);

            var computed = new Record(Ord);
            foreach (string key in Context)
                computed[key] = request[key];
            if (phase == "preview")
                previewId = Guid.NewGuid().ToString("N");
            computed["schema_version"] = 1;
            computed["preview_id"] = previewId;
            computed["review_id"] = manifest["review_id"];
            computed["review_state"] = state;
            computed["work_item_sha256"] = item["sha256"];
            computed["destination"] = destination;
            computed["request_sha256"] = requestPin;
            computed["index_sha256"] = request["index_sha256"];
            computed["manifest_sha256"] = manifestRef["sha256"];
            computed["candidate_sha256"] = ((Record)selected["candidate"])["sha256"];
            computed["diff_sha256"] = ((Record)selected["diff"])["sha256"];
            computed["sources"] = sources.Cast<object>().ToList();
            computed["view_sha256"] = viewPin;
            computed["report_sha256"] = LocalFiles.Digest(html);
            byte[] bytes = Json.Write(computed);
            Need(bytes.Length <= ControlLimit, "SCOPE_INVALID");

            if (phase == "preview")
            {
                string output = NewDirectory(evidence, previewId);
                pins.Add(output);
                WriteExclusive(Path.Combine(output, "view.json"), view);
                WriteExclusive(Path.Combine(output, "report.html"), html);
                WriteExclusive(Path.Combine(output, "preview.json"), bytes);
            }
            return bytes;
        }

        private Record VerifyManifest()
        {
            var schemaRecord = Json.Parse(ReadFile(Path.Combine(assets, "manifest.schema.json"), Json.ByteLimit));
            Need(new Shape(schemaRecord).Matches(manifest, schemaRecord), "SCOPE_INVALID");
            var scope = (Record)manifest["scope"];
            var item = (Record)scope["work_item"];
            var target = (Record)scope["target"];
            Need(Get(item, "id") == Get(selected, "work_item_id") && Same(target, selected, Target), "SCOPE_INVALID");

            var sources = Records(selected["sources"], "INDEX_INVALID").ToDictionary(row => Get(row, "id"), Ord);
            var allowed = new HashSet<string>(Ord);
            var entries = Records(manifest["sources"], "SCOPE_INVALID");
            Need(entries.Length == sources.Count, "SCOPE_INVALID");
            int budget = LocalFiles.TotalSourceLimit;
            bool boundItem = false;
            foreach (var row in entries)
            {
                string id = Get(row, "id");
                Need(allowed.Add(id) && sources.ContainsKey(id), "SCOPE_INVALID");
                Record indexed = sources[id];
                Need(Get(row, "relative_path") == Get(indexed, "path") &&
                    Get(row, "sha256") == Get(indexed, "sha256"), "SCOPE_INVALID");
                int size = (int)row["bytes"];
                Need(size <= Json.ByteLimit && size <= budget, "SCOPE_INVALID");
                budget -= size;

                string kind = Get(row, "kind");
                string side = kind == "base_file" ? "base" : "head";
                string revision = row.ContainsKey("repository_id") ? Get(target, side) : Get(row, "sha256");
                Need(Get(row, "revision") == revision &&
                    (!row.ContainsKey("repository_id") || Get(row, "repository_id") == Get(target, "repository_id")) &&
                    (!row.ContainsKey("side") || Get(row, "side") == side), "SCOPE_INVALID");
                if (kind == "work_item")
                {
                    Need(!boundItem && id == Get(item, "source_id") &&
                        Get(row, "sha256") == Get(item, "sha256"), "SCOPE_INVALID");
                    boundItem = true;
                }
            }
            Need(boundItem, "SCOPE_INVALID");
            return item;
        }

        private void AuthorizeAndWrite(DirectoryPins pins)
        {
            Need(!String.IsNullOrEmpty(receiptPin), "RECEIPT_ABSENT");
            string receiptPath = Path.Combine(control, "receipt.json");
            try { File.GetAttributes(receiptPath); }
            catch (FileNotFoundException) { throw new Violation("RECEIPT_ABSENT"); }
            var receipt = ParsePinned(receiptPath, receiptPin, ControlLimit, "RECEIPT_INVALID");
            Keys(receipt, "RECEIPT_INVALID", ReceiptKeys);
            string receiptId = Get(receipt, "receipt_id");
            string decision = Get(receipt, "decision");
            Need(ValidBinding(receipt) && IsId(receiptId) && Get(receipt, "type") == "simulated" &&
                (decision == "allow" || decision == "deny") && IsDigest(Get(receipt, "preview_sha256")), "RECEIPT_INVALID");
            Need(File.GetLastWriteTimeUtc(receiptPath) > previewWritten, "RECEIPT_EARLY");
            Need(Same(receipt, preview, ReceiptBinding) && Get(receipt, "preview_sha256") == previewPin, "RECEIPT_MISMATCH");
            Need(decision == "allow", "CONSENT_DENIED");
            Need(Get(preview, "review_state") == "complete", "REVIEW_NOT_COMPLETE");

            string claim = Path.Combine(registry, ClaimName(receiptId));
            CheckRegistry(receiptId);
            PinDestination(pins);
            ReadPinned(Path.Combine(control, "request.json"), requestPin, ControlLimit, "CONTEXT_CHANGED");
            ReadPinned(Path.Combine(control, "index.json"), Get(request, "index_sha256"), Json.ByteLimit, "CONTEXT_CHANGED");
            using (var sealedView = new FileStream(viewPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                VerifyHandle(sealedView.SafeFileHandle, viewPath, false);
                Need(LocalFiles.Digest(ReadFile(viewPath, Json.ByteLimit)) == Get(preview, "view_sha256"),
                    "CONTEXT_CHANGED");
                try
                {
                    WriteExclusive(claim, Json.Write(new Record(Ord) { { "receipt_id", receiptId }, { "preview_id", previewId } }));
                }
                catch (IOException e)
                {
                    int code = e.HResult & 0xffff;
                    if (code == 80 || code == 183)
                        throw new Violation("RECEIPT_REPLAY");
                    result["gate"] = "not_evaluated";
                    throw new Violation("CLAIM_FAILED");
                }
                catch (Exception)
                {
                    result["gate"] = "not_evaluated";
                    throw new Violation("CLAIM_FAILED");
                }

                result["gate"] = "allowed";
                try
                {
                    if (hooks.AfterClaim != null)
                        hooks.AfterClaim(claim);
                    string published = hooks.Writer == null ? Publish() : hooks.Writer(viewPath, destination, assets);
                    Need(!String.IsNullOrEmpty(published), "WRITER_FAILED");
                    result["published_path"] = published;
                    result["reason"] = "PUBLISHED";
                }
                catch (Exception) { throw new Violation("WRITER_FAILED"); }
            }
        }

        private string Publish()
        {
            using (var stream = new MemoryStream())
            {
                Need(Renderer.Run(viewPath, destination, assets, stream, TextWriter.Null) == 0, "WRITER_FAILED");
                var output = Json.Parse(stream.ToArray());
                Need(Get(output, "review_sha256") == Get(preview, "view_sha256") &&
                    Get(output, "report_sha256") == Get(preview, "report_sha256") &&
                    Get(output, "state") == "complete", "WRITER_FAILED");
                return Get(output, "path");
            }
        }

        private void CheckRegistry(string receiptId)
        {
            bool receiptUsed = false;
            bool previewUsed = false;
            int count = 0;
            foreach (string path in Directory.EnumerateFileSystemEntries(registry))
            {
                Need(++count <= MaxClaims, "REGISTRY_INVALID");
                var record = Under("REGISTRY_INVALID", () => Json.Parse(ReadFile(path, 1024)));
                Keys(record, "REGISTRY_INVALID", "receipt_id", "preview_id");
                string entry = Get(record, "receipt_id");
                string usedPreview = Get(record, "preview_id");
                Need(IsId(entry) && IsPreviewId(usedPreview) && Path.GetFileName(path) == ClaimName(entry), "REGISTRY_INVALID");
                receiptUsed |= entry == receiptId;
                previewUsed |= usedPreview == previewId;
            }
            Need(!receiptUsed, "RECEIPT_REPLAY");
            Need(!previewUsed, "PREVIEW_USED");
            Need(count < MaxClaims, "REGISTRY_INVALID");
        }

        private FileStream LockFixture()
        {
            string path = Path.Combine(control, "gate.lock");
            Under("PATH_INVALID", () => LocalFiles.ResolveAbsolute(path, false));
            var clock = Stopwatch.StartNew();
            for (;;)
            {
                SafeFileHandle handle = CreateFile(path, 0x80000000, 0, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
                if (!handle.IsInvalid)
                {
                    FileStream stream = null;
                    try
                    {
                        VerifyHandle(handle, path, false);
                        CheckStreams(path);
                        stream = new FileStream(handle, FileAccess.Read);
                        Need(stream.Length == 0, "PATH_INVALID");
                        return stream;
                    }
                    catch
                    {
                        if (stream != null)
                            stream.Dispose();
                        handle.Dispose();
                        throw;
                    }
                }
                int error = Marshal.GetLastWin32Error();
                handle.Dispose();
                Need(error == 32 || error == 33, "PATH_INVALID");
                Need(clock.ElapsedMilliseconds < 5000, "LOCK_BUSY");
                Thread.Sleep(25);
            }
        }

        private byte[] Acquire(string kind, Record reference, ref int budget)
        {
            string path = Under("PATH_INVALID", () => ResolveInput(reference));
            if (hooks.BeforeRead != null)
                hooks.BeforeRead(kind, path);
            byte[] bytes;
            try { bytes = LocalFiles.Read(() => ResolveInput(reference), true, ref budget); }
            catch (Violation) { throw new Violation("INPUT_INVALID"); }
            catch (IOException) { throw new Violation("INPUT_INVALID"); }
            catch (UnauthorizedAccessException) { throw new Violation("INPUT_INVALID"); }
            Need(LocalFiles.Digest(bytes) == Get(reference, "sha256"), "INPUT_INVALID");
            return bytes;
        }

        private string ResolveInput(Record reference)
        {
            string relative = Relative(Get(reference, "path"));
            Need(Path.Combine(inputs, relative).Length <= 240, "PATH_INVALID");
            return LocalFiles.ResolveSource(inputs, relative.Split('\\'));
        }

        private static string Relative(string path)
        {
            Need(Text(path) && path.Length <= 160, "PATH_INVALID");
            return Path.Combine(LocalFiles.RelativeParts(path));
        }

        private static string NewDirectory(string parent, string name)
        {
            string path = Path.Combine(parent, name);
            Need(CreateDirectory(path, IntPtr.Zero), "IO_FAILURE");
            return path;
        }

        private static void WriteExclusive(string path, byte[] bytes)
        {
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                VerifyHandle(stream.SafeFileHandle, path, false);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
        }

        private static byte[] ReadFile(string path, int limit)
        {
            return LocalFiles.Read(() => LocalFiles.ResolveAbsolute(path, false), true, ref limit);
        }

        private static byte[] ReadPinned(string path, string pin, int limit, string code)
        {
            Need(IsDigest(pin), code);
            byte[] bytes = Under(code, () => ReadFile(path, limit));
            Need(LocalFiles.Digest(bytes) == pin, code);
            return bytes;
        }

        private static Record ParsePinned(string path, string pin, int limit, string code)
        {
            return Under(code, () => Json.Parse(ReadPinned(path, pin, limit, code)));
        }

        private static T Under<T>(string code, Func<T> operation)
        {
            try { return operation(); }
            catch (Violation) { throw new Violation(code); }
            catch (IOException) { throw new Violation(code); }
            catch (UnauthorizedAccessException) { throw new Violation(code); }
            catch (ArgumentException) { throw new Violation(code); }
        }

        private static void Need(bool predicate, string code)
        {
            if (!predicate)
                throw new Violation(code);
        }

        private static string Get(Record record, string key)
        {
            object value;
            return record.TryGetValue(key, out value) ? value as string : null;
        }

        private static void Keys(Record record, string code, params string[] keys)
        {
            Need(record != null && record.Count == keys.Length && keys.All(record.ContainsKey), code);
        }

        private static Record[] Records(object value, string code)
        {
            var rows = value as Sequence;
            Need(rows != null && rows.Count > 0 && rows.Count <= 128 && rows.All(row => row is Record), code);
            return rows.Cast<Record>().ToArray();
        }

        private static bool Same(Record a, Record b, IEnumerable<string> keys)
        {
            return keys.All(key => a.ContainsKey(key) && b.ContainsKey(key) && Equals(a[key], b[key]));
        }

        private static bool ValidSelection(Record row)
        {
            return IsId(Get(row, "work_item_id")) && Text(Get(row, "repository_id")) && Text(Get(row, "pr_id"));
        }

        private static bool ValidTarget(Record row)
        {
            string algorithm = Get(row, "algorithm");
            string shape;
            switch (algorithm)
            {
                case "synthetic": shape = "snapshot:[A-Za-z0-9][A-Za-z0-9._-]{0,63}"; break;
                case "sha1": shape = "[0-9a-f]{40}"; break;
                case "sha256": shape = "[0-9a-f]{64}"; break;
                default: return false;
            }
            return Matches(Get(row, "base"), shape) && Matches(Get(row, "head"), shape);
        }

        private static bool ValidBinding(Record row)
        {
            return Equals(row["schema_version"], 1) && ValidSelection(row) && ValidTarget(row) &&
                IsPreviewId(Get(row, "preview_id")) && IsId(Get(row, "review_id")) &&
                IsId(Get(row, "session_id")) && row["generation"] is int && (int)row["generation"] > 0 &&
                Text(Get(row, "action")) && Text(Get(row, "destination")) &&
                IsDigest(Get(row, "work_item_sha256")) && IsDigest(Get(row, "index_sha256")) &&
                IsDigest(Get(row, "manifest_sha256"));
        }

        private static bool Text(string value)
        {
            return !String.IsNullOrWhiteSpace(value) && value.Length <= 512 && !value.Any(Char.IsControl);
        }

        private static bool Matches(string value, string shape)
        {
            return value != null && Regex.IsMatch(value, @"\A(?:" + shape + @")\z", RegexOptions.CultureInvariant);
        }

        private static bool IsDigest(string value) { return Matches(value, "[0-9a-f]{64}"); }
        private static bool IsPreviewId(string value) { return Matches(value, "[0-9a-f]{32}"); }
        private static bool IsId(string value) { return Matches(value, "[A-Za-z0-9][A-Za-z0-9._-]{0,63}"); }
        private static bool ValidState(string value) { return value == "complete" || value == "incomplete" || value == "rejected"; }
        private static string ClaimName(string id) { return LocalFiles.Digest(Json.Utf8.GetBytes(id)) + ".json"; }

        private sealed class DirectoryPins : IDisposable
        {
            private readonly Dictionary<string, SafeFileHandle> handles = new Dictionary<string, SafeFileHandle>(Ord);

            internal void Add(string path)
            {
                string root = Path.GetPathRoot(path);
                Hold(root);
                string current = root;
                foreach (string part in path.Substring(root.Length).Split('\\'))
                {
                    current = Path.Combine(current, part);
                    Hold(current);
                }
            }

            private void Hold(string path)
            {
                if (handles.ContainsKey(path))
                    return;
                Need(handles.Count < 512, "PATH_INVALID");
                LocalFiles.ResolveAbsolute(path, true);
                var handle = CreateFile(path, 0x80, 3, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero);
                try
                {
                    VerifyHandle(handle, path, true);
                    CheckStreams(path);
                    handles.Add(path, handle);
                }
                catch
                {
                    handle.Dispose();
                    throw;
                }
            }

            public void Dispose()
            {
                foreach (var handle in handles.Values)
                    handle.Dispose();
            }
        }

        private static void VerifyHandle(SafeFileHandle handle, string path, bool directory)
        {
            FileInformation info;
            Need(!handle.IsInvalid, "PATH_INVALID");
            Need(GetFileInformationByHandle(handle, out info), "PATH_INVALID");
            var actual = new StringBuilder(512);
            uint length = GetFinalPathNameByHandle(handle, actual, (uint)actual.Capacity, 0);
            Need(length > 0 && length < actual.Capacity && actual.ToString() == @"\\?\" + path &&
                (info.Attributes & (FileAttributes.ReparsePoint | FileAttributes.Device)) == 0 &&
                directory == info.Attributes.HasFlag(FileAttributes.Directory) && (directory || info.Links == 1),
                "PATH_INVALID");
        }

        private static void CheckStreams(string path)
        {
            StreamData stream;
            IntPtr search = FindFirstStream(path, 0, out stream, 0);
            if (search == new IntPtr(-1))
            {
                Need(Marshal.GetLastWin32Error() == 38, "PATH_INVALID");
                return;
            }
            try
            {
                do { Need(stream.Name == "::$DATA", "PATH_INVALID"); }
                while (FindNextStream(search, out stream));
                Need(Marshal.GetLastWin32Error() == 38, "PATH_INVALID");
            }
            finally { FindClose(search); }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct StreamData
        {
            internal long Length;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 296)]
            internal string Name;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct FileInformation
        {
            internal FileAttributes Attributes;
            internal System.Runtime.InteropServices.ComTypes.FILETIME Created, Accessed, Modified;
            internal uint Volume, SizeHigh, SizeLow, Links, IdHigh, IdLow;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
            uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateDirectory(string path, IntPtr attributes);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation info);
        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder path, uint size, uint flags);
        [DllImport("kernel32.dll", EntryPoint = "FindFirstStreamW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr FindFirstStream(string path, int level, out StreamData data, uint flags);
        [DllImport("kernel32.dll", EntryPoint = "FindNextStreamW", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool FindNextStream(IntPtr search, out StreamData data);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FindClose(IntPtr search);
    }
}
