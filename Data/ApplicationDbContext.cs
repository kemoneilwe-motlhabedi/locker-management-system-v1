using AmandlaLockerSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace AmandlaLockerSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    // DbSets
    public DbSet<Admin> Admins { get; set; } = null!;
    public DbSet<Parent> Parents { get; set; } = null!;
    public DbSet<Student> Students { get; set; } = null!;
    public DbSet<Locker> Lockers { get; set; } = null!;
    public DbSet<Booking> Bookings { get; set; } = null!;
    public DbSet<Payment> Payments { get; set; } = null!;
    public DbSet<Grade> Grades { get; set; } = null!;
    public DbSet<ParentStudent> ParentStudents { get; set; } = null!;
    public DbSet<ActivityLog> ActivityLogs { get; set; } = null!;
    public DbSet<EmailLog> EmailLogs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure table names to match your database
        modelBuilder.Entity<Admin>().ToTable("admin");
        modelBuilder.Entity<Parent>().ToTable("parent");
        modelBuilder.Entity<Student>().ToTable("student");
        modelBuilder.Entity<Locker>().ToTable("locker");
        modelBuilder.Entity<Booking>().ToTable("booking");
        modelBuilder.Entity<Payment>().ToTable("payment");
        modelBuilder.Entity<Grade>().ToTable("grade");
        modelBuilder.Entity<ParentStudent>().ToTable("parent_student");
        modelBuilder.Entity<ActivityLog>().ToTable("activity_log");
        modelBuilder.Entity<EmailLog>().ToTable("email_log");

        // Configure primary keys
        modelBuilder.Entity<Admin>()
            .HasKey(a => a.AdminID);

        modelBuilder.Entity<Parent>()
            .HasKey(p => p.ParentID);

        modelBuilder.Entity<Student>()
            .HasKey(s => s.StudentNo);

        modelBuilder.Entity<Locker>()
            .HasKey(l => l.LockerID);

        modelBuilder.Entity<Booking>()
            .HasKey(b => b.BookingID);

        modelBuilder.Entity<Payment>()
            .HasKey(p => p.PaymentID);

        modelBuilder.Entity<Grade>()
            .HasKey(g => g.GradeNo);

        modelBuilder.Entity<ActivityLog>()
            .HasKey(al => al.activity_id);

        modelBuilder.Entity<EmailLog>()
            .HasKey(el => el.EmailLogID);

        // Configure composite key for ParentStudent
        modelBuilder.Entity<ParentStudent>()
            .HasKey(ps => new { ps.ParentID, ps.StudentNo });

        // Configure relationships
        modelBuilder.Entity<ParentStudent>()
            .HasOne(ps => ps.Parent)
            .WithMany(p => p.ParentStudents)
            .HasForeignKey(ps => ps.ParentID);

        modelBuilder.Entity<ParentStudent>()
            .HasOne(ps => ps.Student)
            .WithMany(s => s.ParentStudents)
            .HasForeignKey(ps => ps.StudentNo);

        // Student relationships
        modelBuilder.Entity<Student>()
            .HasOne(s => s.Grade)
            .WithMany()
            .HasForeignKey(s => s.GradeNo);

        modelBuilder.Entity<Student>()
            .HasOne(s => s.Locker)
            .WithMany(l => l.Students)
            .HasForeignKey(s => s.LockerID)
            .IsRequired(false);

        // Booking relationships - FIXED: StudentID is string in database
        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Student)
            .WithMany(s => s.Bookings)
            .HasForeignKey(b => b.StudentID);

        modelBuilder.Entity<Booking>()
            .HasOne(b => b.Locker)
            .WithMany(l => l.Bookings)
            .HasForeignKey(b => b.LockerID)
            .IsRequired(false);

        // Payment relationships - FIXED: ParentID is string in database
        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Parent)
            .WithMany(p => p.Payments)
            .HasForeignKey(p => p.ParentID);

        // ActivityLog relationships
        modelBuilder.Entity<ActivityLog>()
            .HasOne(al => al.Admin)
            .WithMany()
            .HasForeignKey(al => al.admin_id)
            .IsRequired(false);

        // EmailLog relationships - FIXED: ParentID is string in database
        modelBuilder.Entity<EmailLog>()
            .HasOne(el => el.Parent)
            .WithMany()
            .HasForeignKey(el => el.ParentID)
            .IsRequired(false);

        // Configure property types to match database
        modelBuilder.Entity<Parent>()
            .Property(p => p.ParentID)
            .HasMaxLength(20);

        modelBuilder.Entity<Student>()
            .Property(s => s.StudentNo)
            .HasMaxLength(10);

        modelBuilder.Entity<Student>()
            .Property(s => s.GradeNo)
            .HasMaxLength(10);

        modelBuilder.Entity<Grade>()
            .Property(g => g.GradeNo)
            .HasMaxLength(10);

        modelBuilder.Entity<Booking>()
            .Property(b => b.StudentID)
            .HasMaxLength(10);

        modelBuilder.Entity<Payment>()
            .Property(p => p.ParentID)
            .HasMaxLength(20);

        modelBuilder.Entity<EmailLog>()
            .Property(el => el.ParentID)
            .HasMaxLength(20);

        // Seed data for Admin
        modelBuilder.Entity<Admin>().HasData(
            new Admin
            {
                AdminID = 1,
                Name = "Admin",
                Email = "admin@locker.com",
                Password = "$2y$10$cmap2Wb1T.txFNssKdz.reATNahjXmF0YRLzKLK12x8kVxktmBIQ2"
            }
        );

        // Seed Grades
        modelBuilder.Entity<Grade>().HasData(
            new Grade { GradeNo = "Grade1" },
            new Grade { GradeNo = "Grade8" },
            new Grade { GradeNo = "Grade9" },
            new Grade { GradeNo = "Grade10" },
            new Grade { GradeNo = "Grade11" },
            new Grade { GradeNo = "Grade12" }
        );
    }
}