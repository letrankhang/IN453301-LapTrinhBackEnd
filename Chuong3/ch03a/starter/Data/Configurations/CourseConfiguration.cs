using EduHub.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduHub.Api.Data.Configurations;

public class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> b)
    {
        // TODO(ch3a-T3): table "courses" (optional: CHECK Capacity > 0), primary key Id,
        //   Title required with max length 200, Fee with HasPrecision(18, 2), unique index on Title.
    }
}
