using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using System;

namespace CsvWpfApp.Models
{
// Inherits Entity Frame
public class AppDbContext : DbContext
{
    public DbSet<Record> Records => Set<Record>();

    // Connection configuration
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer(
            "Server=localhost\\SQLEXPRESS;Database=CsvDb;Trusted_Connection=True;TrustServerCertificate=True");
    }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.Entity<Record>(entity =>
        {
            // Indexes for optimization
            entity.HasIndex(r => r.Date);
            entity.HasIndex(r => r.City);
            entity.HasIndex(r => r.LastName);
            entity.HasIndex(r => new { r.City, r.Date });
            
            // Field length restriction
            entity.Property(r => r.FirstName)
                .IsRequired()
                .HasMaxLength(100);
                
            entity.Property(r => r.LastName)
                .IsRequired()
                .HasMaxLength(100);
                
            entity.Property(r => r.SurName)
                .HasMaxLength(100);
                
            entity.Property(r => r.City)
                .IsRequired()
                .HasMaxLength(100);
                
            entity.Property(r => r.Country)
                .IsRequired()
                .HasMaxLength(100);
        });
    }
    
    // Connection string
    public string? GetConnectionString()
    {
        return this.Database.GetConnectionString();
    }
}
}