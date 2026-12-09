using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using TicketDesk.Api.Data;
using TicketDesk.Api.Middleware;
using TicketDesk.Api.Repositories;
using TicketDesk.Api.Services;

// Program.cs ≈ classe @SpringBootApplication + configuration @Bean, en "top-level statements"
// (pas de classe ni de main() explicites).

var builder = WebApplication.CreateBuilder(args);

// ---------- 1) Enregistrement des services dans le conteneur d'injection (≈ @Bean / @Component) ----------
builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())); // enums en texte dans le JSON

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();   // UI sur /swagger

// Choix du stockage via appsettings.json (≈ application.yml + @ConditionalOnProperty)
var storage = builder.Configuration["Storage"] ?? "InMemory";
if (storage == "Sqlite")
{
    builder.Services.AddDbContext<AppDbContext>(o =>
        o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
    builder.Services.AddScoped<ITicketRepository, EfTicketRepository>();
}
else
{
    builder.Services.AddSingleton<ITicketRepository, InMemoryTicketRepository>();
}

// Durées de vie :  Singleton ≈ scope singleton Spring
//                  Scoped    ≈ @RequestScope (une instance par requête HTTP)
//                  Transient ≈ @Scope("prototype")
builder.Services.AddScoped<ITicketService, TicketService>();

var app = builder.Build();

// ---------- 2) Pipeline HTTP : l'ORDRE des middlewares compte ----------
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())   // ≈ profil Spring "dev" (variable ASPNETCORE_ENVIRONMENT)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

// Création de la base SQLite au démarrage (en vrai projet : migrations EF ≈ Flyway/Liquibase)
if (storage == "Sqlite")
{
    using var scope = app.Services.CreateScope();   // "using" ≈ try-with-resources
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
}

app.Run();

// Rend la classe Program visible pour les tests d'intégration (WebApplicationFactory<Program>)
public partial class Program;
