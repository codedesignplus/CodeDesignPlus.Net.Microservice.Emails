namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;

/// <summary>
/// An email template: the subject and the body, with variables as <c>{{name}}</c>, that emails are sent with.
/// </summary>
public class TemplateDto : IDtoBase
{
    /// <summary>
    /// The identifier of the template.
    /// </summary>
    /// <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example>
    public required Guid Id { get; set; }

    /// <summary>
    /// The name of the template.
    /// </summary>
    /// <example>Recordatorio de cuota de administración</example>
    public string Name { get; set; } = null!;

    /// <summary>
    /// The subject of the email, with its variables.
    /// </summary>
    /// <example>Tu cuota de administración de {{month}} vence el {{due_date}}</example>
    public string Subject { get; set; } = null!;

    /// <summary>
    /// The body of the email, with its variables, encoded in Base64.
    /// </summary>
    /// <example>PHA+SG9sYSB7e2Rpc3BsYXlfbmFtZX19LCB0dSBjdW90YSBkZSB7e21vbnRofX0gdmVuY2UgZWwge3tkdWVfZGF0ZX19LjwvcD4=</example>
    public string Body { get; set; } = null!;

    /// <summary>
    /// The address the email is sent from.
    /// </summary>
    /// <example>notify@excellenceforge.com</example>
    public string From { get; set; } = null!;

    /// <summary>
    /// The name the recipient sees as the sender.
    /// </summary>
    /// <example>Conjunto Residencial Las Acacias</example>
    public string Alias { get; set; } = null!;

    /// <summary>
    /// Whether the body is HTML.
    /// </summary>
    /// <example>true</example>
    public bool IsHtml { get; set; }

    /// <summary>
    /// The names of the variables the subject and the body use.
    /// </summary>
    /// <example>["display_name","month","due_date"]</example>
    public List<string> Variables { get; set; } = [];

    /// <summary>
    /// The variables whose values the history keeps masked.
    /// </summary>
    /// <example>[]</example>
    public List<string> SensitiveVariables { get; set; } = [];

    /// <summary>
    /// The files every email sent with the template carries.
    /// </summary>
    public List<FileAttachmentDto> Attachments { get; set; } = [];

    /// <summary>
    /// The tenant the template belongs to. <c>null</c> on the system templates, which every tenant shares.
    /// </summary>
    /// <example>17daab5e-b090-48bd-969a-a7618eb2a726</example>
    public Guid? Tenant { get; set; } = null!;
}