using CodeDesignPlus.Net.Microservice.Emails.Application.Emails.Commands.SendEmail;
using CodeDesignPlus.Net.Microservice.Emails.AsyncWorker.DomainEvents;
using CodeDesignPlus.Net.Microservice.Emails.Domain;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Repositories;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Services;
using Mediator;

namespace CodeDesignPlus.Net.Microservice.Emails.AsyncWorker.Consumers;

[QueueName<EmailsAggregate>("SendEmailHandler")]
public class SendEmailHandler(
    IMediator mediator,
    IAttachmentDownloader downloader,
    ITemplateRepository templateRepository,
    ILogger<SendEmailHandler> logger
) : IEventHandler<SendEmailDomainEvent>
{
    public async Task HandleAsync(SendEmailDomainEvent data, CancellationToken token)
    {
        var template = await templateRepository.FindByNameAndTenantAsync(data.TemplateName, data.Tenant, token);
        template ??= await templateRepository.FindByNameAndTenantAsync(data.TemplateName, null, token);

        if (template == null)
        {
            logger.LogWarning("Template '{Name}' not found for tenant {Tenant} nor as system template", data.TemplateName, data.Tenant);
            return;
        }

        // Solo los del envío, que son de la copropiedad; los de la plantilla los añade SendEmailCommand.
        var attachments = await downloader.DownloadAsync(data.Attachments, data.Tenant, token);

        await mediator.Send(new SendEmailCommand(
            Guid.NewGuid(),
            template.Id,
            data.To,
            data.Cc,
            data.Bcc,
            template.Subject,
            attachments,
            data.Variables,
            // El contexto del worker no tiene copropiedad: la del evento es la del correo (pendings/680).
            data.Tenant
        ), token);

        logger.LogInformation("Email sent to {To} using template '{Template}'",
            string.Join(",", data.To), data.TemplateName);
    }
}
