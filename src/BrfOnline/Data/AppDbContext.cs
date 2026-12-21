using BrfOnline.Models;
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

    modelBuilder.Entity<Users>(entity =>
    {
      entity.HasKey(u => u.Id);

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

      entity.HasOne(a => a.User)
                  .WithOne()
                  .HasForeignKey<UsersAuth>(a => a.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
    });
  }
}