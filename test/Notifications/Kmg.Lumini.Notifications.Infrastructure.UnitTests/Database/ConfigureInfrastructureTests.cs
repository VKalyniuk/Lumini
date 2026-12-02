using Kmg.Lumini.BuildingBlocks.Infrastructure.Messaging;
using Kmg.Lumini.Notifications.Application.Emails;
using Kmg.Lumini.Notifications.Infrastructure.Emails;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Database;

public sealed class ConfigureInfrastructureTests
{
    private static IServiceCollection Services()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:notifications"] = "Host=localhost;Port=5433;Database=lumini;Username=lumini;Password=password;Search Path=notifications",
            ["ConnectionStrings:cache"] = "localhost:6379",
            ["ConnectionStrings:messaging"] = "amqp://guest:guest@localhost:5672",
            ["Email:From"] = "Lumini <no-reply@lumini.local>",
        });

        builder.AddInfrastructure();

        return builder.Services;
    }

    [Fact]
    public void AddInfrastructure_ConsumesOnTheNotificationsQueue()
    {
        var queue = Services()
            .Where(descriptor => descriptor.ServiceType == typeof(ConsumerQueue))
            .ShouldHaveSingleItem();

        queue.ImplementationInstance.ShouldBe(new ConsumerQueue("notifications"));
    }

    [Fact]
    public void AddInfrastructure_RegistersTheSmtpSenderAsTheEmailSender()
    {
        var sender = Services()
            .Where(descriptor => descriptor.ServiceType == typeof(IEmailSender))
            .ShouldHaveSingleItem();

        sender.ImplementationType.ShouldBe(typeof(SmtpEmailSender));
    }
}
