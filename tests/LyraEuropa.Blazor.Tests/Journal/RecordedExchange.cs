namespace LyraEuropa.Blazor.Tests.Journal;

/// <summary>A call to the real API and its answer. The value of the antiforgery token, which changes each time, is not kept.</summary>
/// <param name="Request">The method, the address under the base of the API and the body.</param>
/// <param name="Antiforgery">Whether the antiforgery header was sent.</param>
/// <param name="Status">The status of the answer.</param>
/// <param name="ContentType">The type of the answer.</param>
/// <param name="Body">The answer.</param>
internal sealed record RecordedExchange(string Request, bool Antiforgery, int Status, string? ContentType, string Body);
