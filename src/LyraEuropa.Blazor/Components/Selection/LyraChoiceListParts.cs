namespace LyraEuropa.Blazor.Components;

/// <summary>
/// What <see cref="LyraCheckBoxList{TValue}"/> and <see cref="LyraRadioButtonList{TValue}"/> share, so the
/// two lists keep the same classes and the same description order.
/// </summary>
internal static class LyraChoiceListParts
{
    /// <summary>The class of one choice: dimmed and marked unavailable when the option is disabled.</summary>
    internal static string ItemClass(bool disabled) => disabled
        ? "lyra-choice-list__item lyra-choice-list__item--disabled"
        : "lyra-choice-list__item";

    /// <summary>The consumer's description first, then the error line when there is one; null when neither.</summary>
    internal static string? DescribedBy(string? describedBy, string? errorId)
    {
        var passed = string.IsNullOrWhiteSpace(describedBy) ? null : describedBy;
        return errorId is null ? passed : passed is null ? errorId : $"{passed} {errorId}";
    }
}
