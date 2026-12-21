using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Tests;

/// <summary>
/// The model of <see cref="LyraDocumentEditor"/>: what <see cref="DocumentEditorIndex"/> accepts and what it refuses with a
/// clear <see cref="ArgumentException"/>, the way values are compared, and the sizes a drawing is exported at.
/// </summary>
public sealed class DocumentEditorModelTests
{
    private sealed record Foreign(string Id) : LyraDocumentInline(Id);

    private static LyraDocumentRun Run(string id = "r1", string text = "text") => new(id, text);

    private static LyraDocumentField Field(
        string id = "f1",
        LyraDocumentFieldKind kind = LyraDocumentFieldKind.Text,
        string? value = null,
        IReadOnlyList<string>? items = null,
        bool free = false,
        string tag = "tag",
        string label = "Label") => new(id, tag, label, kind, value, items, free);

    private static LyraDocument Doc(params LyraDocumentInline[] inlines) => new([new LyraDocumentBlock("b1", inlines)]);

    private static DocumentEditorIndex Build(LyraDocument document) => DocumentEditorIndex.Build(document, "Document");

    private static LyraDocumentDrawing Drawing(double width = 400, double height = 150, IReadOnlyList<LyraInkStroke>? strokes = null) => new(strokes ?? [], width, height);

    [Fact]
    public void AValidDocument_IsIndexedByIdentifier()
    {
        var document = new LyraDocument(
        [
            new LyraDocumentBlock("b1", [Run("r1"), Field("f1", LyraDocumentFieldKind.Date, "2026-11-04")], Drawing()),
            new LyraDocumentBlock("b2", [Run("r2", string.Empty), Field("f2", LyraDocumentFieldKind.Number, "-12.50"), Field("f3", LyraDocumentFieldKind.List, "B", ["A", "B"]), Field("f4", LyraDocumentFieldKind.List, "free", free: true)])
        ]);

        var index = Build(document);

        Assert.Equal(["r1", "r2"], index.Runs.Keys.Order());
        Assert.Equal(["f1", "f2", "f3", "f4"], index.Fields.Keys.Order());
        Assert.Equal(["b1", "b2"], index.Blocks.Keys.Order());
    }

    [Fact]
    public void AnEmptyDocument_AndEmptyValues_AreAccepted()
    {
        var index = Build(new LyraDocument([new LyraDocumentBlock("b1", [Field("d", LyraDocumentFieldKind.Date, string.Empty), Field("n", LyraDocumentFieldKind.Number), Field("l", LyraDocumentFieldKind.List, null, ["A"])])]));

        Assert.Equal(3, index.Fields.Count);
        Assert.Empty(Build(new LyraDocument([])).Blocks);
    }

    public static TheoryData<string, LyraDocument> Refused() => new()
    {
        { "Blocks is null", new LyraDocument(null!) },
        { "null block", new LyraDocument([null!]) },
        { "empty id", new LyraDocument([new LyraDocumentBlock(" ", [])]) },
        { "The block id 'b' is used twice", new LyraDocument([new LyraDocumentBlock("b", []), new LyraDocumentBlock("b", [])]) },
        { "has no inlines", new LyraDocument([new LyraDocumentBlock("b", null!)]) },
        { "a null inline", new LyraDocument([new LyraDocumentBlock("b1", [null!])]) },
        { "of type Foreign", Doc(new Foreign("x")) },
        { "has an empty id", Doc(Run(string.Empty)) },
        { "inline id 'r1' is used twice", Doc(Run("r1"), Run("r1")) },
        { "inline id 'x' is used twice", Doc(Run("x"), Field("x")) },
        { "inline id 'x' is used twice", Doc(Field("x"), Field("x")) },
        { "has no text", Doc(Run("r1", null!)) },
        { "empty tag", Doc(Field(tag: " ")) },
        { "empty label", Doc(Field(label: string.Empty)) },
        { "unknown kind (9)", Doc(Field(kind: (LyraDocumentFieldKind)9)) },
        { "is not a list", Doc(Field(items: ["A"])) },
        { "is not a list", Doc(Field(kind: LyraDocumentFieldKind.Date, free: true)) },
        { "no items and does not allow free text", Doc(Field(kind: LyraDocumentFieldKind.List)) },
        { "no items and does not allow free text", Doc(Field(kind: LyraDocumentFieldKind.List, items: [])) },
        { "has an empty item", Doc(Field(kind: LyraDocumentFieldKind.List, items: ["A", string.Empty])) },
        { "lists the item 'A' twice", Doc(Field(kind: LyraDocumentFieldKind.List, items: ["A", "A"])) },
        { "not a date written yyyy-MM-dd", Doc(Field(kind: LyraDocumentFieldKind.Date, value: "04/11/2026")) },
        { "not a date written yyyy-MM-dd", Doc(Field(kind: LyraDocumentFieldKind.Date, value: "2026-13-01")) },
        { "not a number in the invariant culture", Doc(Field(kind: LyraDocumentFieldKind.Number, value: "1,5")) },
        { "not a number in the invariant culture", Doc(Field(kind: LyraDocumentFieldKind.Number, value: "abc")) },
        { "not one of its items", Doc(Field(kind: LyraDocumentFieldKind.List, value: "C", items: ["A", "B"])) },
        { "no strokes list or holds a null stroke", new LyraDocument([new LyraDocumentBlock("b", [], new LyraDocumentDrawing(null!, 100, 100))]) },
        { "no strokes list or holds a null stroke", new LyraDocument([new LyraDocumentBlock("b", [], new LyraDocumentDrawing([null!], 100, 100))]) },
        { "finite size above zero", new LyraDocument([new LyraDocumentBlock("b", [], Drawing(0, 100))]) },
        { "finite size above zero", new LyraDocument([new LyraDocumentBlock("b", [], Drawing(100, -1))]) },
        { "finite size above zero", new LyraDocument([new LyraDocumentBlock("b", [], Drawing(double.NaN, 100))]) },
        { "finite size above zero", new LyraDocument([new LyraDocumentBlock("b", [], Drawing(100, double.PositiveInfinity))]) },
        { "finite size above zero", new LyraDocument([new LyraDocumentBlock("b", [], Drawing(6145, 100))]) }
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void ADocumentThatBreaksTheModel_IsRefused_WithAClearArgumentException(string expected, LyraDocument document)
    {
        var failure = Assert.Throws<ArgumentException>(() => Build(document));

        Assert.Contains(expected, failure.Message, StringComparison.Ordinal);
        Assert.Equal("Document", failure.ParamName);
    }

    [Fact]
    public void AListWithoutItems_IsFineWhenItAllowsFreeText_AndTheLargestDrawingIsAccepted()
    {
        Build(Doc(Field(kind: LyraDocumentFieldKind.List, free: true)));
        Build(new LyraDocument([new LyraDocumentBlock("b", [], Drawing(6144, 6144))]));
    }

    [Theory]
    [InlineData(400, 533)]
    [InlineData(150, 200)]
    [InlineData(72, 96)]
    [InlineData(0.1, 1)]
    [InlineData(1000.5, 1334)]
    public void Pixels_AreThePointsAtNinetySixDpi_RoundedAndAtLeastOne(double points, int pixels)
        => Assert.Equal(pixels, DocumentEditorIndex.Pixels(points));

    [Fact]
    public void Normalize_TurnsAnEmptyStringIntoNoValue()
    {
        Assert.Null(DocumentEditorIndex.Normalize(null));
        Assert.Null(DocumentEditorIndex.Normalize(string.Empty));
        Assert.Equal(" ", DocumentEditorIndex.Normalize(" "));
    }

    [Fact]
    public void SameValue_ComparesNumbersByNumber_AndTheRestByText()
    {
        Assert.True(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Text, null, null));
        Assert.False(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Text, "a", null));
        Assert.False(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Text, null, "a"));
        Assert.True(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Text, "a", "a"));
        Assert.False(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Text, "a", "A"));
        Assert.True(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Number, "12.50", "12.5"));
        Assert.False(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Number, "12.5", "12.6"));
        Assert.False(DocumentEditorIndex.SameValue(LyraDocumentFieldKind.Date, "2026-11-04", "2026-11-05"));
    }

    [Fact]
    public void TheChangeSet_IsEmptyOnlyWithoutAnyChange()
    {
        Assert.True(new LyraDocumentChangeSet([], [], []).IsEmpty);
        Assert.False(new LyraDocumentChangeSet([new LyraRunTextChange("r", "t")], [], []).IsEmpty);
        Assert.False(new LyraDocumentChangeSet([], [new LyraFieldValueChange("f", "t", null)], []).IsEmpty);
        Assert.False(new LyraDocumentChangeSet([], [], [new LyraDrawingChange("b", Drawing(), [1])]).IsEmpty);
    }
}
