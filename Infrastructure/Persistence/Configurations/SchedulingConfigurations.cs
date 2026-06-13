using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SortSchedule.Domain.Entities;
using SortSchedule.Domain.Enums;
using System.Text.Json;

namespace SortSchedule.Infrastructure.Persistence.Configurations;

public sealed class ScheduleConfiguration : IEntityTypeConfiguration<Schedule>
{
    public void Configure(EntityTypeBuilder<Schedule> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(256);

        builder.ComplexProperty(x => x.Score, scoreBuilder =>
        {
            scoreBuilder.Property(s => s.HardScore).HasColumnName("HardScore");
            scoreBuilder.Property(s => s.SoftScore).HasColumnName("SoftScore");
        });

        // Những master data collections này thuộc về toàn hệ thống, không thuộc về 1 schedule cụ thể.
        // EF Core sẽ bỏ qua khi map bảng Schedule. Repository sẽ thủ công load data vào đây.
        builder.Ignore(x => x.Teachers);
        builder.Ignore(x => x.Rooms);
        builder.Ignore(x => x.StudentGroups);
        builder.Ignore(x => x.Subjects);
        builder.Ignore(x => x.Courses);
        builder.Ignore(x => x.TimeSlots);
        builder.Ignore(x => x.CourseSections);
        builder.Ignore(x => x.AvailableWindows);
        builder.Ignore(x => x.LecturerConstraints);

        // Lessons và Conflicts là dữ liệu cụ thể của 1 kịch bản xếp lịch
        builder.HasMany(x => x.Lessons)
            .WithOne()
            .HasForeignKey("ScheduleId")
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Conflicts)
            .WithOne()
            .HasForeignKey(x => x.ScheduleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class CourseSectionConfiguration : IEntityTypeConfiguration<CourseSection>
{
    public void Configure(EntityTypeBuilder<CourseSection> builder)
    {
        builder.HasKey(x => x.Id);
        
        // M2M with StudentGroups
        builder.HasMany(x => x.StudentGroups)
            .WithMany()
            .UsingEntity("CourseSectionStudentGroup");
            
        // 1-N with SectionTeachers
        builder.HasMany(x => x.SectionTeachers)
            .WithOne()
            .HasForeignKey(x => x.CourseSectionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ScheduleConflictConfiguration : IEntityTypeConfiguration<ScheduleConflict>
{
    public void Configure(EntityTypeBuilder<ScheduleConflict> builder)
    {
        builder.HasKey(x => x.Id);
        
        // Store primitive list as JSON string
        builder.Property(x => x.AffectedEntityIds)
            .HasConversion(
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                v => JsonSerializer.Deserialize<List<int>>(v, (JsonSerializerOptions?)null) ?? new List<int>()
            );
    }
}
