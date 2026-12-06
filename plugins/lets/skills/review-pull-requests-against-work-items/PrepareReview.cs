using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

public sealed class PrepareReview : Task
{
    private static readonly string[] BuildInputs =
    {
        "ReviewConsole.csproj", "ReviewNuGet.Config", "ReviewConsole.cs",
        "ReviewValidation.cs", "ReviewRendering.cs", "ReviewBatch.cs", "BatchReport.cs"
    };
    private static readonly string[] Artifacts =
    {
        "ReviewConsole.dll", "ReviewConsole.deps.json", "ReviewConsole.runtimeconfig.json"
    };
    private const string Receipt = "review-build.sha256";
    private const string Configuration = "Release";
    private static readonly string[] DisabledImports =
    {
        "ImportDirectoryBuildProps", "ImportDirectoryBuildTargets", "ImportDirectoryPackagesProps",
        "ImportUserLocationsByWildcardBeforeMicrosoftCommonProps", "ImportUserLocationsByWildcardAfterMicrosoftCommonProps",
        "ImportUserLocationsByWildcardBeforeMicrosoftCommonTargets", "ImportUserLocationsByWildcardAfterMicrosoftCommonTargets",
        "ImportUserLocationsByWildcardBeforeMicrosoftCSharpTargets", "ImportUserLocationsByWildcardAfterMicrosoftCSharpTargets",
        "MSBuildEnableWorkloadResolver"
    };

    [Required] public string SourceRoot { get; set; }
    [Required] public string BuildRoot { get; set; }
    [Required] public string Workspace { get; set; }
    [Required] public string SdkPath { get; set; }
    [Required] public string SdkScratch { get; set; }
    [Output] public string AssemblyPath { get; set; }

    public override bool Execute()
    {
        try
        {
            Prepare();
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            Log.LogError("LETS_BUILD_DENIED Access to the approved sources or build location was denied.");
        }
        catch (IOException)
        {
            Log.LogError("LETS_BUILD_IO The build location, sources or stored artifacts could not be verified. No assembly was selected.");
        }
        catch (Win32Exception)
        {
            Log.LogError("LETS_BUILD_START The installed MSBuild process could not start.");
        }
        catch (ArgumentException)
        {
            Log.LogError("LETS_BUILD_LOCATION Supply existing canonical local directories outside the installation and workspace.");
        }
        catch (InvalidOperationException failure)
        {
            Log.LogError(failure.Message);
        }
        return false;
    }

    private void Prepare()
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT)
            throw new InvalidOperationException("LETS_BUILD_HOST This Review toolchain is configured for Windows.");

        string source = LocalDirectory(SourceRoot);
        string plugin = LocalDirectory(Path.GetFullPath(Path.Combine(source, "..", "..")));
        string workspace = LocalDirectory(Workspace);
        string root = LocalDirectory(BuildRoot);
        if (Overlaps(root, plugin) || Overlaps(root, workspace))
            throw new ArgumentException();
        string scratch = LocalDirectory(SdkScratch);
        if (Overlaps(scratch, plugin) || Overlaps(scratch, workspace) ||
            !String.Equals(scratch, LocalDirectory(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("LETS_BUILD_TEMP The SDK scratch directory could not be verified.");

        string sdkPath = LocalDirectory(SdkPath);
        string sdk = Path.GetFileName(sdkPath);
        var sdkVersion = Regex.Match(sdk, @"\A(10|8)\.0\.[0-9]+\z");
        if (!sdkVersion.Success)
            throw new InvalidOperationException("LETS_BUILD_SDK Select an installed stable .NET 10 or .NET 8 SDK.");
        string major = sdkVersion.Groups[1].Value;
        string target = "net" + major + ".0";

        // Copy the same bytes whose hashes identify the build. The installed snapshot stays read-only.
        var inputs = BuildInputs.ToDictionary(name => name, name => ReadRegular(Path.Combine(source, name)));
        byte[] manifest = ReadRegular(Path.Combine(plugin, "plugin.json"));
        var versions = Regex.Matches(Encoding.UTF8.GetString(manifest), @"""version""\s*:\s*""([0-9]+\.[0-9]+\.[0-9]+)""");
        if (versions.Count != 1)
            throw new InvalidOperationException("LETS_BUILD_VERSION The installed LETS manifest must declare one stable version.");
        string pluginVersion = versions[0].Groups[1].Value;
        string identity = String.Join("\n", new[]
        {
            "sdk=" + sdkPath, "target=" + target, "configuration=" + Configuration,
            "manifest=" + Digest(manifest),
            "adapter=" + Digest(ReadRegular(Path.Combine(source, "PrepareReview.proj"))),
            "task=" + Digest(ReadRegular(Path.Combine(source, "PrepareReview.cs")))
        }.Concat(BuildInputs.Select(name => name + "=" + Digest(inputs[name]))));

        string slot = Path.Combine(root, "review-" + Digest(Encoding.UTF8.GetBytes(identity)));
        using (Lock(slot + ".lock"))
        {
            if (!Exists(slot))
                FirstBuild(root, slot, inputs, identity, pluginVersion, sdkPath, scratch);
            else
                Reuse(root, slot, identity, pluginVersion, sdkPath, scratch);
            AssemblyPath = Path.Combine(slot, Artifacts[0]);
        }
    }

    private void FirstBuild(string root, string slot, Dictionary<string, byte[]> inputs, string identity,
                            string pluginVersion, string sdkPath, string scratch)
    {
        string stage = Path.Combine(root, "build-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        foreach (var input in inputs)
            File.WriteAllBytes(Path.Combine(stage, input.Key), input.Value);

        Build(stage, pluginVersion, sdkPath, scratch, true);
        string output = Path.Combine(stage, "output");
        string details = DescribeOutput(output, false);
        string pending = Path.Combine(root, "publish-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(pending);
        foreach (string artifact in Artifacts)
            File.Copy(Path.Combine(output, artifact), Path.Combine(pending, artifact));
        if (DescribeOutput(pending, false) != details)
            throw IntegrityFailure();
        File.WriteAllText(Path.Combine(pending, Receipt), DescribeBuild(stage, identity, details), new UTF8Encoding(false));
        Directory.Move(pending, slot);
    }

    private void Reuse(string root, string slot, string identity, string pluginVersion, string sdkPath, string scratch)
    {
        string details = DescribeOutput(slot, true);
        string receipt = Encoding.UTF8.GetString(ReadRegular(Path.Combine(slot, Receipt)));
        var stageName = Regex.Match(receipt, @"\Astaging=(build-[a-f0-9]{32})\n");
        if (!stageName.Success)
            throw IntegrityFailure();
        string stage = LocalDirectory(Path.Combine(root, stageName.Groups[1].Value));
        if (DescribeBuild(stage, identity, details) != receipt)
            throw IntegrityFailure();
        Build(stage, pluginVersion, sdkPath, scratch, false);
        if (DescribeBuild(stage, identity, details) != receipt)
            throw IntegrityFailure();
    }

    private void Build(string stage, string pluginVersion, string sdkPath, string scratch, bool restore)
    {
        string dotnet = Path.GetFullPath(Path.Combine(sdkPath, "..", "..", "dotnet.exe"));
        string msbuild = Path.Combine(sdkPath, "MSBuild.dll");
        RequireRegular(dotnet);
        RequireRegular(msbuild);
        string[] args =
        {
            msbuild, Path.Combine(stage, "ReviewConsole.csproj"),
            "-noAutoResponse", "-nologo", "-nr:false", "-m:1", "-verbosity:normal", "-target:Build",
            "-property:ReviewSdkMajor=" + Path.GetFileName(sdkPath).Split('.')[0],
            "-property:ReviewPluginVersion=" + pluginVersion, "-property:Configuration=" + Configuration,
            "-property:ReviewSdkVersion=" + Path.GetFileName(sdkPath),
            "-property:OutDir=" + Path.Combine(stage, "output"),
            "-property:RestorePackagesPath=" + Path.Combine(stage, "packages"),
            "-property:MSBuildUserExtensionsPath=" + Path.Combine(stage, "msbuild-user")
        };
        IEnumerable<string> command = args.Concat(DisabledImports.Select(name => "-property:" + name + "=false"));
        if (restore)
            command = command.Concat(new[] { "-restore" });
        var start = new ProcessStartInfo
        {
            FileName = dotnet,
            // These fixed switches and validated Windows paths contain no quotes or trailing separators.
            Arguments = String.Join(" ", command.Select(arg => "\"" + arg + "\"")),
            WorkingDirectory = stage,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        // The build gets the installed SDK, Windows root and approved scratch, without profile settings.
        start.Environment.Clear();
        start.Environment["SystemRoot"] = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string profile = Path.Combine(stage, "msbuild-user");
        start.Environment["ProgramData"] = profile;
        start.Environment["ProgramFiles"] = profile;
        start.Environment["ProgramFiles(x86)"] = profile;
        start.Environment["APPDATA"] = profile;
        start.Environment["LOCALAPPDATA"] = profile;
        start.Environment["DOTNET_CLI_HOME"] = profile;
        start.Environment["MSBuildSDKsPath"] = Path.Combine(sdkPath, "Sdks");
        start.Environment["TEMP"] = scratch;
        start.Environment["TMP"] = scratch;
        using (var process = Process.Start(start))
        {
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                Log.LogMessage(MessageImportance.High, "{0}", stdout.Result + stderr.Result);
                throw new InvalidOperationException("LETS_BUILD_FAILED MSBuild did not complete. No assembly was selected.");
            }
            Log.LogMessage(MessageImportance.Normal, "{0}", stdout.Result + stderr.Result);
        }
    }

    private static string DescribeBuild(string stage, string identity, string details)
    {
        return "staging=" + Path.GetFileName(stage) + "\n" + identity + "\n" +
               "inputs=" + Digest(Encoding.UTF8.GetBytes(String.Join("\n", WorkFiles(stage, "")))) + "\n" + details;
    }

    private static IEnumerable<string> WorkFiles(string root, string prefix)
    {
        foreach (string path in Directory.EnumerateFileSystemEntries(root).OrderBy(p => p, StringComparer.Ordinal))
        {
            var attributes = File.GetAttributes(path);
            if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.Device)) != 0)
                throw IntegrityFailure();
            string relative = prefix + Path.GetFileName(path);
            if ((attributes & FileAttributes.Directory) == 0)
                yield return relative + "=" + Digest(ReadRegular(path));
            else
                foreach (string file in WorkFiles(path, relative + "/"))
                    yield return file;
        }
    }

    private static string DescribeOutput(string directory, bool sealedOutput)
    {
        LocalDirectory(directory);
        string[] inventory = sealedOutput ? Artifacts.Concat(new[] { Receipt }).ToArray() : Artifacts;
        if (!new HashSet<string>(Directory.EnumerateFileSystemEntries(directory).Select(Path.GetFileName),
                                 StringComparer.Ordinal).SetEquals(inventory))
            throw new InvalidOperationException("LETS_BUILD_INTEGRITY The Review output inventory is unexpected.");
        return String.Join("\n", Artifacts.Select(name =>
            name + "=" + Digest(ReadRegular(Path.Combine(directory, name))))) + "\n";
    }

    private static InvalidOperationException IntegrityFailure()
    {
        return new InvalidOperationException("LETS_BUILD_INTEGRITY Stored Review artifacts or build inputs failed verification.");
    }

    private static FileStream Lock(string path)
    {
        for (int attempt = 0; ; attempt++)
        {
            if (Exists(path))
                RequireRegular(path);
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException failure) when ((failure.HResult & 0xffff) == 32)
            {
                if (attempt == 119)
                    throw new InvalidOperationException("LETS_BUILD_BUSY Another Review build still holds the lock.");
                Thread.Sleep(250);
            }
        }
    }

    private static string LocalDirectory(string value)
    {
        string path = value.TrimEnd('\\', '/');
        if (path.Length < 4 || path[1] != ':' || path[2] != '\\' ||
            path.Substring(2).IndexOfAny(new[] { '/', ':', ';', ',' }) >= 0 ||
            !String.Equals(path, Path.GetFullPath(path), StringComparison.OrdinalIgnoreCase) ||
            new DriveInfo(path.Substring(0, 3)).DriveType != DriveType.Fixed)
            throw new ArgumentException();

        for (var directory = new DirectoryInfo(path); directory.Parent != null; directory = directory.Parent)
        {
            // Match an actual directory name so a Windows short name cannot bypass separation.
            if (!directory.Exists || (directory.Attributes & FileAttributes.ReparsePoint) != 0 ||
                !directory.Parent.EnumerateDirectories(directory.Name)
                    .Any(entry => String.Equals(entry.Name, directory.Name, StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException();
        }
        return path;
    }

    private static bool Overlaps(string left, string right)
    {
        return (left + "\\").StartsWith(right + "\\", StringComparison.OrdinalIgnoreCase) ||
               (right + "\\").StartsWith(left + "\\", StringComparison.OrdinalIgnoreCase);
    }

    private static bool Exists(string path)
    {
        try { File.GetAttributes(path); return true; }
        catch (FileNotFoundException) { return false; }
    }

    private static byte[] ReadRegular(string path)
    {
        RequireRegular(path);
        return File.ReadAllBytes(path);
    }

    private static void RequireRegular(string path)
    {
        if ((File.GetAttributes(path) & (FileAttributes.Directory | FileAttributes.ReparsePoint | FileAttributes.Device)) != 0)
            throw new IOException("Expected an ordinary file.");
    }

    private static string Digest(byte[] bytes)
    {
        using (var algorithm = SHA256.Create())
            return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }
}
