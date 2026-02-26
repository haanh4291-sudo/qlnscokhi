using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using QLNSCoKhi.Models;

namespace QLNSCoKhi.Data
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser, IdentityRole, string>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Department> Departments { get; set; } = default!;
        public DbSet<Position> Positions { get; set; } = default!;
        public DbSet<Employee> Employees { get; set; } = default!;
        public DbSet<Shift> Shifts { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ============================
            // Department UNIQUE: Code
            // ============================
            builder.Entity<Department>()
                .HasIndex(d => d.Code)
                .IsUnique();

            // ============================
            // Shift UNIQUE: Code
            // ============================
            builder.Entity<Shift>()
                .HasIndex(s => s.Code)
                .IsUnique();

            builder.Entity<Shift>()
                .Property(s => s.Code)
                .HasMaxLength(20);

            builder.Entity<Shift>()
                .Property(s => s.Name)
                .HasMaxLength(100);

            // ============================
            // Employee - IdentityUser (1-1)
            // ============================
            builder.Entity<Employee>()
                .HasIndex(e => e.UserId)
                .IsUnique();

            builder.Entity<Employee>()
                .HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Employee>(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // ============================
            // Employee - Department (N-1)
            // ============================
            builder.Entity<Employee>()
                .HasOne(e => e.Department)
                .WithMany()
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // ============================
            // Employee - Position (N-1)
            // ============================
            builder.Entity<Employee>()
                .HasOne(e => e.Position)
                .WithMany()
                .HasForeignKey(e => e.PositionId)
                .OnDelete(DeleteBehavior.Restrict);

            // ============================
            // UNIQUE: EmployeeCode (lọc null)
            // ============================
            builder.Entity<Employee>()
                .HasIndex(e => e.EmployeeCode)
                .IsUnique()
                .HasFilter("[EmployeeCode] IS NOT NULL");
        }
    }
}