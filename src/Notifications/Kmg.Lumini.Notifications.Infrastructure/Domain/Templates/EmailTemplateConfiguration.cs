using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Notifications.Domain.Templates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Notifications.Infrastructure.Domain.Templates;

/// <summary>
/// Write-side mapping for the <see cref="EmailTemplate"/> aggregate (the <c>email_templates</c>
/// table): one row per override, unique by organization and kind (spec 027).
/// </summary>
/// <remarks>
/// Nothing is seeded: the defaults live in code (<see cref="EmailTemplateDefaults"/>), and a kind
/// with no override on a recipient's path sends its default. The organization is Access's and has
/// no foreign key here: Notifications removes an organization's overrides when Access reports the
/// organization deleted.
/// </remarks>
internal sealed class EmailTemplateConfiguration : IEntityTypeConfiguration<EmailTemplate>, IWriteModelConfiguration
{
    public const string Table = "email_templates";

    public void Configure(EntityTypeBuilder<EmailTemplate> builder)
    {
        builder.ToTable(Table);

        builder.HasKey(template => template.Id);

        builder.Property(template => template.Id)
            .HasConversion(id => id.Value, value => new EmailTemplateId(value))
            .ValueGeneratedNever();

        builder.Property(template => template.OrganizationId)
            .IsRequired();

        builder.Property(template => template.Kind)
            .HasConversion<int>()
            .IsRequired();

        builder.HasIndex(template => new { template.OrganizationId, template.Kind })
            .IsUnique();

        builder.Property(template => template.Subject)
            .HasMaxLength(EmailTemplate.SubjectMaxLength)
            .IsRequired();

        builder.Property(template => template.TextBody)
            .IsRequired();

        builder.Property(template => template.HtmlBody);

        builder.Ignore(template => template.IsBuiltIn);
    }
}
