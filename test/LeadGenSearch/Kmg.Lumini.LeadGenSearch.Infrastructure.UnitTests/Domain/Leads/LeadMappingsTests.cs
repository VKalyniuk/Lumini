using Kmg.Lumini.LeadGenSearch.Domain.Businesses;
using Kmg.Lumini.LeadGenSearch.Domain.Leads;
using Kmg.Lumini.LeadGenSearch.Infrastructure.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Kmg.Lumini.LeadGenSearch.Infrastructure.UnitTests.Domain.Leads;

// Spec LG-008, rules 1, 6 and 8. The model is built only, the way the service builds it; nothing
// connects. That the database enforces these keys waits for the integration tier.
public sealed class LeadMappingsTests
{
    [Fact]
    public void LeadMappings_ConstraintsAndColumns_EnforceDeclaredUniquenessAndLocalReferences()
    {
        var options = new DbContextOptionsBuilder<LeadGenSearchWriteDbContext>()
            .UseNpgsql("Host=no-such-host.invalid;Database=none")
            .UseSnakeCaseNamingConvention()
            .Options;
        using var context = new LeadGenSearchWriteDbContext(options);
        var model = context.GetService<IDesignTimeModel>().Model;

        var identities = model.FindEntityType(typeof(BusinessIdentity)).ShouldNotBeNull();
        identities.GetTableName().ShouldBe("business_identities");
        identities.GetSchema().ShouldBe("leadgensearch");
        Columns(identities).ShouldBe(["id", "source", "source_place_id"], ignoreOrder: true);
        var identityKey = identities.GetIndexes().ShouldHaveSingleItem();
        identityKey.IsUnique.ShouldBeTrue();
        Columns(identityKey.Properties).ShouldBe(["source", "source_place_id"]);

        var leads = model.FindEntityType(typeof(Lead)).ShouldNotBeNull();
        leads.GetTableName().ShouldBe("leads");
        leads.GetSchema().ShouldBe("leadgensearch");
        Columns(leads).ShouldBe(
            ["id", "organization_id", "business_id", "source_search_id", "status", "note", "created_at", "updated_at"],
            ignoreOrder: true);
        leads.FindProperty(nameof(Lead.Note)).ShouldNotBeNull().GetMaxLength().ShouldBe(Lead.NoteMaxLength);
        leads.GetProperties().ShouldNotContain(property => property.IsConcurrencyToken);

        var unique = leads.GetIndexes().Where(index => index.IsUnique).ShouldHaveSingleItem();
        Columns(unique.Properties).ShouldBe(["organization_id", "business_id"]);

        var list = leads.GetIndexes()
            .Where(index => !index.IsUnique && index.Properties[0].GetColumnName() == "organization_id")
            .ShouldHaveSingleItem();
        Columns(list.Properties).ShouldBe(["organization_id", "created_at", "id"]);
        list.IsDescending.ShouldBe([false, true, false]);

        // Only this service's own rows are referenced, and deleting them is restricted; the
        // organization is Access's and is held by value.
        var references = leads.GetForeignKeys()
            .ToDictionary(key => key.PrincipalEntityType.GetTableName()!, key => key);
        references.Keys.ShouldBe(["business_identities", "searches"], ignoreOrder: true);
        Columns(references["business_identities"].Properties).ShouldBe(["business_id"]);
        Columns(references["searches"].Properties).ShouldBe(["source_search_id"]);
        references.Values.ShouldAllBe(key => key.DeleteBehavior == DeleteBehavior.Restrict);
    }

    private static string[] Columns(IEntityType entity) => Columns(entity.GetProperties().ToList());

    private static string[] Columns(IReadOnlyList<IProperty> properties) =>
        properties.Select(property => property.GetColumnName()).ToArray();
}
