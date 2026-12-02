using Kmg.Lumini.Customer.Api;
using Kmg.Lumini.Customer.Application;
using Kmg.Lumini.Customer.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication();
builder.AddInfrastructure();
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();

// Same shape as the Access service's, and the same caveat: it runs in every replica, so it
// belongs in a dedicated migration service before this is scaled out. It leaves the shared
// cache's schema to Access, which starts first.
await app.MigrateDatabaseAsync();

app.MapDefaultEndpoints();
app.UseApi();

app.Run();
