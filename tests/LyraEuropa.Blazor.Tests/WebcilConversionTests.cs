using System.Diagnostics;
using System.Xml.Linq;
using LyraEuropa.Blazor.Tests.Guards;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The <c>_LyraEuropaDropStaleWebcil</c> target of the shipped <c>buildTransitive/LyraEuropa.Blazor.targets</c>, run by
/// MSBuild: the WebAssembly conversions of the library and the marker of the trimming are dropped when a file of the
/// library has another date or another path than the one they were made from. The shipped file is imported as written by
/// a throwaway project, which stands for a consumer with conversions already made; that the SDK really has the targets it
/// hooks is checked on the showcase. Nothing is compiled or published here, so the conversion and the trimming the SDK
/// runs afterwards are not covered.
/// </summary>
public sealed class WebcilConversionTests : IDisposable
{
    private const string TargetName = "_LyraEuropaDropStaleWebcil";

    private static readonly string[] SdkTargets =
        ["_ConvertBuildDllsToWebcil", "_ResolveWasmOutputs", "ProcessPublishFilesForWasm"];

    private static readonly string PackageTargets = Path.Combine(
        RepositoryScan.Root, "src", "LyraEuropa.Blazor", "buildTransitive", "LyraEuropa.Blazor.targets");

    private static readonly string[] Conversions =
    [
        "obj/webcil/LyraEuropa.Blazor.wasm",
        "obj/webcil/publish/LyraEuropa.Blazor.wasm",
        "obj/webcil/fr/LyraEuropa.Blazor.resources.wasm",
        "obj/linked/Link.semaphore"
    ];

    private static readonly string[] OtherFiles =
        ["obj/webcil/zz-other.wasm", "obj/linked/LyraEuropa.Blazor.dll", "obj/LyraEuropa.Blazor.wasm"];

    // Newer than every date the library gets below, as a conversion of the former version is.
    private static readonly DateTime Converted = new(2021, 1, 2, 0, 0, 0, DateTimeKind.Utc);

    private readonly string folder = Directory.CreateTempSubdirectory("zz-lyra-webcil-").FullName;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [InlineData("_ConvertBuildDllsToWebcil")]
    [InlineData("_ResolveWasmOutputs")]
    [InlineData("ProcessPublishFilesForWasm")]
    public async Task Conversions_are_dropped_when_a_file_of_the_library_changes_and_kept_otherwise(string sdkTarget)
    {
        // The files of a package are older than the conversions they replace: only an older date shows the defect.
        var library = Write("first/LyraEuropa.Blazor.dll", new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        Write("second/LyraEuropa.Blazor.dll", File.GetLastWriteTimeUtc(library));
        WriteConsumerProject();
        await RunTargetAsync(sdkTarget, "first");
        foreach (var file in Conversions.Concat(OtherFiles))
        {
            Write(file, Converted);
        }

        await RunTargetAsync(sdkTarget, "first");
        Assert.Equal(Conversions, Conversions.Where(Exists));

        // Same path, older date: an upgrade restored over the same folder, or a rebuilt project reference.
        File.SetLastWriteTimeUtc(library, new DateTime(2019, 1, 2, 0, 0, 0, DateTimeKind.Utc));
        await RunTargetAsync(sdkTarget, "first");
        Assert.DoesNotContain(Conversions, Exists);

        foreach (var file in Conversions)
        {
            Write(file, Converted);
        }

        // Same date, another path: another version of the package.
        File.SetLastWriteTimeUtc(library, File.GetLastWriteTimeUtc(Path.Combine(folder, "second", "LyraEuropa.Blazor.dll")));
        await RunTargetAsync(sdkTarget, "second");
        Assert.DoesNotContain(Conversions, Exists);
        Assert.Equal(OtherFiles, OtherFiles.Where(Exists));
    }

    // Two of them are private targets of the SDK: MSBuild says nothing when BeforeTargets names a target that no longer
    // exists, and the conversions of a former assembly would ship again.
    [Fact]
    public async Task The_targets_of_the_sdk_it_runs_before_exist()
    {
        var target = Assert.Single(
            XDocument.Load(PackageTargets).Root!.Elements("Target"),
            element => element.Attribute("Name")?.Value == TargetName);
        var consumer = Path.Combine(
            RepositoryScan.Root, "site", "LyraEuropa.Blazor.Showcase", "LyraEuropa.Blazor.Showcase.csproj");

        var targets = (await MSBuildAsync(consumer, "-targets")).Split('\n', StringSplitOptions.TrimEntries);

        Assert.Equal(SdkTargets, target.Attribute("BeforeTargets")!.Value.Split(';'));
        Assert.All(SdkTargets, hook => Assert.Contains(hook, targets));
    }

    private void WriteConsumerProject() => new XDocument(
        new XElement("Project",
            new XElement("PropertyGroup",
                new XElement("IntermediateOutputPath", "obj/"),
                new XElement("_WasmEnableWebcil", "true")),
            new XElement("ItemGroup",
                new XElement("ReferenceCopyLocalPaths", new XAttribute("Include", "$(ZzLibraryFolder)/LyraEuropa.Blazor.dll"))),
            new XElement("Import", new XAttribute("Project", PackageTargets)),
            new XElement("Target", new XAttribute("Name", "ResolveAssemblyReferences")),
            SdkTargets.Select(name => new XElement("Target", new XAttribute("Name", name)))))
        .Save(Path.Combine(folder, "zz.proj"));

    private Task<string> RunTargetAsync(string target, string libraryFolder) =>
        MSBuildAsync(Path.Combine(folder, "zz.proj"), $"-target:{target}", $"-property:ZzLibraryFolder={libraryFolder}");

    private static async Task<string> MSBuildAsync(string project, params string[] arguments)
    {
        var host = DotnetHost();
        var start = new ProcessStartInfo(host)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in (string[])["msbuild", project, "-nologo", "-nodeReuse:false", .. arguments])
        {
            start.ArgumentList.Add(argument);
        }

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"{host} does not start.");
        var output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        var errors = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);
        Assert.True(process.ExitCode == 0,
            $"MSBuild failed (exit code {process.ExitCode}), run by '{host}'. This host must hold an SDK that global.json accepts; "
            + $"DOTNET_HOST_PATH or DOTNET_ROOT names another one.\n{await output}\n{await errors}");
        return await output;
    }

    // The dotnet that runs this test, not the first of the PATH: a machine may have several, and only that one is sure to
    // hold the SDK of global.json. The CLI names itself in DOTNET_HOST_PATH; DOTNET_ROOT names its folder.
    private static string DotnetHost()
    {
        var root = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        string?[] hosts =
        [
            Environment.GetEnvironmentVariable("DOTNET_HOST_PATH"),
            string.IsNullOrEmpty(root) ? null : Path.Combine(root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet")
        ];
        return hosts.FirstOrDefault(File.Exists) ?? "dotnet";
    }

    private bool Exists(string relativePath) => File.Exists(Path.Combine(folder, relativePath));

    private string Write(string relativePath, DateTime lastWriteTime)
    {
        var path = Path.Combine(folder, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "zz");
        File.SetLastWriteTimeUtc(path, lastWriteTime);
        return path;
    }
}
