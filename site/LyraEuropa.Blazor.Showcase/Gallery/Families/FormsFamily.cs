using LyraEuropa.Blazor.Showcase.Resources.Gallery;

namespace LyraEuropa.Blazor.Showcase.Gallery.Families;

/// <summary>The Forms family of the gallery: its pages, in menu order.</summary>
internal static class FormsFamily
{
    public static GalleryFamily Family { get; } = new("GalleryFamilyForms", LyraIconName.Edit, typeof(FormsStrings),
    [
        new("text-fields", "TextFieldsTitle", "TextFieldsDescription", LyraIconName.Edit,
            ["LyraTextBox", "LyraTextArea", "LyraPassword", "LyraLabel", "LyraFormField"],
            [
                "Forms/TextFieldsExample.razor", "Forms/TextFieldsExample.razor.cs",
                "Forms/TextFieldTypesExample.razor", "Forms/TextFieldTypesExample.razor.cs",
                "Forms/TextFieldStatesExample.razor", "Forms/TextFieldStatesExample.razor.cs"
            ]),
        new("password-strength", "PasswordStrengthTitle", "PasswordStrengthDescription", LyraIconName.Password,
            ["LyraPasswordStrength", "LyraPassword"],
            [
                "Forms/PasswordStrengthExample.razor", "Forms/PasswordStrengthExample.razor.cs",
                "Forms/PasswordLengthOnlyExample.razor", "Forms/PasswordLengthOnlyExample.razor.cs"
            ]),
        new("numbers", "NumbersTitle", "NumbersDescription", LyraIconName.NumberedList,
            ["LyraNumeric", "LyraDurationPicker", "LyraTemplateForm"],
            [
                "Forms/NumbersExample.razor", "Forms/NumbersExample.razor.cs",
                "Forms/NumberUsesExample.razor", "Forms/NumberUsesExample.razor.cs",
                "Forms/DurationExample.razor", "Forms/DurationExample.razor.cs"
            ]),
        new("checkboxes-switches", "TogglesTitle", "TogglesDescription", LyraIconName.CheckCircle,
            ["LyraCheckBox", "LyraSwitch"],
            [
                "Forms/TogglesExample.razor", "Forms/TogglesExample.razor.cs",
                "Forms/ToggleStatesExample.razor", "Forms/ToggleStatesExample.razor.cs"
            ]),
        new("validation", "ValidationTitle", "ValidationDescription", LyraIconName.ShieldCheck,
            [
                "LyraTemplateForm", "LyraRequiredValidator", "LyraEmailValidator", "LyraLengthValidator",
                "LyraDataAnnotationsValidator", "LyraDynamicForm", "LyraFormActions", "LyraValidationSummary", "LyraInlineFormKeyHost"
            ],
            [
                "Forms/SignUpValidationExample.razor", "Forms/SignUpValidationExample.razor.cs",
                "Forms/SignUpModel.cs", "Forms/ValidationMessagePlacement.cs", "Forms/ValidationSuccessFeedback.cs",
                "Forms/AnnotationsValidationExample.razor", "Forms/AnnotationsValidationExample.razor.cs",
                "Forms/ContactModel.cs",
                "Forms/DynamicFormExample.razor", "Forms/DynamicFormExample.razor.cs",
                "Forms/InlineFormKeysExample.razor", "Forms/InlineFormKeysExample.razor.cs"
            ]),
        new("unsaved-changes", "UnsavedChangesTitle", "UnsavedChangesDescription", LyraIconName.Warning,
            ["LyraUnsavedChangesGuard", "LyraTemplateForm"],
            [
                "Forms/UnsavedChangesGuardExample.razor", "Forms/UnsavedChangesGuardExample.razor.cs",
                "Forms/UnsavedChangesFormExample.razor", "Forms/UnsavedChangesFormExample.razor.cs",
                "Forms/NoteModel.cs"
            ]),
        new("form-layouts", "FormLayoutsTitle", "FormLayoutsDescription", LyraIconName.Rows,
            ["LyraFormField", "LyraFieldset", "LyraFormActions", "LyraValidationSummary", "LyraPassword", "LyraNumeric", "LyraDropDown",
             "LyraDatePicker", "LyraTimePicker", "LyraDateTimePicker", "LyraRadioButtonList", "LyraUpload"],
            [
                "Forms/VerticalFormExample.razor", "Forms/VerticalFormExample.razor.cs",
                "Forms/VerticalFormModel.cs",
                "Forms/VerticalFormChoicesExample.razor", "Forms/VerticalFormChoicesExample.razor.cs",
                "Forms/VerticalFormChoicesModel.cs",
                "Selection/UploadSamples.cs"
            ])
    ]);
}
