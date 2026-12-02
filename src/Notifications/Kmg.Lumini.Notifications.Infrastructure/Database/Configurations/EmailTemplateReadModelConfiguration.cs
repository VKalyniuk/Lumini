using Kmg.Lumini.BuildingBlocks.Infrastructure.Persistence;
using Kmg.Lumini.Notifications.Application.EmailTemplates.ReadModels;
using Kmg.Lumini.Notifications.Infrastructure.Domain.Templates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Kmg.Lumini.Notifications.Infrastructure.Database.Configurations;

/// <summary>Read-side mapping for <see cref="EmailTemplateReadModel"/> (the <c>email_templates</c> table).</summary>
internal sealed class EmailTemplateReadModelConfiguration
    : IEntityTypeConfiguration<EmailTemplateReadModel>, IReadModelConfiguration
{
    public void Configure(EntityTypeBuilder<EmailTemplateReadModel> builder)
    {
        builder.ToTable(EmailTemplateConfiguration.Table);

        builder.HasKey(template => template.Id);
        builder.Property(template => template.Id).ValueGeneratedNever();
        builder.Property(template => template.Kind).HasConversion<int>();
        builder.Property(template => template.Subject).IsRequired();
        builder.Property(template => template.TextBody).IsRequired();
    }
}
