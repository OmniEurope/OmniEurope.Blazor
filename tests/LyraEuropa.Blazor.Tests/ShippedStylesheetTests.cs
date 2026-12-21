using System.Reflection;
using System.Text.RegularExpressions;
using LyraEuropa.Blazor.Showcase.Theming;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The stylesheet a host downloads is a minified copy built from the commented source. These tests
/// read the copy the build actually produced, so a minifier that dropped a meaningful space or a
/// reader that needed line breaks would fail here rather than in a host's browser.
/// </summary>
public sealed class ShippedStylesheetTests
{
    private static readonly string Root = ShippedLookTests.RepositoryRoot();

    [Fact]
    public void ShippedStylesheet_DiffersFromTheSourceOnlyByCommentsAndMeaninglessWhitespace()
    {
        var source = Source();
        var shipped = Shipped();

        Assert.DoesNotContain("/*", shipped, StringComparison.Ordinal);
        Assert.DoesNotContain('\n', shipped);
        Assert.True(shipped.Length < source.Length, "The shipped stylesheet is not smaller than its source.");
        Assert.Equal(Normalise(source), shipped);
    }

    /// <summary>
    /// The source is written as parts (src/LyraEuropa.Blazor/Styles); the build must join them in the
    /// order the tests read them, byte for byte, or the cascade the tests check is not the one shipped.
    /// </summary>
    [Fact]
    public void JoinedStylesheet_IsThePartsInFileNameOrder()
    {
        Assert.Equal(Source(), Joined());
        Assert.All(StylesheetSource.Parts(), part => Assert.Matches(@"^\d{2}-[a-z0-9-]+\.css$", Path.GetFileName(part)));
    }

    [Fact]
    public void TokenReader_ReadsTheSameCatalogueFromTheShippedStylesheetAsFromTheSource()
    {
        var fromSource = ThemeTokenReader.Parse(Source());
        var fromShipped = ThemeTokenReader.Parse(Shipped());

        Assert.NotEmpty(fromSource);
        Assert.Equal(fromSource.Select(token => token.Name), fromShipped.Select(token => token.Name));
        Assert.Equal(
            fromSource.Select(token => Regex.Replace(token.DefaultValue, @"\s+", string.Empty)),
            fromShipped.Select(token => Regex.Replace(token.DefaultValue, @"\s+", string.Empty)));
    }

    [Fact]
    public void TokenReader_ReadsADeclarationThatHasNoTrailingSemicolon()
    {
        var tokens = ThemeTokenReader.Parse(":root{--lyra-radius:2px;--lyra-color-text:#000}.x{color:red}");

        Assert.Equal(["--lyra-radius", "--lyra-color-text"], tokens.Select(token => token.Name));
        Assert.Equal("#000", tokens[1].DefaultValue);
    }

    // An independent restatement of what the minifier may remove, written with regular expressions
    // rather than the build task's character scanner, so the two have to agree.
    private static string Normalise(string css)
    {
        var text = Regex.Replace(css, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
        text = Regex.Replace(text, @"\s+", " ");
        text = Regex.Replace(text, @"\s*([{};,>])\s*", "$1");
        text = Regex.Replace(text, @":\s+", ":");
        return text.Replace(";}", "}", StringComparison.Ordinal).Trim();
    }

    private static string Source() => StylesheetSource.Read();

    // The minified copy is produced in every configuration even though only Release ships it.
    private static string Shipped() => Built("lyraeuropa.blazor.css");

    // The joined readable copy, which Debug serves.
    private static string Joined() => Built(Path.Combine("joined", "lyraeuropa.blazor.css"));

    // The library is built in the same configuration and layout as this test assembly: next to it under
    // an --artifacts-path (<artifacts>/bin/LyraEuropa.Blazor.Tests/<pivot> beside
    // <artifacts>/obj/LyraEuropa.Blazor/<pivot>), in the project's own obj folder otherwise.
    private static string Built(string relativePath)
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        string root;
        if (output.Parent is { Name: "LyraEuropa.Blazor.Tests" } project && project.Parent is { Name: "bin" } bin && bin.Parent is { } artifacts)
        {
            root = Path.Combine(artifacts.FullName, "obj", "LyraEuropa.Blazor", output.Name, "lyra-stylesheet");
        }
        else
        {
            var configuration = typeof(ShippedStylesheetTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
            root = Path.Combine(Root, "src", "LyraEuropa.Blazor", "obj", configuration, "net11.0", "lyra-stylesheet");
        }

        var path = Path.Combine(root, relativePath);
        Assert.True(File.Exists(path), $"The build did not produce the stylesheet at {path}.");
        return File.ReadAllText(path);
    }
}
