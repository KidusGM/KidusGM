using Microsoft.EntityFrameworkCore;
using PMS.Models;

namespace PMS.Data;

public class PmsDbContext : DbContext
{
    public PmsDbContext(DbContextOptions<PmsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Position> Positions => Set<Position>();

    public DbSet<PerformanceGoal> PerformanceGoals => Set<PerformanceGoal>();

    public DbSet<PerformanceTarget> PerformanceTargets => Set<PerformanceTarget>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Position>(entity =>
        {
            entity.ToTable("Positions");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(200);
        });

        modelBuilder.Entity<PerformanceGoal>(entity =>
        {
            entity.ToTable("PerformanceGoals");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.GoalObjective)
                .IsRequired()
                .HasMaxLength(1000);

            entity.Property(x => x.TargetPeriod)
                .HasMaxLength(100);

            entity.HasOne(x => x.Position)
                .WithMany(x => x.PerformanceGoals)
                .HasForeignKey(x => x.PositionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PerformanceTarget>(entity =>
        {
            entity.ToTable("PerformanceTargets");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Target)
                .HasMaxLength(500);

            entity.Property(x => x.TargetDefinition)
                .HasMaxLength(2000);

            entity.Property(x => x.KPI)
                .HasMaxLength(500);

            entity.Property(x => x.Weight)
                .HasPrecision(10, 2);

            entity.Property(x => x.TargetRule)
                .IsRequired()
                .HasMaxLength(20);

            entity.Property(x => x.ActualValue)
                .HasPrecision(18, 4);

            entity.Property(x => x.AchievementPercent)
                .HasPrecision(18, 4);

            entity.Property(x => x.Score)
                .HasPrecision(18, 4);

            entity.HasOne(x => x.Goal)
                .WithMany(x => x.Targets)
                .HasForeignKey(x => x.GoalId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}