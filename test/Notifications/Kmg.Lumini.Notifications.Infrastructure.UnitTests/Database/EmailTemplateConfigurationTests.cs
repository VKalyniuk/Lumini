using Kmg.Lumini.Notifications.Domain.Templates;
using Kmg.Lumini.Notifications.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kmg.Lumini.Notifications.Infrastructure.UnitTests.Database;

// A mapping that drifts from the migration fails only at runtime, as SQL. This reads the
// mapping out of the model instead. The context is built without the snake-case naming that
// AddWriteDbContext adds, so it reads property names; the migration holds the column names.
public sealed class EmailTemplateConfigurationTests
{
    private static IEntityType Model()
    {
        var options = new DbContextOptionsBuilder<NotificationsWriteDbContext>()
            .UseNpgsql("Host=localhost;Database=none;Username=none;Password=none")
            .Options;
        using var context = new NotificationsWriteDbContext(options);

        return context.Model.FindEntityType(typeof(EmailTemplate)).ShouldNotBeNull();
    }

    [Fact]
    public void EmailTemplateConfiguration_Model_MapsTheTableInTheNotificationsSchema()
    {
        var entity = Model();

        entity.GetTableName().ShouldBe("email_templates");
        entity.GetSchema().ShouldBe("notifications");
        entity.FindPrimaryKey().ShouldNotBeNull().Properties.Single().Name.ShouldBe(nameof(EmailTemplate.Id));
        entity.FindProperty(nameof(EmailTemplate.Subject)).ShouldNotBeNull().GetMaxLength()
            .ShouldBe(EmailTemplate.SubjectMaxLength);
        entity.FindProperty(nameof(EmailTemplate.HtmlBody)).ShouldNotBeNull().IsNullable.ShouldBeTrue();
        entity.FindProperty(nameof(EmailTemplate.TextBody)).ShouldNotBeNull().IsNullable.ShouldBeFalse();
    }

    [Fact]
    public void EmailTemplateConfiguration_Model_IsUniqueByOrganizationAndKind()
    {
        // An organization holds at most one override per kind (spec 027).
        var index = Model().GetIndexes().ShouldHaveSingleItem();

        index.IsUnique.ShouldBeTrue();
        index.Properties.Select(property => property.Name)
            .ShouldBe([nameof(EmailTemplate.OrganizationId), nameof(EmailTemplate.Kind)]);
    }
}
