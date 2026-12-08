using Gamefix.Infraestructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Gamefix.Infraestructure.Data;

public partial class GameFixContext
{
    private Task<bool>? _tablaRepeticionesDisponible;

    public DbSet<HorarioRepeticion> HorariosRepetidos => Set<HorarioRepeticion>();

    public Task<bool> TablaRepeticionesDisponibleAsync() =>
        _tablaRepeticionesDisponible ??= ConsultarTablaRepeticionesAsync();

    private async Task<bool> ConsultarTablaRepeticionesAsync() =>
        await Database.SqlQueryRaw<int>(
            "SELECT CASE WHEN OBJECT_ID(N'dbo.HorarioRepeticion', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
            .SingleAsync() == 1;

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HorarioRepeticion>(entity =>
        {
            entity.ToTable("HorarioRepeticion", "dbo");
            entity.HasIndex(x => new { x.SucursalId, x.DiaSemana, x.FechaInicio, x.FechaFin })
                .HasDatabaseName("IX_HorarioRepeticion_SucursalDiaFechas");
            entity.Property(x => x.HoraApertura).HasPrecision(0);
            entity.Property(x => x.HoraCierre).HasPrecision(0);
            entity.HasOne(x => x.Sucursal).WithMany()
                .HasForeignKey(x => x.SucursalId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
