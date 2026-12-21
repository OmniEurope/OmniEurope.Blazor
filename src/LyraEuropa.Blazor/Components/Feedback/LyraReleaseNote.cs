namespace LyraEuropa.Blazor.Components;

/// <summary>
/// One entry of an application's release notes: what changed for its users in one version, worded for them rather
/// than as commit messages. Read from the release notes document (<see cref="LyraReleaseInfo"/>), newest entry first.
/// </summary>
/// <param name="Version">The version the entry describes, as the application shows it (<c>2.4.0</c>); never blank.</param>
/// <param name="Date">The day that version was released, or null when the document gives none.</param>
/// <param name="Title">A short heading for the version (<c>Exports plus rapides</c>), or null.</param>
/// <param name="Changes">The changes, one sentence each, in the order the document gives them; at least one.</param>
public sealed record LyraReleaseNote(string Version, DateOnly? Date, string? Title, IReadOnlyList<string> Changes);
