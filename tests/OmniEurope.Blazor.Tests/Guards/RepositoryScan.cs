// kit-model RepositoryScan 3
//
// File enumeration for repository-wide guard tests, with one property the raw
// Directory.EnumerateFiles does not have: it refuses to return nothing.
//
// Why: a guard that scans the repository and finds no file passes. Every assertion it makes is
// vacuously true over an empty set, so it reports green while protecting nothing (seen in practice:
// a guard excluded the whole repository when the suite ran from a worktree).
//
// Version 2: build output AND nested checkouts are skipped (.git, .worktrees, a tool's worktrees folder). A
// nested checkout is another branch's code and changes under the scan: a parallel agent deleting a file
// made two architecture guards throw FileNotFoundException (seen in practice, 2026-10-13).
//
// Version 3: the pipeline work directories inside a checkout are skipped too (.pipeline-cache, the NuGet and
// tool cache a cold nightly writes under the source tree, and .pipeline-artifacts, the CI payload): they hold
// third-party files that fail the guards on a cold-cache run (seen in practice, 2026-11-26).
//
// Copy as is next to the guards that use it (FileSizeAuditTests) and adjust only the namespace. The
// repository root is the folder holding global.json, found by walking up from the test binary, so no
// path constant is needed.
// Keep the first line of this file in the copy: it tells the kit's verify-rules.ps1 which version of
// the model the copy implements (STD-KITCOPY).

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OmniEurope.Blazor.Tests.Guards;

internal static class RepositoryScan
{
    /// <summary>The repository root: the nearest ancestor of the test binary holding global.json.</summary>
    internal static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "global.json")))
            {
                directory = directory.Parent;
            }

            return directory?.FullName
                ?? throw new InvalidOperationException("Could not locate the repository root (global.json).");
        }
    }

    /// <summary>Enumerates and fails loudly when the scan is empty.</summary>
    internal static IReadOnlyList<string> Enumerate(string directory, string pattern)
    {
        var files = EnumerateOptional(directory, pattern);
        if (files.Count == 0)
        {
            throw new InvalidOperationException(
                $"Scanning '{directory}' for '{pattern}' returned no file. A guard that scans nothing "
                + "passes vacuously, so this is reported as a failure rather than a green run.");
        }

        return files;
    }

    /// <summary>
    /// Enumerates without the floor, skipping build output and nested checkouts. Only for one leg of a sweep whose total
    /// the caller still proves non-empty.
    /// </summary>
    internal static IReadOnlyList<string> EnumerateOptional(string directory, string pattern)
        => Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, pattern, SearchOption.AllDirectories)
                .Where(file => !IsBuildOutput(Path.DirectorySeparatorChar + Path.GetRelativePath(directory, file)))
                .ToList()
            : [];

    /// <summary>Build output, pipeline work directories and nested checkouts (other branches' code), never part of a scan. Judged on the
    /// path below the scanned directory: the checkout running the scan may itself live under .worktrees.</summary>
    private static bool IsBuildOutput(string file)
    {
        var separator = Path.DirectorySeparatorChar;
        return file.Contains($"{separator}bin{separator}", StringComparison.OrdinalIgnoreCase)
            || file.Contains($"{separator}obj{separator}", StringComparison.OrdinalIgnoreCase)
            || file.Contains($"{separator}node_modules{separator}", StringComparison.OrdinalIgnoreCase)
            || file.Contains($"{separator}.pipeline-cache{separator}", StringComparison.OrdinalIgnoreCase)
            || file.Contains($"{separator}.pipeline-artifacts{separator}", StringComparison.OrdinalIgnoreCase)
            || file.Contains($"{separator}.git{separator}", StringComparison.OrdinalIgnoreCase)
            || file.Contains($"{separator}.worktrees{separator}", StringComparison.OrdinalIgnoreCase)
            || file.Contains($"{separator}worktrees{separator}", StringComparison.OrdinalIgnoreCase);
    }
}
