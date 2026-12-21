using EduHub.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduHub.Api.Data.Configurations;

public class RegistrationConfiguration : IEntityTypeConfiguration<Registration>
{
    public void Configure(EntityTypeBuilder<Registration> b)
    {
        b.ToTable("registrations", t => t.HasCheckConstraint(
            "CK_registrations_Status", "\"Status\" IN ('pending', 'confirmed', 'cancelled')"));
        b.HasKey(r => r.Id);

        // Stored as a lowercase string.
        b.Property(r => r.Status)
            .HasMaxLength(20)
            .HasConversion(
                s => s.ToString().ToLowerInvariant(),
                s => Enum.Parse<RegistrationStatus>(s, true));

        b.HasOne(r => r.Course)
            .WithMany(c => c.Registrations)
            .HasForeignKey(r => r.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(r => r.Member)
            .WithMany(m => m.Registrations)
            .HasForeignKey(r => r.MemberId)
            .OnDelete(DeleteBehavior.Restrict);

        // A member can register for a course only once.
        b.HasIndex(r => new { r.CourseId, r.MemberId }).IsUnique();
    }
}
