namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;

/// <summary>
/// An image the AI model may place in the HTML of a template.
/// </summary>
public class TemplateImageDto
{
    /// <summary>
    /// How the user calls the image, or the name of the uploaded file.
    /// </summary>
    /// <example>Logo del conjunto</example>
    public string Name { get; set; } = null!;

    /// <summary>
    /// Where the email reads the image from: an <c>https</c> address, or <c>cid:{fileId}</c> for an attachment of the template,
    /// with the identifier in lowercase and with hyphens.
    /// </summary>
    /// <example>cid:0b6f5c2e-3d1a-4e8b-9f7c-2a1d4e6b8c90</example>
    public string Source { get; set; } = null!;

    /// <summary>
    /// Where the image takes whoever clicks it: an <c>https</c> or <c>mailto</c> address, or a variable as <c>{{name}}</c>.
    /// Optional.
    /// </summary>
    /// <example>https://www.example.com</example>
    public string? Link { get; set; }

    /// <summary>
    /// The width to show the image with, in pixels. Optional.
    /// </summary>
    /// <example>180</example>
    public int? Width { get; set; }

    /// <summary>
    /// What the image shows or when to use it. Optional.
    /// </summary>
    /// <example>Para fondo claro</example>
    public string? Description { get; set; }
}
