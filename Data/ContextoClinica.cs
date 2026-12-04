using Microsoft.EntityFrameworkCore;
using SistemaDeCitasVeterinarias.Models;

namespace SistemaDeCitasVeterinarias.Data;

public class ContextoClinica : DbContext
{
    public ContextoClinica(DbContextOptions<ContextoClinica> options) : base(options) { }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Mascota> Mascotas => Set<Mascota>();
    public DbSet<Veterinario> Veterinarios => Set<Veterinario>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<Provincia> Provincias => Set<Provincia>();
    public DbSet<HorarioVeterinario> HorariosVeterinarios => Set<HorarioVeterinario>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Mascota>()
            .HasOne(m => m.Cliente).WithMany(p => p.Mascotas)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<Cita>()
            .HasOne(c => c.Mascota).WithMany(m => m.Citas)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<Cita>()
            .HasOne(c => c.Veterinario).WithMany(v => v.Citas)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Cita>().Property(c => c.Estado).HasConversion<string>();

        b.Entity<Veterinario>()
            .HasOne(v => v.Provincia).WithMany(p => p.Veterinarios)
            .HasForeignKey(v => v.ProvinciaId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<HorarioVeterinario>()
            .HasOne(h => h.Veterinario).WithMany(v => v.Horarios)
            .HasForeignKey(h => h.VeterinarioId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<HorarioVeterinario>().ToTable("HORARIOS_VETERINARIOS");
        b.Entity<Usuario>().ToTable("USUARIOS");
        b.Entity<Provincia>().ToTable("PROVINCIAS");

        b.Entity<Provincia>().HasIndex(p => p.Nombre).IsUnique();
        b.Entity<HorarioVeterinario>().HasIndex(h => new { h.VeterinarioId, h.Dia }).IsUnique();

        b.Entity<Usuario>().HasIndex(u => u.Correo).IsUnique();
        b.Entity<Cliente>().HasOne(c => c.Usuario).WithOne(u => u.Cliente)
            .HasForeignKey<Cliente>(c => c.UsuarioId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Veterinario>().HasOne(v => v.Usuario).WithOne(u => u.Veterinario)
            .HasForeignKey<Veterinario>(v => v.UsuarioId).OnDelete(DeleteBehavior.SetNull);
    }
}
