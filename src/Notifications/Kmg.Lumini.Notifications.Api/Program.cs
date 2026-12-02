using Kmg.Lumini.Notifications.Api;
using Kmg.Lumini.Notifications.Application;
using Kmg.Lumini.Notifications.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddApplication(builder.Configuration);
builder.AddInfrastructure();
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();

// Same shape as Access's and Customer's, and the same caveat: it runs in every replica, so it
// belongs in a dedicated migration service before this is scaled out.
await app.MigrateDatabaseAsync();

// The service consumes the bus and sends email; its HTTP API is the email templates (spec 026),
// which the BFF proxies. The default endpoints are its health checks.
app.MapDefaultEndpoints();
app.UseApi();

app.Run();
