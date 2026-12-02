using Kmg.Lumini.LeadGenSearch.Api;
using Kmg.Lumini.LeadGenSearch.Application;
using Kmg.Lumini.LeadGenSearch.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication(builder.Configuration);
builder.AddInfrastructure();
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();

// Creates the schema and applies pending migrations before the first request.
await app.MigrateDatabaseAsync();

// The service runs LeadGen's searches and keeps their history (spec LG-005); its HTTP API is
// the searches, which the LeadGen BFF proxies. The default endpoints are its health checks.
app.MapDefaultEndpoints();
app.UseApi();

app.Run();
