using System.Reflection;
using Kmg.Lumini.BuildingBlocks.Sdk.Authorization;
using Kmg.Lumini.BuildingBlocks.Sdk.Commands;
using Kmg.Lumini.BuildingBlocks.Sdk.Queries;
using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Sdk;
using Kmg.Lumini.Notifications.Sdk.EmailTemplates;

namespace Kmg.Lumini.Notifications.Application.UnitTests.EmailTemplates;

// Every template request names EmailTemplate, at Read for a query and Write for a command, and
// acts in the caller's active organization (spec 027). A request that forgot the attribute would
// be refused at runtime.
public class EmailTemplateContractsTests
{
    private static IEnumerable<Type> Contracts(Type kind) =>
        typeof(INotificationsApi).Assembly
            .GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && type.IsAssignableTo(kind));

    private static IEnumerable<Type> Requests() => Contracts(typeof(IBaseQuery)).Concat(Contracts(typeof(IBaseCommand)));

    [Fact]
    public void Requests_EveryTemplateRequest_RequiresEmailTemplatePermission()
    {
        var queries = Contracts(typeof(IBaseQuery)).ToList();
        var commands = Contracts(typeof(IBaseCommand)).ToList();

        queries.Count.ShouldBe(2);
        commands.Count.ShouldBe(2);

        queries.ShouldAllBe(type =>
            type.GetCustomAttribute<RequiresPermissionAttribute>()!.EntityType == EntityType.EmailTemplate
            && type.GetCustomAttribute<RequiresPermissionAttribute>()!.Access == AccessType.Read);
        commands.ShouldAllBe(type =>
            type.GetCustomAttribute<RequiresPermissionAttribute>()!.EntityType == EntityType.EmailTemplate
            && type.GetCustomAttribute<RequiresPermissionAttribute>()!.Access == AccessType.Write);
    }

    [Fact]
    public void Requests_EveryTemplateRequest_TargetsTheActiveOrganization()
    {
        // null is read by the gate as the caller's active organization (spec 027).
        foreach (var type in Requests())
        {
            var request = Activator.CreateInstance(type).ShouldBeAssignableTo<IOrganizationScopedRequest>();

            request.TargetOrganizationId.ShouldBeNull(type.Name);

            // Declared explicitly, so it never travels in a request body.
            type.GetProperty(nameof(IOrganizationScopedRequest.TargetOrganizationId)).ShouldBeNull(type.Name);
        }
    }

    [Fact]
    public void TemplateKind_MirrorsEmailTemplateKind_ByValueAndName()
    {
        var domain = Enum.GetValues<TemplateKind>().ToDictionary(kind => (int)kind, kind => kind.ToString());
        var contract = Enum.GetValues<EmailTemplateKind>().ToDictionary(kind => (int)kind, kind => kind.ToString());

        contract.ShouldBe(domain, ignoreOrder: true);
    }

    [Fact]
    public void NotificationsApi_DeclaresTheNotificationsAudience() =>
        typeof(INotificationsApi).GetCustomAttribute<BuildingBlocks.Sdk.HttpClient.ServiceAudienceAttribute>()!
            .Audience.ShouldBe("lumini:notifications");
}
