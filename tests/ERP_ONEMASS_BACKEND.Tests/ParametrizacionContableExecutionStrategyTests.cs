using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class ParametrizacionContableExecutionStrategyTests
{
    [Fact]
    public async Task SqlServerRetryingStrategyReproducesFailureForQueryInsideManualTransaction()
    {
        await using var connection = new StrategyTestConnection();
        var options = CreateSqlServerOptions(connection);
        await using var db = new ApplicationDbContext(options);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => db.CuentaContable.AnyAsync());

        Assert.Contains("execution strategy", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("user-initiated transactions", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CrearAsyncExecutesQueriesInsideTheSqlServerRetryingStrategy()
    {
        await using var connection = new StrategyTestConnection();
        var options = CreateSqlServerOptions(connection);
        await using var db = new ApplicationDbContext(options);
        var da = new DAParametrizacionContable(db);
        var dto = new ParametrizacionContableCrearDto
        {
            TipoOperacionCodigo = "PAGO_PROVEEDOR",
            TipoMovimientoCodigo = null,
            CuentaDebeId = 1,
            CuentaHaberId = 2,
            CentroCostoId = null,
            MonedaCodigo = "PEN",
            FechaInicio = new DateOnly(2026, 1, 1),
            FechaFin = null
        };

        await Assert.ThrowsAsync<CommandCreationReachedException>(
            () => da.CrearAsync(dto, usuarioId: 42));
    }

    private static DbContextOptions<ApplicationDbContext> CreateSqlServerOptions(DbConnection connection) =>
        new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connection, sql => sql.EnableRetryOnFailure())
            .Options;

    private sealed class StrategyTestConnection : DbConnection
    {
        private ConnectionState _state;

        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "StrategyTest";
        public override string DataSource => "StrategyTest";
        public override string ServerVersion => "16.0";
        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName) { }
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() => _state = ConnectionState.Open;

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            new StrategyTestTransaction(this, isolationLevel);

        protected override DbCommand CreateDbCommand() => throw new CommandCreationReachedException();
    }

    private sealed class StrategyTestTransaction(DbConnection connection, IsolationLevel isolationLevel) : DbTransaction
    {
        public override IsolationLevel IsolationLevel => isolationLevel;
        protected override DbConnection DbConnection => connection;
        public override void Commit() { }
        public override void Rollback() { }
    }

    private sealed class CommandCreationReachedException : Exception
    {
    }
}
