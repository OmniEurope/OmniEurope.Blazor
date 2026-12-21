using LyraEuropa.Blazor.Components;

namespace LyraEuropa.Blazor.Showcase.Examples.Editor;

/// <summary>
/// The document of the structured editor example: a service order with a customer, a delivery date, a priority chosen in a
/// list, payment terms chosen in a list that also takes free text, an amount, and a paragraph left for a signature. A real host
/// converts its own document (a word processing file) to these values; the editor knows no format.
/// </summary>
public static class StructuredDocumentSamples
{
    /// <summary>The style key the example maps to a bold class; a host's key is opaque to the editor.</summary>
    public const string EmphasisKey = "emphasis";

    /// <summary>A new instance of the service order each call, so that giving it to the editor starts the changes over.</summary>
    /// <returns>The document.</returns>
    public static LyraDocument ServiceOrder() => new(
    [
        new LyraDocumentBlock("order",
        [
            new LyraDocumentRun("order-title", "Service order", EmphasisKey),
            new LyraDocumentRun("order-for", " for "),
            new LyraDocumentField("order-customer", "customer", "Customer", LyraDocumentFieldKind.Text, "Northwind Logistics"),
            new LyraDocumentRun("order-delivery", ", to be delivered on "),
            new LyraDocumentField("order-date", "delivery-date", "Delivery date", LyraDocumentFieldKind.Date, "2026-11-04"),
            new LyraDocumentRun("order-end", ".")
        ]),
        new LyraDocumentBlock("terms",
        [
            new LyraDocumentRun("terms-priority", "Priority "),
            new LyraDocumentField("terms-priority-field", "priority", "Priority", LyraDocumentFieldKind.List, "Normal", ["Low", "Normal", "High"]),
            new LyraDocumentRun("terms-payment", ", payment "),
            new LyraDocumentField("terms-payment-field", "payment-terms", "Payment terms", LyraDocumentFieldKind.List, "Net 30", ["Net 30", "Net 60", "Prepaid"], AllowFreeText: true),
            new LyraDocumentRun("terms-total", ", total "),
            new LyraDocumentField("terms-total-field", "amount", "Amount", LyraDocumentFieldKind.Number, "1250.5"),
            new LyraDocumentRun("terms-currency", " EUR.")
        ]),
        new LyraDocumentBlock("signature",
        [
            new LyraDocumentRun("signature-label", "Signature of the carrier:")
        ])
    ]);
}
