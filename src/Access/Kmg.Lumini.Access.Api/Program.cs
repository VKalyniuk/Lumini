using Kmg.Lumini.Access.Api;
using Kmg.Lumini.Access.Application;
using Kmg.Lumini.Access.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication(builder.Configuration);
builder.AddInfrastructure();
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();

// Apply pending migrations on startup. Simplest option for now — see the TODO on
// MigrateDatabaseAsync; move to a dedicated MigrationService before scaling out.
await app.MigrateDatabaseAsync();
await app.SeedAdministratorAsync();

app.MapDefaultEndpoints();
app.UseApi();

app.Run();
