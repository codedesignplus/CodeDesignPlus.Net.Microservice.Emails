using System.ComponentModel;
using CodeDesignPlus.Net.Microservice.Emails.Application.Emails.Commands.SendEmail;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Models;
using CodeDesignPlus.Net.Microservice.Emails.Rest.DataTransferObjects;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;
using CodeDesignPlus.Net.Microservice.Emails.Application.Emails.DataTransferObjects;

namespace CodeDesignPlus.Net.Microservice.Emails.Rest.Controllers;

/// <summary>
/// Emails: send an email with a template of the tenant and read the history of the emails sent on its behalf.
/// </summary>
/// <remarks>
/// The history only shows the emails of the tenant of the session. The values of the sensitive variables of a template,
/// such as a temporary password or a code, reach the recipient but are kept masked in the history.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Correos enviados")]
public class EmailController(IMediator mediator) : ControllerBase
{
    /// <summary>
    /// Lists the sent emails
    /// </summary>
    /// <remarks>
    /// Filter, sort and page with the query parameters. For example, the emails the provider rejected:
    /// <c>filters=succeeded=false&amp;orderBy=createdAt</c>. Without a tenant in the session the page is empty.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A page of sent emails.</returns>
    [HttpGet]
    [Description("Consultar los correos enviados")]
    [ProducesResponseType<Pagination<EmailsDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEmails([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAllEmailsQuery(criteria), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets a sent email
    /// </summary>
    /// <remarks>
    /// An email of another tenant answers as if it did not exist.
    /// </remarks>
    /// <param name="id">The identifier of the email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The sent email.</returns>
    [HttpGet("{id}")]
    [Description("Consultar un correo enviado por id")]
    [ProducesResponseType<EmailsDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEmailById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetEmailsByIdQuery(id), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Sends an email with a template
    /// </summary>
    /// <remarks>
    /// The request is a form (<c>multipart/form-data</c>), so it can carry files. Each <c>{{name}}</c> of the subject and
    /// the body of the template is replaced with its value in <c>Values[name]</c>. The email is stored in the history
    /// even when the provider rejects it; <c>succeeded</c> and <c>error</c> in the history tell what happened.
    /// </remarks>
    /// <param name="data">The email.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The email was handed to the provider and stored in the history.</returns>
    [HttpPost]
    [Description("Enviar un correo con una plantilla")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SendEmail([FromForm] SendEmailDto data, CancellationToken cancellationToken)
    {
        var command = new SendEmailCommand(
            data.Id,
            data.IdTemplate,
            data.To,
            data.Cc,
            data.Bcc,
            data.Subject,
            ConvertToAttachments(data.Attachments),
            data.Values
        );

        await mediator.Send(command, cancellationToken);

        return NoContent();
    }
    

    private static List<Attachment> ConvertToAttachments(List<IFormFile> attachments)
    {
        var result = new List<Attachment>();

        foreach (var attachment in attachments)
        {
            using var stream = new MemoryStream();
            attachment.CopyTo(stream);
            var fileBytes = stream.ToArray();

            result.Add(Attachment.Create(attachment.FileName, attachment.ContentType, fileBytes));
        }

        return result;
    }
}