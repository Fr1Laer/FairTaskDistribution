using FairTask.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FairTask.Core.Data;

/// <summary>
/// FairTask rakenduse andmebaasi kontekst. Olemite Id väärtused määrame
/// mudelite konstruktorites, seega EI tohi EF neid ise genereerida.
/// Grupi liige, ülesanne ja pealkiirdel puudub otsene viide grupile,
/// seega kasutame pagendatud võtmeid (GroupId).
/// </summary>
public class FairTaskDbContext : DbContext
{
    public DbSet<ProjectGroup> Groups => Set<ProjectGroup>();
    public DbSet<GroupMember> Members => Set<GroupMember>();
    public DbSet<ProjectTask> Tasks => Set<ProjectTask>();
    public DbSet<ParentTask> ParentTasks => Set<ParentTask>();
    public DbSet<UserSettings> Settings => Set<UserSettings>();

    public FairTaskDbContext(DbContextOptions<FairTaskDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectGroup>().Property(g => g.Id).ValueGeneratedNever();
        modelBuilder.Entity<GroupMember>().Property(m => m.Id).ValueGeneratedNever();
        modelBuilder.Entity<ProjectTask>().Property(t => t.Id).ValueGeneratedNever();
        modelBuilder.Entity<ParentTask>().Property(p => p.Id).ValueGeneratedNever();
        modelBuilder.Entity<UserSettings>().Property(s => s.Id).ValueGeneratedNever();

        modelBuilder.Entity<ProjectGroup>()
            .HasMany(g => g.Members)
            .WithOne()
            .HasForeignKey("GroupId")
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProjectGroup>()
            .HasMany(g => g.Tasks)
            .WithOne()
            .HasForeignKey("GroupId")
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProjectGroup>()
            .HasOne(g => g.ParentTask)
            .WithOne()
            .HasForeignKey<ParentTask>("GroupId")
            .OnDelete(DeleteBehavior.Cascade);
    }
}