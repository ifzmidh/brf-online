using BrfOnline.Entities;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{

  // Tambahkan DbSet untuk entitas yang mau disimpan ke SQL Server, contoh:             
  // public DbSet<Model> Criteria => Set<>(Model);
  public DbSet<Users> Users => Set<Users>();
  public DbSet<UsersAuth> UsersAuth => Set<UsersAuth>();
  public DbSet<Roles> Roles => Set<Roles>();
  public DbSet<Departements> Departements => Set<Departements>();

  public DbSet<Brf> Brfs => Set<Brf>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<Roles>(entity =>
    {
      entity.HasKey(r => r.Id);
      entity.HasIndex(r => r.Code).IsUnique();
      entity.Property(r => r.Code).HasMaxLength(50);
      entity.Property(r => r.Name).HasMaxLength(150);
    });

    modelBuilder.Entity<Departements>(entity =>
    {
      entity.HasKey(d => d.Id);
      entity.HasIndex(d => d.Code).IsUnique();
      entity.Property(d => d.Code).HasMaxLength(50);
      entity.Property(d => d.Name).HasMaxLength(150);
    });

    modelBuilder.Entity<Users>(entity =>
    {
      entity.HasKey(u => u.Id);
      entity.Property(u => u.FullName).HasMaxLength(150);

      entity.HasOne(u => u.Role)
                  .WithMany()
                  .HasForeignKey(u => u.RoleId)
                  .OnDelete(DeleteBehavior.Restrict);

      entity.HasOne(u => u.Department)
                  .WithMany()
                  .HasForeignKey(u => u.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);
    });

    modelBuilder.Entity<UsersAuth>(entity =>
    {
      entity.HasKey(a => a.Id);
      entity.HasIndex(a => a.Email).IsUnique();
      entity.Property(a => a.Email).HasMaxLength(256);

      entity.HasOne(a => a.User)
                  .WithOne()
                  .HasForeignKey<UsersAuth>(a => a.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
    });
  }
}