namespace LyraEuropa.Blazor.Components;

/// <summary>The new value of a field the reader changed.</summary>
/// <param name="FieldId">The <see cref="LyraDocumentInline.Id"/> of the field.</param>
/// <param name="Tag">The <see cref="LyraDocumentField.Tag"/> of the field, so that the host need not look it up.</param>
/// <param name="Value">The value now in the field, in the format of its kind (see <see cref="LyraDocumentFieldKind"/>); null when the reader emptied it.</param>
public sealed record LyraFieldValueChange(string FieldId, string Tag, string? Value);
