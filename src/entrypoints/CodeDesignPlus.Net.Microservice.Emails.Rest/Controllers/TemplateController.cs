using System.ComponentModel;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.CreateTemplate;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.DeleteTemplate;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.GenerateHtmlWithAI;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Commands.UpdateTemplate;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Queries.FindById;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Queries.GetAll;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.Queries.GetSystemTemplates;
using CodeDesignPlus.Net.Core.Abstractions.Models.Pager;
using CodeDesignPlus.Net.Microservice.Emails.Application.Template.DataTransferObjects;

namespace CodeDesignPlus.Net.Microservice.Emails.Rest.Controllers;

/// <summary>
/// Email templates: the subject and the body, with variables as <c>{{name}}</c>, that emails are sent with. Each tenant
/// keeps its own templates; the system templates of the platform are shared by every tenant.
/// </summary>
/// <remarks>
/// The body is returned in Base64.
/// </remarks>
/// <param name="mediator">Mediator instance for sending commands and queries.</param>
/// <param name="mapper">Mapper instance for mapping between DTOs and commands/queries.</param>
[Route("api/[controller]")]
[ApiController]
[Description("Plantillas de correo")]
public class TemplateController(IMediator mediator, IMapper mapper) : ControllerBase
{
    /// <summary>
    /// Lists the templates of the tenant
    /// </summary>
    /// <remarks>
    /// Returns every active template of the tenant of the session in a single page; the filters, the order and the paging
    /// of the query are not applied. The system templates are listed by <c>GET /api/Template/system</c>.
    /// </remarks>
    /// <param name="criteria">Filters, order and paging. Not applied.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The templates of the tenant.</returns>
    [HttpGet]
    [Description("Consultar las plantillas de la copropiedad")]
    [ProducesResponseType<Pagination<TemplateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemplates([FromQuery] C.Criteria criteria, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetAllQuery(criteria), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Lists the system templates
    /// </summary>
    /// <remarks>
    /// The templates of the platform, shared by every tenant: the temporary password, the invitation to a tenant, the
    /// purchase receipts and other notices. Their <c>tenant</c> is <c>null</c>.
    /// </remarks>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The active system templates.</returns>
    [HttpGet("system")]
    [Description("Consultar las plantillas del sistema")]
    [ProducesResponseType<List<TemplateDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSystemTemplates(CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetSystemTemplatesQuery(), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Gets a template
    /// </summary>
    /// <remarks>
    /// Returns a template of the tenant of the session or a system template. A template of another tenant answers as if it
    /// did not exist.
    /// </remarks>
    /// <param name="id">The identifier of the template.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The template.</returns>
    [HttpGet("{id}")]
    [Description("Consultar una plantilla por id")]
    [ProducesResponseType<TemplateDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTemplateById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new FindByIdQuery(id), cancellationToken);

        return Ok(result);
    }

    /// <summary>
    /// Creates a template
    /// </summary>
    /// <remarks>
    /// The template belongs to the tenant of the session. The client generates the identifier, so the request can be sent
    /// again safely after a network failure: a second request with the same identifier changes nothing.
    /// </remarks>
    /// <param name="data">The template.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The template was created.</returns>
    [HttpPost]
    [Description("Crear una plantilla")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CreateTemplate([FromBody] CreateTemplateDto data, CancellationToken cancellationToken)
    {
        await mediator.Send(mapper.Map<CreateTemplateCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Updates a template
    /// </summary>
    /// <remarks>
    /// Replaces the data of a template of the tenant of the session. A template of another tenant answers as if it did not
    /// exist.
    /// </remarks>
    /// <param name="id">The identifier of the template.</param>
    /// <param name="data">The new data of the template.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The template was updated.</returns>
    [HttpPut("{id}")]
    [Description("Actualizar una plantilla")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateTemplate(Guid id, [FromBody] UpdateTemplateDto data, CancellationToken cancellationToken)
    {
        data.Id = id;

        await mediator.Send(mapper.Map<UpdateTemplateCommand>(data), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Deletes a template
    /// </summary>
    /// <remarks>
    /// The files attached to the template are released in the file storage. A template of another tenant answers as if it
    /// did not exist.
    /// </remarks>
    /// <param name="id">The identifier of the template.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The template was deleted.</returns>
    [HttpDelete("{id}")]
    [Description("Eliminar una plantilla")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteTemplate(Guid id, CancellationToken cancellationToken)
    {
        await mediator.Send(new DeleteTemplateCommand(id), cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Writes the HTML of a template with AI
    /// </summary>
    /// <remarks>
    /// Sends the current HTML, the variables it may use and an instruction to an AI model, and returns the new HTML. The
    /// template is not saved. When the generation fails the response is still 200, with <c>success</c> in <c>false</c>
    /// and the current HTML.
    /// </remarks>
    /// <param name="data">The instruction, the current HTML and the variables.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The HTML the model wrote.</returns>
    [HttpPost("ai/generate")]
    [Description("Generar el HTML de una plantilla con IA")]
    [ProducesResponseType<GenerateHtmlWithAIResult>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GenerateHtmlWithAI([FromBody] GenerateHtmlWithAIDto data, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(mapper.Map<GenerateHtmlWithAICommand>(data), cancellationToken);

        return Ok(result);
    }
}