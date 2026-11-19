using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class ParametrizacionContableSqliteTests
{
    [Fact]
    public async Task CrearPAGO_PROVEEDORConsultaColumnaMonedaHabilitadaEnEsquemaRelacional()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await CrearEsquemaAsync(connection);

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new ApplicationDbContext(options);
        db.CuentaContable.AddRange(
            new CuentaContable
            {
                CuentaContableId = 1,
                Codigo = "4212",
                Nombre = "CxP Académica",
                NaturalezaCodigo = "ACREEDORA",
                PermiteMovimiento = true,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
            },
            new CuentaContable
            {
                CuentaContableId = 2,
                Codigo = "1041",
                Nombre = "Banco Académico",
                NaturalezaCodigo = "DEUDORA",
                PermiteMovimiento = true,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                RowVersion = [8, 7, 6, 5, 4, 3, 2, 1]
            });
        db.Moneda.Add(new Moneda
        {
            MonedaCodigo = "PEN",
            Nombre = "Sol",
            Simbolo = "S/",
            EsMonedaBase = true,
            Habilitada = true
        });
        await db.SaveChangesAsync();

        var da = new DAParametrizacionContable(db);
        var created = await da.CrearAsync(new ParametrizacionContableCrearDto
        {
            TipoOperacionCodigo = "PAGO_PROVEEDOR",
            TipoMovimientoCodigo = null,
            CuentaDebeId = 1,
            CuentaHaberId = 2,
            CentroCostoId = null,
            MonedaCodigo = "PEN",
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = null
        }, usuarioId: 42);

        Assert.Equal("PAGO_PROVEEDOR", created.TipoOperacionCodigo);
        Assert.Null(created.TipoMovimientoCodigo);
        Assert.Equal("PEN", created.MonedaCodigo);
        Assert.Null(created.FechaFin);
        Assert.True(await db.ParametrizacionContable.AnyAsync(x => x.ParametrizacionContableId == created.ParametrizacionContableId));
    }

    private static async Task CrearEsquemaAsync(SqliteConnection connection)
    {
        var statements = new[]
        {
            "CREATE TABLE CuentaContable (CuentaContableId INTEGER NOT NULL PRIMARY KEY, Codigo TEXT NOT NULL, Nombre TEXT NOT NULL, NaturalezaCodigo TEXT NOT NULL, PermiteMovimiento INTEGER NOT NULL, FechaCreacion TEXT NOT NULL, CreadoPorUsuarioId INTEGER NULL, FechaModificacion TEXT NULL, ModificadoPorUsuarioId INTEGER NULL, Habilitado INTEGER NOT NULL, RowVersion BLOB NOT NULL DEFAULT X'0000000000000000')",
            "CREATE TABLE Moneda (MonedaCodigo TEXT NOT NULL PRIMARY KEY, Nombre TEXT NOT NULL, Simbolo TEXT NOT NULL, EsMonedaBase INTEGER NOT NULL, Habilitada INTEGER NOT NULL)",
            "CREATE TABLE ParametrizacionContable (ParametrizacionContableId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, TipoOperacionCodigo TEXT NOT NULL, TipoMovimientoCodigo TEXT NULL, CuentaDebeId INTEGER NOT NULL, CuentaHaberId INTEGER NOT NULL, CentroCostoId INTEGER NULL, MonedaCodigo TEXT NULL, FechaInicio TEXT NOT NULL, FechaFin TEXT NULL, FechaCreacion TEXT NOT NULL, CreadoPorUsuarioId INTEGER NULL, FechaModificacion TEXT NULL, ModificadoPorUsuarioId INTEGER NULL, Habilitado INTEGER NOT NULL, RowVersion BLOB NOT NULL DEFAULT X'0000000000000000')"
        };

        foreach (var statement in statements)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = statement;
            await command.ExecuteNonQueryAsync();
        }
    }
}
