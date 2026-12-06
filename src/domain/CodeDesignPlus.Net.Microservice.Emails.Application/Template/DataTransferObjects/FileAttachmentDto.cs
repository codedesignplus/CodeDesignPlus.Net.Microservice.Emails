namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;

/// <summary>
/// A file of the file storage that a template attaches to its emails.
/// </summary>
public class FileAttachmentDto
{
    /// <summary>
    /// The identifier of the file in the file storage.
    /// </summary>
    /// <example>0b6f5c2e-3d1a-4e8b-9f7c-2a1d4e6b8c90</example>
    public Guid Id { get; set; }

    /// <summary>
    /// The name of the file, as the email shows it.
    /// </summary>
    /// <example>Reglamento de propiedad horizontal.pdf</example>
    public string Name { get; set; } = null!;

    /// <summary>
    /// The folder of the file storage the file was uploaded to.
    /// </summary>
    /// <example>email-templates</example>
    public string Target { get; set; } = null!;
}
