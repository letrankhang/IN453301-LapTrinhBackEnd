using EduHub.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduHub.Api.Data.Configurations;

public class RegistrationConfiguration : IEntityTypeConfiguration<Registration>
{
    public void Configure(EntityTypeBuilder<Registration> b)
    {
        // TODO(ch3a-T3): table "registrations" with a CHECK constraint on Status
        //   ('pending', 'confirmed', 'cancelled'); primary key Id.
        // TODO(ch3a-T3): store Status as a lowercase string (max length 20): HasConversion in both directions
        //   (ToString().ToLowerInvariant() and Enum.Parse<RegistrationStatus>(s, true)).
        // TODO(ch3a-T3): relationship Registration -> Course (HasOne/WithMany/HasForeignKey, DeleteBehavior.Restrict).
        // TODO(ch3a-T3): relationship Registration -> Member (same pattern).
        // TODO(ch3a-T3): unique index on (CourseId, MemberId).
    }
}
