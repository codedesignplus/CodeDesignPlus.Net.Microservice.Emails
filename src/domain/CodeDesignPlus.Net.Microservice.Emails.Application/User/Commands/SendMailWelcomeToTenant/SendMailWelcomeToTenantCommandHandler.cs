using CodeDesignPlus.Net.Microservice.Emails.Application.Emails.Commands.SendEmail;
using CodeDesignPlus.Net.Microservice.Emails.Domain.Enums;

namespace CodeDesignPlus.Net.Microservice.Emails.Application.User.Commands.SendMailWelcomeToTenant;

/// <summary>
/// Sends a "welcome to {tenant}" email to a user that has just been associated with a tenant.
/// Triggered by the AsyncWorker consumer of <c>TenantAddedDomainEvent</c> (ms-users).
/// Uses the <c>InvitationToOrganization</c> template — distinct from <c>PasswordTemp</c>
/// which carries the Azure AD temporary password.
/// </summary>
/// <remarks>
/// The year in the footer is the one of the tenant's calendar, not UTC's: on the night of December 31 in America UTC is
/// already in the next year (Kappali pendings/793).
/// </remarks>
public class SendMailWelcomeToTenantCommandHandler(ITemplateRepository templateRepository, IMediator mediator, ITenantCalendar calendar) : ICommandHandler<SendMailWelcomeToTenantCommand>
{
    public async ValueTask<Unit> Handle(SendMailWelcomeToTenantCommand request, CancellationToken cancellationToken)
    {
        ApplicationGuard.IsNull(request, Errors.InvalidRequest);

        // Whoever bought the tenant was not invited to it: they get "your tenant is ready" (pendings/069).
        var (templateName, missing) = request.ByPurchase
            ? (nameof(TypeTemplate.TenantReady), Errors.TemplateTenantReadyNotFound)
            : (nameof(TypeTemplate.InvitationToOrganization), Errors.TemplateInvitationToOrganizationNotFound);

        var template = await templateRepository.FindByNameAndTenantAsync(templateName, null, cancellationToken);

        ApplicationGuard.IsNull(template, missing);

        var today = await calendar.TodayAsync(request.TenantId, cancellationToken);

        var sendMailCommand = new SendEmailCommand(
            request.Id,
            template.Id,
            [request.Email],
            [],
            [],
            template.Subject,
            [],
            new Dictionary<string, string>
            {
                { "display_name", request.DisplayName ?? request.Email },
                { "organization_name", request.TenantName },
                { "current_year", today.Year.ToString(System.Globalization.CultureInfo.InvariantCulture) },
            });

        await mediator.Send(sendMailCommand, cancellationToken);

        return Unit.Value;
    }
}
