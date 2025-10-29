using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using mojoPortal.Data.EFCore.Entities;

namespace mojoPortal.Data.EFCore.Configurations;

/// <summary>
/// Entity configuration for CommentEntity mapping to mp_Comments table
/// </summary>
public class CommentEntityConfiguration : IEntityTypeConfiguration<CommentEntity>
{
    public void Configure(EntityTypeBuilder<CommentEntity> builder)
    {
        // Table mapping
        builder.ToTable("mp_Comments");

        // Primary key
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id)
            .HasColumnName("Guid")
            .IsRequired()
            .ValueGeneratedOnAdd();

        // String properties with length constraints
        builder.Property(e => e.Title)
            .HasColumnName("Title")
            .HasMaxLength(255)
            .IsRequired(false);

        builder.Property(e => e.UserComment)
            .HasColumnName("UserComment")
            .IsRequired(false);

        builder.Property(e => e.UserName)
            .HasColumnName("UserName")
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(e => e.UserEmail)
            .HasColumnName("UserEmail")
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(e => e.UserUrl)
            .HasColumnName("UserUrl")
            .HasMaxLength(255)
            .IsRequired(false);

        builder.Property(e => e.UserIp)
            .HasColumnName("UserIp")
            .HasMaxLength(50)
            .IsRequired(false);

        // Guid properties
        builder.Property(e => e.ParentGuid)
            .HasColumnName("ParentGuid")
            .IsRequired();

        builder.Property(e => e.SiteGuid)
            .HasColumnName("SiteGuid")
            .IsRequired();

        builder.Property(e => e.FeatureGuid)
            .HasColumnName("FeatureGuid")
            .IsRequired();

        builder.Property(e => e.ModuleGuid)
            .HasColumnName("ModuleGuid")
            .IsRequired();

        builder.Property(e => e.ContentGuid)
            .HasColumnName("ContentGuid")
            .IsRequired();

        builder.Property(e => e.UserGuid)
            .HasColumnName("UserGuid")
            .IsRequired();

        // DateTime properties with default values
        builder.Property(e => e.CreatedUtc)
            .HasColumnName("CreatedUtc")
            .IsRequired()
            .ValueGeneratedOnAdd();

        builder.Property(e => e.LastModUtc)
            .HasColumnName("LastModUtc")
            .IsRequired()
            .ValueGeneratedOnAdd();

        // Moderation properties
        builder.Property(e => e.ModerationStatus)
            .HasColumnName("ModerationStatus")
            .IsRequired()
            .HasDefaultValue((byte)1);

        builder.Property(e => e.ModeratedBy)
            .HasColumnName("ModeratedBy")
            .IsRequired(false);

        builder.Property(e => e.ModerationReason)
            .HasColumnName("ModerationReason")
            .HasMaxLength(255)
            .IsRequired(false);

        // Self-referencing relationship for hierarchical comments
        builder.HasOne(e => e.Parent)
            .WithMany(e => e.Children)
            .HasForeignKey(e => e.ParentGuid)
            .OnDelete(DeleteBehavior.Restrict);

        // Indexes for performance
        builder.HasIndex(e => e.ContentGuid)
            .HasDatabaseName("IX_mp_Comments_ContentGuid");

        builder.HasIndex(e => e.SiteGuid)
            .HasDatabaseName("IX_mp_Comments_SiteGuid");

        builder.HasIndex(e => e.ParentGuid)
            .HasDatabaseName("IX_mp_Comments_ParentGuid");

        builder.HasIndex(e => e.CreatedUtc)
            .HasDatabaseName("IX_mp_Comments_CreatedUtc");
    }
}
