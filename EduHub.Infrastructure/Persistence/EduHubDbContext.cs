using EduHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Infrastructure.Persistence;

public class EduHubDbContext(DbContextOptions<EduHubDbContext> options) : DbContext(options)
{
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Club> Clubs => Set<Club>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Registration> Registrations => Set<Registration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Member>(b =>
        {
            b.ToTable("members");
            b.HasKey(m => m.Id);
            b.Property(m => m.StudentId).HasMaxLength(20).IsRequired();
            b.HasIndex(m => m.StudentId).IsUnique();
            b.Property(m => m.FullName).HasMaxLength(150).IsRequired();
            b.Property(m => m.Email).HasMaxLength(200).IsRequired();
            b.HasIndex(m => m.Email).IsUnique();
        });

        modelBuilder.Entity<Club>(b =>
        {
            b.ToTable("clubs");
            b.HasKey(c => c.Id);
            b.Property(c => c.Name).HasMaxLength(150).IsRequired();
            b.Property(c => c.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<Event>(b =>
        {
            b.ToTable("events");
            b.HasKey(e => e.Id);
            b.Property(e => e.Name).HasMaxLength(200).IsRequired();
            b.Property(e => e.Description).HasMaxLength(2000);
            b.Property(e => e.Location).HasMaxLength(200);
            b.Property(e => e.Capacity).HasDefaultValue(100);
            b.HasOne<Club>()
                .WithMany()
                .HasForeignKey(e => e.ClubId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Registration>(b =>
        {
            b.ToTable("registrations");
            b.HasKey(r => r.Id);
            b.Property(r => r.Status).HasMaxLength(20).IsRequired();
            b.HasOne<Member>()
                .WithMany()
                .HasForeignKey(r => r.MemberId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne<Event>()
                .WithMany()
                .HasForeignKey(r => r.EventId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(r => new { r.MemberId, r.EventId }).IsUnique();
        });
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (await Clubs.AnyAsync(ct))
            return;

        var techClub = Club.Create("Câu lạc bộ Công nghệ", "Chia sẻ kiến thức lập trình, AI và hệ thống phân tán.");
        var designClub = Club.Create("Câu lạc bộ Thiết kế", "UI/UX, đồ họa và sản phẩm số.");
        var englishClub = Club.Create("Câu lạc bộ Tiếng Anh", "Giao tiếp tiếng Anh học thuật và kỹ năng thuyết trình.");
        Clubs.AddRange(techClub, designClub, englishClub);

        var workshop = Event.Create(
            "Workshop EF Core & PostgreSQL",
            techClub.Id,
            DateTime.UtcNow.AddDays(7),
            capacity: 2,
            description: "Thực hành xây dựng REST API với Clean Architecture (sức chứa nhỏ để demo đầy).",
            location: "Phòng B201");

        var seminar = Event.Create(
            "Seminar Thiết kế API Chuẩn REST",
            designClub.Id,
            DateTime.UtcNow.AddDays(14),
            capacity: 50,
            description: "Giới thiệu ProblemDetails, validation và phân trang.",
            location: "Hội trường A");
        Events.AddRange(workshop, seminar);

        var members = new[]
        {
            Member.Create("SV001", "Nguyễn Văn An", "an.nv@dthu.edu.vn"),
            Member.Create("SV002", "Trần Thị Bình", "binh.tt@dthu.edu.vn"),
            Member.Create("SV003", "Lê Minh Khoa", "khoa.lm@dthu.edu.vn"),
        };
        Members.AddRange(members);

        await SaveChangesAsync(ct);
    }
}
