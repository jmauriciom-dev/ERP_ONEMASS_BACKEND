using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using System.Data.Common;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class ParametrizacionContableSqliteTests
{
    [Fact]
    public async Task CrearPAGO_PROVEEDORConsultaColumnaMonedaHabilitadaEnEsquemaRelacional()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await connection.OpenAsync();
        await CrearEsquemaAsync(connection);
        var commandCapture = new SqlCommandCapture();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .AddInterceptors(commandCapture)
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
        Assert.Contains(commandCapture.Commands, command => command.Contains("Habilitada", StringComparison.Ordinal));
        Assert.Contains(commandCapture.Commands, command => command.Contains("FechaInicio", StringComparison.Ordinal));
        Assert.Contains(commandCapture.Commands, command => command.Contains("INSERT INTO \"ParametrizacionContable\"", StringComparison.Ordinal));
        Assert.Contains(commandCapture.Commands, command => command.Contains("SELECT", StringComparison.Ordinal) && command.Contains("\"RowVersion\"", StringComparison.Ordinal));
    }

    private static async Task CrearEsquemaAsync(SqliteConnection connection)
    {
        var statements = new[]
        {
            "CREATE TABLE CuentaContable (CuentaContableId INTEGER NOT NULL PRIMARY KEY, Codigo TEXT NOT NULL UNIQUE CHECK(length(Codigo) <= 20), Nombre TEXT NOT NULL CHECK(length(Nombre) <= 200), NaturalezaCodigo TEXT NOT NULL CHECK(length(NaturalezaCodigo) <= 20), PermiteMovimiento INTEGER NOT NULL, VersionPlanContable TEXT NOT NULL DEFAULT 'PCGE_2019', VigenciaDesde TEXT NULL, VigenciaHasta TEXT NULL, TipoCuenta TEXT NULL, Nivel INTEGER NOT NULL DEFAULT 1, CuentaPadreId INTEGER NULL, RequiereTercero INTEGER NOT NULL DEFAULT 0, RequiereCentroCosto INTEGER NOT NULL DEFAULT 0, RequiereSucursal INTEGER NOT NULL DEFAULT 0, RequiereDocumento INTEGER NOT NULL DEFAULT 0, MonedaPermitida TEXT NULL, Estado TEXT NOT NULL DEFAULT 'ACTIVA', FechaCreacion TEXT NOT NULL, CreadoPorUsuarioId INTEGER NULL, FechaModificacion TEXT NULL, ModificadoPorUsuarioId INTEGER NULL, Habilitado INTEGER NOT NULL, RowVersion BLOB NOT NULL DEFAULT X'0000000000000000', FOREIGN KEY(CuentaPadreId) REFERENCES CuentaContable(CuentaContableId))",
            "CREATE TABLE Moneda (MonedaCodigo TEXT NOT NULL PRIMARY KEY CHECK(length(MonedaCodigo) = 3), Nombre TEXT NOT NULL CHECK(length(Nombre) <= 50), Simbolo TEXT NOT NULL CHECK(length(Simbolo) <= 5), EsMonedaBase INTEGER NOT NULL, Habilitada INTEGER NOT NULL)",
            "CREATE TABLE Sucursal (Id INTEGER NOT NULL PRIMARY KEY, Codigo TEXT NOT NULL, Nombre TEXT NOT NULL, TipoSucursal TEXT NOT NULL, Activo INTEGER NOT NULL DEFAULT 1, Habilitado INTEGER NOT NULL DEFAULT 1)",
            "CREATE TABLE CentroCosto (CentroCostoId INTEGER NOT NULL PRIMARY KEY, Codigo TEXT NOT NULL UNIQUE CHECK(length(Codigo) <= 20), Nombre TEXT NOT NULL CHECK(length(Nombre) <= 150), Descripcion TEXT NULL CHECK(Descripcion IS NULL OR length(Descripcion) <= 250), CentroCostoPadreId INTEGER NULL, FOREIGN KEY(CentroCostoPadreId) REFERENCES CentroCosto(CentroCostoId))",
            "CREATE TABLE ParametrizacionContable (ParametrizacionContableId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, TipoOperacionCodigo TEXT NOT NULL CHECK(length(TipoOperacionCodigo) <= 40), TipoMovimientoCodigo TEXT NULL CHECK(TipoMovimientoCodigo IS NULL OR length(TipoMovimientoCodigo) <= 40), CuentaDebeId INTEGER NOT NULL, CuentaHaberId INTEGER NOT NULL, CentroCostoId INTEGER NULL, SucursalId INTEGER NULL, TipoDocumento TEXT NULL, MonedaCodigo TEXT NULL CHECK(MonedaCodigo IS NULL OR length(MonedaCodigo) = 3), FechaInicio TEXT NOT NULL, FechaFin TEXT NULL, FechaCreacion TEXT NOT NULL, CreadoPorUsuarioId INTEGER NULL, FechaModificacion TEXT NULL, ModificadoPorUsuarioId INTEGER NULL, Habilitado INTEGER NOT NULL, RowVersion BLOB NOT NULL DEFAULT X'0000000000000000', CHECK(FechaFin IS NULL OR FechaFin >= FechaInicio), FOREIGN KEY(CuentaDebeId) REFERENCES CuentaContable(CuentaContableId), FOREIGN KEY(CuentaHaberId) REFERENCES CuentaContable(CuentaContableId), FOREIGN KEY(CentroCostoId) REFERENCES CentroCosto(CentroCostoId), FOREIGN KEY(SucursalId) REFERENCES Sucursal(Id), FOREIGN KEY(MonedaCodigo) REFERENCES Moneda(MonedaCodigo))",
            "CREATE TABLE ParametrizacionContableDetalle (ParametrizacionContableDetalleId INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, ParametrizacionContableId INTEGER NOT NULL, Orden INTEGER NOT NULL CHECK(Orden > 0), TipoLinea TEXT NOT NULL CHECK(TipoLinea IN ('DEBE', 'HABER')), Concepto TEXT NOT NULL, CuentaContableId INTEGER NOT NULL, FormulaImporte TEXT NULL, RequiereCentroCosto INTEGER NOT NULL DEFAULT 0, RequiereTercero INTEGER NOT NULL DEFAULT 0, Habilitado INTEGER NOT NULL DEFAULT 1, FOREIGN KEY(ParametrizacionContableId) REFERENCES ParametrizacionContable(ParametrizacionContableId), FOREIGN KEY(CuentaContableId) REFERENCES CuentaContable(CuentaContableId))",
            "CREATE INDEX IX_ParametrizacionContable_CentroCostoId ON ParametrizacionContable(CentroCostoId)",
            "CREATE INDEX IX_ParametrizacionContable_CuentaDebeId ON ParametrizacionContable(CuentaDebeId)",
            "CREATE INDEX IX_ParametrizacionContable_CuentaHaberId ON ParametrizacionContable(CuentaHaberId)",
            "CREATE INDEX IX_ParametrizacionContable_MonedaCodigo ON ParametrizacionContable(MonedaCodigo)",
            "CREATE INDEX IX_ParametrizacionContable_TipoOperacionCodigo_MonedaCodigo_Habilitado_FechaInicio_FechaFin ON ParametrizacionContable(TipoOperacionCodigo, MonedaCodigo, Habilitado, FechaInicio, FechaFin)"
        };

        foreach (var statement in statements)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = statement;
            await command.ExecuteNonQueryAsync();
        }
    }

    private sealed class SqlCommandCapture : DbCommandInterceptor
    {
        public List<string> Commands { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return ValueTask.FromResult(result);
        }

        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            Commands.Add(command.CommandText);
            return ValueTask.FromResult(result);
        }
    }
}
