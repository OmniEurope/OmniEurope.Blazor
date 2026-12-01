using System.Text.RegularExpressions;
using OmniEurope.Blazor.Tests.Guards;

namespace OmniEurope.Blazor.Tests;

/// <summary>
/// An empty catch hides a failure (STD-NOSUPPRESS, owner decision: an empty catch block is an error). These guards read the
/// package and the showcase sources: no catch holds only whitespace and comments, in C# or in the scripts, and the lost
/// circuit of Blazor Server is caught in one place only, <c>ScriptCall</c>, which turns it into an outcome the call site
/// branches on or discards in plain sight.
/// </summary>
public sealed partial class EmptyCatchGuardTests
{
    private const string ScriptCallFile = "src/OmniEurope.Blazor/Internal/ScriptCall.cs";

    // Parentheses balanced to any depth: a filter such as "when (isDisposed())" holds its own.
    private const string Balanced = @"\((?>[^()]+|\((?<depth>)|\)(?<-depth>))*(?(depth)(?!))\)";

    // Whitespace, line comments and block comments, nothing else.
    private const string NothingButComments = @"(?:\s|//[^\n]*|/\*(?:(?!\*/)[\s\S])*\*/)*";

    // The head of a catch clause: the keyword, the optional declaration and the optional filter.
    [GeneratedRegex(@"\bcatch\b\s*(?:" + Balanced + @")?\s*(?:when\s*" + Balanced + ")?", RegexOptions.CultureInvariant)]
    private static partial Regex CatchHead();

    // A catch clause whose block holds only whitespace and comments (C#, and the try/catch of a script).
    [GeneratedRegex(@"\bcatch\b\s*(?:" + Balanced + @")?\s*(?:when\s*" + Balanced + @")?\s*\{" + NothingButComments + @"\}", RegexOptions.CultureInvariant)]
    private static partial Regex EmptyCatchBlock();

    // A promise handler that drops the rejection: .catch(() => { }), .catch?.(error => { }), .catch(function () { }).
    [GeneratedRegex(
        @"\.catch(?:\?\.)?\(\s*(?:async\s+)?(?:(?:\([^()]*\)|[A-Za-z_$][\w$]*)\s*=>|function\s*[\w$]*\s*\([^()]*\))\s*\{" + NothingButComments + @"\}\s*\)",
        RegexOptions.CultureInvariant)]
    private static partial Regex EmptyPromiseCatch();

    /// <summary>The 1-based lines where an empty catch starts in <paramref name="source"/>; <paramref name="script"/> adds the promise form.</summary>
    internal static IReadOnlyList<int> FindEmptyCatches(string source, bool script)
    {
        var matches = EmptyCatchBlock().Matches(source).AsEnumerable();
        if (script)
        {
            matches = matches.Concat(EmptyPromiseCatch().Matches(source));
        }

        return [.. matches.Select(match => LineOf(source, match.Index)).Distinct().Order()];
    }

    /// <summary>The 1-based lines of a catch clause that names <c>JSDisconnectedException</c>, as its type or in its filter.</summary>
    internal static IReadOnlyList<int> FindLostCircuitCatches(string source) =>
        [.. CatchHead().Matches(source)
            .Where(match => match.Value.Contains("JSDisconnectedException", StringComparison.Ordinal))
            .Select(match => LineOf(source, match.Index))
            .Distinct()
            .Order()];

    [Fact]
    public void FindEmptyCatches_FindsEveryEmptyForm_AndNoCatchThatActs()
    {
        const string bad = """
            try { Run(); } catch (JSDisconnectedException) { }
            try { Run(); }
            catch
            {
                // The page is gone.
            }
            try { Run(); } catch (Exception exception) when (exception is JSException || (Disposed() && exception is ObjectDisposedException)) { /* gone */ }
            """;
        const string good = """
            try { Run(); } catch (JSException exception) { Log(exception); }
            try { Run(); }
            catch
            {
                // Any other failure lets a later render try again.
                _attachment = null;
                throw;
            }
            var text = "no catch here";
            """;

        Assert.Equal(new[] { 1, 3, 7 }, FindEmptyCatches(bad, script: false));
        Assert.Empty(FindEmptyCatches(good, script: false));
    }

    [Fact]
    public void FindEmptyCatches_InAScript_FindsTheSilentPromiseHandlers()
    {
        const string bad = """
            promise.catch(() => { });
            video.play().catch?.(error => {
              // Autoplay refused.
            });
            load().catch(async () => {});
            fetch(url).catch(function () { });
            try { run(); } catch { }
            try { run(); } catch (error) { /* ignored */ }
            """;
        const string good = """
            promise.catch((error) => { console.warn("refused", error); });
            video.play().catch?.(error => reportRefusal(error));
            try { run(); } catch (error) { report(error); }
            """;

        Assert.Equal(new[] { 1, 2, 5, 6, 7, 8 }, FindEmptyCatches(bad, script: true));
        Assert.Empty(FindEmptyCatches(good, script: true));
    }

    [Fact]
    public void FindLostCircuitCatches_FindsTheTypeAndTheFilter_AndNotTheHelperCall()
    {
        const string bad = """
            try { Run(); } catch (JSDisconnectedException) { Log(); }
            try { Run(); } catch (Microsoft.JSInterop.JSDisconnectedException exception) { Log(exception); }
            try { Run(); } catch (Exception exception) when (exception is JSException or JSDisconnectedException) { Log(exception); }
            """;
        const string good = """
            _ = await ScriptCall.RunAsync(() => module.DisposeAsync().AsTask());
            try { Run(); } catch (JSException exception) { Log(exception); }
            // A JSDisconnectedException is reported as PageGone by ScriptCall.
            """;

        Assert.Equal(new[] { 1, 2, 3 }, FindLostCircuitCatches(bad));
        Assert.Empty(FindLostCircuitCatches(good));
    }

    [Fact]
    public void TheSources_HoldNoEmptyCatch()
    {
        var root = RepositoryScan.Root;
        var offenders = new List<string>();
        var scanned = 0;
        foreach (var tree in new[] { "src", "site" })
        {
            var directory = Path.Combine(root, tree);
            foreach (var (pattern, script) in new[] { ("*.cs", false), ("*.razor", false), ("*.js", true), ("*.mjs", true) })
            {
                foreach (var file in RepositoryScan.EnumerateOptional(directory, pattern))
                {
                    scanned++;
                    offenders.AddRange(FindEmptyCatches(File.ReadAllText(file), script).Select(line => $"{Relative(root, file)}:{line}"));
                }
            }
        }

        Assert.True(scanned > 0, "The scan of src and site found no source file: the guard would pass vacuously.");
        Assert.True(offenders.Count == 0,
            "A catch must act (log, set a state, return a value); a lost circuit goes through ScriptCall. Empty catches:\n"
            + string.Join('\n', offenders.Order(StringComparer.Ordinal)));
    }

    [Fact]
    public void ThePackage_CatchesTheLostCircuitInScriptCallOnly()
    {
        var root = RepositoryScan.Root;
        var src = Path.Combine(root, "src");
        var files = RepositoryScan.Enumerate(src, "*.cs").Concat(RepositoryScan.EnumerateOptional(src, "*.razor")).ToArray();
        var helper = files.Single(file => Relative(root, file) == ScriptCallFile);
        Assert.NotEmpty(FindLostCircuitCatches(File.ReadAllText(helper)));

        var offenders = files
            .Where(file => Relative(root, file) != ScriptCallFile)
            .SelectMany(file => FindLostCircuitCatches(File.ReadAllText(file)).Select(line => $"{Relative(root, file)}:{line}"))
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.True(offenders.Length == 0,
            "A lost circuit goes through ScriptCall (RunAsync, ReleaseAsync), never a catch of JSDisconnectedException:\n"
            + string.Join('\n', offenders));
    }

    private static int LineOf(string source, int index) => source.AsSpan(0, index).Count('\n') + 1;

    private static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');
}
