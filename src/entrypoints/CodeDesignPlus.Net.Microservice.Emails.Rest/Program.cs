using CodeDesignPlus.Net.Security.Abstractions;
using CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Services.PdfGenerator;
using CodeDesignPlus.Net.Observability.Extensions;
using CodeDesignPlus.Net.Microservice.Commons.EntryPoints.Rest.Middlewares;
using CodeDesignPlus.Net.Microservice.Commons.EntryPoints.Rest.Resources;
using CodeDesignPlus.Net.Microservice.Commons.EntryPoints.Rest.OpenApi;
using CodeDesignPlus.Net.Microservice.Commons.FluentValidation;
using CodeDesignPlus.Net.Microservice.Commons.HealthChecks;
using CodeDesignPlus.Net.Microservice.Commons.Mediation;
using CodeDesignPlus.Net.Redis.Cache.Extensions;
using CodeDesignPlus.Net.Vault.Extensions;
using NodaTime.Serialization.JsonNet;
using CodeDesignPlus.Net.gRpc.Clients.Extensions;



var builder = WebApplication.CreateSlimBuilder(args);

Serilog.Debugging.SelfLog.Enable(Console.Error);

builder.Host.UseSerilog();

builder.Configuration.AddVault();

builder.Services
    .AddControllers()
    .AddNewtonsoftJson(options =>
    {
        options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Error;
        options.SerializerSettings.ConfigureForNodaTime(DateTimeZoneProviders.Tzdb);
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors();
builder.Services.AddVault(builder.Configuration);
builder.Services.AddRedis(builder.Configuration);
builder.Services.AddMongo<CodeDesignPlus.Net.Microservice.Emails.Infrastructure.Startup>(builder.Configuration);
// EL MEDIDOR DEL PDF SE DECLARA AQUI O NO SALE DEL PROCESO. OpenTelemetry solo exporta los
// Meter que se le nombran: sin esta linea las metricas se emiten y nadie las recoge, que es
// justo como no tenerlas. Son las que dicen cuantos renderizados hay a la vez, cuanto esperan
// en cola y cuantos se descartan por no conseguir hueco.
builder.Services.AddObservability(builder.Configuration, builder.Environment,
    metrics => metrics.AddMeter(PdfGenerator.MeterName));
builder.Services.AddLogger(builder.Configuration);
builder.Services.AddRabbitMQ<CodeDesignPlus.Net.Microservice.Emails.Domain.Startup>(builder.Configuration);
builder.Services.AddServiceBus<CodeDesignPlus.Net.Microservice.Emails.Domain.Startup>(builder.Configuration);
builder.Services.AddMapster();
builder.Services.AddFluentValidation<CodeDesignPlus.Net.Microservice.Emails.Application.Startup>();
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(CodeDesignPlus.Net.Microservice.Emails.Application.Startup)];
});
builder.Services.AddMediatorPipelines();
builder.Services.AddSecurity(builder.Configuration);
builder.Services.AddCoreOpenApi<Program>(builder.Configuration);
builder.Services.AddCache(builder.Configuration);
builder.Services.AddResources<Program>(builder.Configuration);
builder.Services.AddHealthChecksServices();
builder.Services.AddGrpcClients(builder.Configuration);

var app = builder.Build();

app.UseCors(builder => builder
    .AllowAnyOrigin()
    .AllowAnyMethod()
    .AllowAnyHeader()
    // Sin esto el navegador no le deja leer al frontend en qué estado está la licencia (pendings/737).
    .WithExposedHeaders(LicenseHeaders.Status, LicenseHeaders.GraceEnds)
);

app.UseTraceContext();
app.UseLanguageMiddleware();
app.UseExceptionMiddleware();
app.UseHealthChecks();
app.UseCodeErrors();
app.UseCodeErrorsValidation();

app.UseCoreOpenApi();

app.UseHttpsRedirection();

app.UseAuth();

app.MapControllers().RequireAuthorization();

await app.RunAsync();

public partial class Program
{
    protected Program() { }
}
