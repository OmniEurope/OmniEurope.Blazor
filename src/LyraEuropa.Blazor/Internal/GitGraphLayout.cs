namespace LyraEuropa.Blazor.Components;

/// <summary>
/// A piece of line drawn inside one row of an <see cref="Components.LyraGitGraph{TItem}"/>: either in
/// the upper half, from the top of the row to the commit or straight down, or in the lower half, from
/// the commit or straight down to the bottom of the row.
/// </summary>
/// <param name="FromLane">Lane the line starts in.</param>
/// <param name="ToLane">Lane the line ends in.</param>
/// <param name="Upper">Whether it is drawn in the upper half of the row.</param>
/// <param name="ColorLane">Lane whose colour the line takes.</param>
internal sealed record GitGraphSegment(int FromLane, int ToLane, bool Upper, int ColorLane);

/// <summary>One row: the lane of its commit, whether it merges, and the lines crossing the row.</summary>
internal sealed class GitGraphRow(int lane, bool isMerge, IReadOnlyList<GitGraphSegment> segments)
{
    public int Lane { get; } = lane;
    public bool IsMerge { get; } = isMerge;
    public IReadOnlyList<GitGraphSegment> Segments { get; } = segments;
}

/// <summary>
/// The lanes of a commit graph, computed from parent identifiers alone, one row per commit, newest
/// first. Each commit continues the lane of the first child waiting for it; its first parent takes its
/// lane on, every other parent opens (or joins) another lane, and the lanes of the other children
/// waiting for it close on it. Each row is drawn on its own, so rows stay aligned with the host's text
/// whatever the height of a row.
/// </summary>
internal sealed class GitGraphLayout(IReadOnlyList<GitGraphRow> rows, int laneCount)
{
    public IReadOnlyList<GitGraphRow> Rows { get; } = rows;
    public int LaneCount { get; } = laneCount;

    /// <summary>Width of a lane, in the units of a row's drawing.</summary>
    internal const double LaneWidth = 16;

    /// <summary>Height of a row, in the units of its drawing.</summary>
    internal const double RowHeight = 32;

    /// <summary>Radius of the point of a commit.</summary>
    internal const double NodeRadius = 5;

    internal static GitGraphLayout Build(IReadOnlyList<string> ids, IReadOnlyList<IReadOnlyList<string>> parents)
    {
        var lanes = new List<string?>();
        var rows = new List<GitGraphRow>(ids.Count);
        var laneCount = 0;
        for (var row = 0; row < ids.Count; row++)
        {
            var mine = LanesAwaiting(lanes, ids[row]);
            var column = mine.Count > 0 ? mine[0] : FreeOrAppend(lanes);
            var segments = Incoming(lanes, mine, column);

            // The other children converging on this commit free their lanes.
            foreach (var lane in mine.Skip(1))
            {
                lanes[lane] = null;
            }

            var commitParents = parents[row];
            var opened = OpenParents(lanes, column, commitParents);
            Outgoing(lanes, column, opened, segments);
            laneCount = Math.Max(laneCount, lanes.Count);
            rows.Add(new GitGraphRow(column, commitParents.Count > 1, segments));
        }

        return new GitGraphLayout(rows, Math.Max(1, laneCount));
    }

    /// <summary>The lanes that wait for the commit: its children drew a line down to it.</summary>
    private static List<int> LanesAwaiting(List<string?> lanes, string id)
    {
        var mine = new List<int>();
        for (var lane = 0; lane < lanes.Count; lane++)
        {
            if (string.Equals(lanes[lane], id, StringComparison.Ordinal))
            {
                mine.Add(lane);
            }
        }

        return mine;
    }

    /// <summary>The upper half of the row: every lane goes on, those that wait for the commit bend to its column.</summary>
    private static List<GitGraphSegment> Incoming(List<string?> lanes, List<int> mine, int column)
    {
        var segments = new List<GitGraphSegment>();
        for (var lane = 0; lane < lanes.Count; lane++)
        {
            if (lanes[lane] is not null)
            {
                segments.Add(new GitGraphSegment(lane, mine.Contains(lane) ? column : lane, Upper: true, ColorLane: lane));
            }
        }

        return segments;
    }

    /// <summary>
    /// Gives the commit's column to its first parent, a lane to each other parent (the lane already
    /// waiting for it, else a free one), and returns the lanes opened; a root commit frees its column.
    /// </summary>
    private static HashSet<int> OpenParents(List<string?> lanes, int column, IReadOnlyList<string> commitParents)
    {
        var opened = new HashSet<int>();
        if (commitParents.Count == 0)
        {
            lanes[column] = null;
            return opened;
        }

        lanes[column] = commitParents[0];
        opened.Add(column);
        // A for loop over the list: a foreach over a LINQ query leaves a null check of its enumerator no input can take.
        for (var index = 1; index < commitParents.Count; index++)
        {
            var parent = commitParents[index];
            if (string.Equals(parent, commitParents[0], StringComparison.Ordinal))
            {
                continue;
            }

            var existing = lanes.IndexOf(parent);
            var lane = existing >= 0 ? existing : FreeOrAppend(lanes);
            lanes[lane] = parent;
            opened.Add(lane);
        }

        return opened;
    }

    /// <summary>The lower half of the row: lines from the commit to the lanes it opened, and the lanes passing by.</summary>
    private static void Outgoing(List<string?> lanes, int column, HashSet<int> opened, List<GitGraphSegment> segments)
    {
        for (var lane = 0; lane < lanes.Count; lane++)
        {
            if (lanes[lane] is null)
            {
                continue;
            }

            if (opened.Contains(lane))
            {
                segments.Add(new GitGraphSegment(column, lane, Upper: false, ColorLane: lane));
            }

            // A lane passing by continues; a lane this commit merges into an existing one both
            // continues and receives the merge line.
            if (lane != column && segments.Any(segment => segment.Upper && segment.FromLane == lane && segment.ToLane == lane))
            {
                segments.Add(new GitGraphSegment(lane, lane, Upper: false, ColorLane: lane));
            }
        }
    }

    /// <summary>Centre of a lane, across the row.</summary>
    internal static double LaneX(int lane) => (LaneWidth / 2) + (lane * LaneWidth);

    /// <summary>The path of a segment: straight within a lane, a curve from one lane to another.</summary>
    internal static string PathOf(GitGraphSegment segment)
    {
        var (fromY, toY) = segment.Upper ? (0d, RowHeight / 2) : (RowHeight / 2, RowHeight);
        var fromX = LaneX(segment.FromLane);
        var toX = LaneX(segment.ToLane);
        if (segment.FromLane == segment.ToLane)
        {
            return $"M {MindMapGeometry.Format(fromX)} {MindMapGeometry.Format(fromY)} L {MindMapGeometry.Format(toX)} {MindMapGeometry.Format(toY)}";
        }

        var middle = (fromY + toY) / 2;
        return $"M {MindMapGeometry.Format(fromX)} {MindMapGeometry.Format(fromY)} C {MindMapGeometry.Format(fromX)} {MindMapGeometry.Format(middle)}, {MindMapGeometry.Format(toX)} {MindMapGeometry.Format(middle)}, {MindMapGeometry.Format(toX)} {MindMapGeometry.Format(toY)}";
    }

    private static int FreeOrAppend(List<string?> lanes)
    {
        for (var lane = 0; lane < lanes.Count; lane++)
        {
            if (lanes[lane] is null)
            {
                return lane;
            }
        }

        lanes.Add(null);
        return lanes.Count - 1;
    }
}
