using Microsoft.CodeAnalysis.Text;

namespace LyraEuropa.Analyzers.Tests;

public sealed class LyraEuropaConventionAnalyzerTests
{
    [Fact]
    public async Task Gen001_DetectsDirectContextButAllowsUnitOfWork()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            class AppDbContext { }
            class Service(AppDbContext context) { }
            class UnitOfWork(AppDbContext context) { }
            """);
        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "GEN001");
    }

    [Fact]
    public async Task Gen002_DetectsServiceContextButAllowsCanonicalDataTypes()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            interface IUnitOfWork { object Context { get; } }
            class Service { void Run(IUnitOfWork unit) { _ = unit.Context; } }
            class CleanupJob { void Run(IUnitOfWork unit) { _ = unit.Context; } }
            class BlobStorage { void Run(IUnitOfWork unit) { _ = unit.Context; } }
            class AuditLogger { void Run(IUnitOfWork unit) { _ = unit.Context; } }
            """);
        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "GEN002");
    }

    [Fact]
    public async Task Gen003_UsesTheBclSymbolAndCoversQualifiedAndAliasedClocks()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using Clock = System.DateTime;
            class DateTime { public static int UtcNow => 0; }
            class Service
            {
                object A() => System.DateTime.UtcNow;
                object B() => Clock.Now;
                object C() => DateTime.UtcNow;
            }
            """);
        Assert.Equal(2, diagnostics.Count(diagnostic => diagnostic.Id == "GEN003"));
    }

    [Fact]
    public async Task Gen004_RecognizesOnlyRealRazorCodeBlocksOutsideComments()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync(
            "class Fixture { }",
            ("Unsafe.razor", "<p>Text</p>\n@code { private int value; }"),
            ("Safe.razor", "@*\n@code { ignored }\n*@\n<p>@codependent</p>"));
        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "GEN004");
        Assert.EndsWith("Unsafe.razor", diagnostics.Single(diagnostic => diagnostic.Id == "GEN004").Location.SourceTree?.FilePath ?? diagnostics.Single(diagnostic => diagnostic.Id == "GEN004").Location.GetLineSpan().Path, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gen004_RecognizesFunctionsBlocksAndDirectivesAfterMarkupWithTheirSpans()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync(
            "class Fixture { }",
            ("Functions.razor", "<p>Text</p>\n  @functions { private int value; }"),
            ("Inline.razor", "<p>Text</p> @* note *@ @code { private int value; }"),
            ("Text.razor", "<a href=\"mailto:a@code.org\">a@code.org</a>\n<p>@codeValue @functionsCount @@code</p>\n@* <p></p> @functions { } *@"));
        var gen004 = diagnostics.Where(diagnostic => diagnostic.Id == "GEN004")
            .ToDictionary(diagnostic => Path.GetFileName(diagnostic.Location.GetLineSpan().Path), diagnostic => diagnostic.Location);
        Assert.Equal(["Functions.razor", "Inline.razor"], gen004.Keys.Order(StringComparer.Ordinal));

        var functions = gen004["Functions.razor"];
        Assert.Equal(new TextSpan(14, "@functions".Length), functions.SourceSpan);
        Assert.Equal(new LinePositionSpan(new LinePosition(1, 2), new LinePosition(1, 12)), functions.GetLineSpan().Span);

        var inline = gen004["Inline.razor"];
        Assert.Equal(new TextSpan(23, "@code".Length), inline.SourceSpan);
        Assert.Equal(new LinePositionSpan(new LinePosition(0, 23), new LinePosition(0, 28)), inline.GetLineSpan().Span);
    }

    [Fact]
    public async Task Gen005_UsesEfAndLinqSymbolsInsteadOfHomonymousMethods()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using System;
            using System.Linq;
            using Microsoft.EntityFrameworkCore;
            namespace Microsoft.EntityFrameworkCore
            {
                static class EfExtensions { public static IQueryable<T> Include<T>(this IQueryable<T> source, Func<T, object> path) => source; }
            }
            namespace Other
            {
                static class OtherExtensions { public static IQueryable<T> Include<T>(this IQueryable<T> source, Func<T, object> path) => source; }
            }
            class Item { public int Id { get; set; } }
            class Service
            {
                void Bad(IQueryable<Item> query) { _ = query.OrderBy(item => item.Id).Include(item => item); }
                void Good(IQueryable<Item> query) { _ = Other.OtherExtensions.Include(query.OrderBy(item => item.Id), item => item); }
            }
            """);
        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "GEN005");
    }

    [Fact]
    public async Task Gen006_DetectsOnlyUnguardedLinqMaterializationInRepositories()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using System.Collections.Generic;
            using System.Linq;
            class ItemRepository
            {
                object Bad(IEnumerable<int> values) => values.ToList();
                object Good(IEnumerable<int> values) => values.Where(value => value > 0).ToList();
            }
            class Service { object Good(IEnumerable<int> values) => values.ToList(); }
            """);
        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "GEN006");
    }

    [Fact]
    public async Task Gen007_RejectsMissingAndHomonymousAuthorization()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using System;
            using Microsoft.AspNetCore.Mvc;
            class AuthorizeAttribute : Attribute { }
            [ApiController] class MissingController : ControllerBase { }
            [Authorize, ApiController] class FakeController : ControllerBase { }
            """);
        Assert.Equal(2, diagnostics.Count(diagnostic => diagnostic.Id == "GEN007"));
    }

    [Fact]
    public async Task Gen007_AcceptsFrameworkAuthorizeAndAllowAnonymous()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using Microsoft.AspNetCore.Authorization;
            using Microsoft.AspNetCore.Mvc;
            [Authorize, ApiController] class SecuredController : ControllerBase { }
            [AllowAnonymous, ApiController] class PublicController : ControllerBase { }
            """);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "GEN007");
    }

    [Fact]
    public async Task Gen008_RejectsUserPartialMethodsAndAllowsKnownGenerators()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using System.Text.RegularExpressions;
            partial class SplitType { partial void Hook(); }
            partial class RegexType
            {
                [GeneratedRegex("a+")]
                private static partial Regex Pattern();
            }
            """);
        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "GEN008");
    }

    [Fact]
    public async Task Gen008_AllowsStaticPartialClassWithJSExportMethod()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using System.Runtime.InteropServices.JavaScript;
            public static partial class Exports
            {
                [JSExport]
                internal static string Echo(string value) => value;
            }
            """);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "GEN008");
    }

    [Fact]
    public async Task Gen008_AllowsStaticPartialClassWithJSImportMethod()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            using System.Runtime.InteropServices.JavaScript;
            public static partial class Imports
            {
                [JSImport("globalThis.console.log")]
                internal static partial void Log(string value);
            }
            """);
        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id == "GEN008");
    }

    [Fact]
    public async Task Gen008_StillReportsPlainPartialClassWithoutGeneratorAttributes()
    {
        var diagnostics = await AnalyzerTestHarness.AnalyzeAsync("""
            public static partial class Plain
            {
                internal static string Echo(string value) => value;
            }
            """);
        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "GEN008");
    }
}
