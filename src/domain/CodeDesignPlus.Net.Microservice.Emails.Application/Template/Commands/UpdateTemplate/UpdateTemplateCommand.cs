using CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;

namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.UpdateTemplate;

/// <summary>
/// Replaces the data of an email template of the tenant.
/// </summary>
/// <param name="Id">The identifier of the template. Taken from the route; the value in the body is ignored. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
/// <param name="Name">The name of the template, as the screens show it. <example>Recordatorio de cuota de administración</example></param>
/// <param name="Subject">The subject of the email. It can use the variables of the template as <c>{{name}}</c>. <example>Tu cuota de administración de {{month}} vence el {{due_date}}</example></param>
/// <param name="Body">The body of the email, with the variables as <c>{{name}}</c>. It can be sent as it is or encoded in Base64; it is stored and returned in Base64. <example>&lt;p&gt;Hola {{display_name}}, tu cuota de {{month}} por {{amount}} vence el {{due_date}}. Tu código de acceso al portal es {{access_code}}.&lt;/p&gt;</example></param>
/// <param name="Variables">The names of the variables the subject and the body use, without the braces. <example>["display_name","month","amount","due_date","access_code"]</example></param>
/// <param name="Attachments">The files every email sent with the template carries. They must be uploaded first to the file storage.</param>
/// <param name="From">The address the email is sent from. <example>notify@excellenceforge.com</example></param>
/// <param name="Alias">The name the recipient sees as the sender. <example>Conjunto Residencial Las Acacias</example></param>
/// <param name="IsHtml">Whether the body is HTML. When <c>false</c>, the email is sent as plain text. <example>true</example></param>
/// <param name="SensitiveVariables">The variables whose values are secret, such as a temporary password or a code. The email carries the real value; the history keeps it masked. Each one must be in <c>variables</c>. When it is not sent, the sensitive variables already declared that are still in <c>variables</c> are kept. <example>["access_code"]</example></param>
[DtoGenerator]
public record UpdateTemplateCommand(Guid Id, string Name, string Subject, string Body, List<string> Variables, List<FileAttachmentDto> Attachments, string From, string Alias, bool IsHtml, List<string>? SensitiveVariables) : ICommand;

public class Validator : AbstractValidator<UpdateTemplateCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
        RuleFor(x => x.Name).NotEmpty().NotNull();
        RuleFor(x => x.Subject).NotEmpty().NotNull();
        RuleFor(x => x.Body).NotEmpty().NotNull();
        RuleFor(x => x.From).NotEmpty().NotNull();
        RuleFor(x => x.Alias).NotEmpty().NotNull();
    }
}
