namespace CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.DeleteTemplate;

/// <summary>
/// Deletes an email template of the tenant.
/// </summary>
/// <param name="Id">The identifier of the template. <example>7c9e6679-7425-40de-944b-e07fc1f90ae7</example></param>
[DtoGenerator]
public record DeleteTemplateCommand(Guid Id) : ICommand;

public class Validator : AbstractValidator<DeleteTemplateCommand>
{
    public Validator()
    {
        RuleFor(x => x.Id).NotEmpty().NotNull();
    }
}
