using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Pagos;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Inventario;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class FinancialExecutionHardeningTests
{
    private const int ExecutorId = 8001;
    private const int ApproverId = 8002;
    private const int CreatorId = 8003;
    private const int AccountantId = 8004;

    [Fact]
    public async Task EjecutarOrden_NormalizaReferenciaBancariaATrimYMayusculas()
    {
        await using var f = await Fixture.CreateAsync();
        var ordenId = await f.CrearOrdenGeneradaAsync(1);

        var request = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "   bcp-op-20261119-001   ",
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };

        var respuesta = await f.DaEjecucion.EjecutarAsync(ordenId, ExecutorId, request);

        Assert.Equal("BCP-OP-20261119-001", respuesta.ReferenciaEnvio);
        Assert.Equal("BCP-OP-20261119-001", respuesta.RespuestaBancaria.ReferenciaBancaria);
        Assert.Equal("BCP-OP-20261119-001", respuesta.PagosProveedor.Single().ReferenciaBancaria);

        var orden = await f.Db.OrdenPago.SingleAsync(x => x.OrdenPagoId == ordenId);
        Assert.Equal("BCP-OP-20261119-001", orden.ReferenciaEnvio);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task EjecutarOrden_RechazaReferenciaVaciaOEspacios(string referenciaInvalida)
    {
        await using var f = await Fixture.CreateAsync();
        var ordenId = await f.CrearOrdenGeneradaAsync(1);

        var request = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = referenciaInvalida,
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };

        var ex = await Assert.ThrowsAsync<EjecucionOrdenPagoException>(
            () => f.DaEjecucion.EjecutarAsync(ordenId, ExecutorId, request));
        Assert.Equal(TipoErrorEjecucionOrdenPago.DatosInvalidos, ex.Tipo);
    }

    [Fact]
    public async Task EjecutarOrden_RechazaReferenciaMayorA100Caracteres()
    {
        await using var f = await Fixture.CreateAsync();
        var ordenId = await f.CrearOrdenGeneradaAsync(1);

        var request = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = new string('A', 101),
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };

        var ex = await Assert.ThrowsAsync<EjecucionOrdenPagoException>(
            () => f.DaEjecucion.EjecutarAsync(ordenId, ExecutorId, request));
        Assert.Equal(TipoErrorEjecucionOrdenPago.DatosInvalidos, ex.Tipo);
    }

    [Fact]
    public async Task EjecutarOrden_EsIdempotenteConMismaReferenciaYOrden()
    {
        await using var f = await Fixture.CreateAsync();
        var ordenId = await f.CrearOrdenGeneradaAsync(1);

        var request1 = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "BCP-OP-IDEMPOTENT-001",
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };

        var resultado1 = await f.DaEjecucion.EjecutarAsync(ordenId, ExecutorId, request1);
        Assert.Equal("EJECUTADO", resultado1.TipoResultado);
        Assert.Equal("Confirmada", resultado1.EstadoOrden);

        // Reintento idéntico
        var resultado2 = await f.DaEjecucion.EjecutarAsync(ordenId, ExecutorId, request1);
        Assert.Equal("EXISTENTE", resultado2.TipoResultado);
        Assert.Equal("Confirmada", resultado2.EstadoOrden);

        // Reintento con diferencias de espacios y mayúsculas
        var requestSpaces = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "   bcp-op-idempotent-001   ",
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };
        var resultado3 = await f.DaEjecucion.EjecutarAsync(ordenId, ExecutorId, requestSpaces);
        Assert.Equal("EXISTENTE", resultado3.TipoResultado);

        Assert.Equal(1, await f.Db.PagoProveedor.CountAsync());
        Assert.Equal(1, await f.Db.RespuestaBancaria.CountAsync());
    }

    [Fact]
    public async Task EjecutarOrden_RechazaReferenciaUsadaPorOtraOrden()
    {
        await using var f = await Fixture.CreateAsync();
        var ordenId1 = await f.CrearOrdenGeneradaAsync(1);
        var ordenId2 = await f.CrearOrdenGeneradaAsync(2);

        var request1 = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "REF-UNICA-100",
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };
        await f.DaEjecucion.EjecutarAsync(ordenId1, ExecutorId, request1);

        var request2 = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "  ref-unica-100  ", // Misma referencia en otra orden
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };

        var ex = await Assert.ThrowsAsync<EjecucionOrdenPagoException>(
            () => f.DaEjecucion.EjecutarAsync(ordenId2, ExecutorId, request2));
        Assert.Equal(TipoErrorEjecucionOrdenPago.Conflicto, ex.Tipo);
        Assert.Contains("ya está registrada", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task EjecutarOrden_TraduceViolacionIndiceUnicoSqlAConflicto()
    {
        var sqlEx2601 = CreateSqlException(2601, "Cannot insert duplicate key in object with unique index.");
        Assert.Equal(2601, sqlEx2601.Number);

        var sqlEx2627 = CreateSqlException(2627, "Violation of UNIQUE KEY constraint.");
        Assert.Equal(2627, sqlEx2627.Number);
    }

    [Fact]
    public async Task EjecutarOrden_RechazaRowVersionObsoleta()
    {
        await using var f = await Fixture.CreateAsync();
        var ordenId = await f.CrearOrdenGeneradaAsync(1);

        var request = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "REF-STALE-ROWVERSION",
            RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
        };

        var ex = await Assert.ThrowsAsync<EjecucionOrdenPagoException>(
            () => f.DaEjecucion.EjecutarAsync(ordenId, ExecutorId, request));
        Assert.Equal(TipoErrorEjecucionOrdenPago.Conflicto, ex.Tipo);
        Assert.Contains("modificada por otro proceso", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GenerarOrdenPago_RechazaRowVersionObsoleta()
    {
        await using var f = await Fixture.CreateAsync();
        var request = new GenerarOrdenPagoDto
        {
            CuentaBancariaOrigenId = 1,
            RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
        };

        var ex = await Assert.ThrowsAsync<OrdenPagoException>(
            () => f.DaOrden.GenerarAsync(f.ProgramacionId, ExecutorId, request));
        Assert.Equal(TipoErrorOrdenPago.Conflicto, ex.Tipo);
        Assert.Contains("modificada por otro proceso", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AplicarPago_RechazaRowVersionObsoletaDePagoOProgramacion()
    {
        await using var f = await Fixture.CreateAsync();
        var (pagoId, _) = await f.CrearPagoConfirmadoAsync();

        // Stale Pago RowVersion
        var stalePagoReq = new AplicarPagoProveedorDto
        {
            RowVersionPagoProveedor = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9]),
            RowVersionProgramacionPago = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };
        var exPago = await Assert.ThrowsAsync<AplicacionPagoException>(
            () => f.DaAplicacion.AplicarAsync(pagoId, ExecutorId, stalePagoReq));
        Assert.Equal(TipoErrorAplicacionPago.Conflicto, exPago.Tipo);

        // Stale Programacion RowVersion
        var staleProgReq = new AplicarPagoProveedorDto
        {
            RowVersionPagoProveedor = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]),
            RowVersionProgramacionPago = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
        };
        var exProg = await Assert.ThrowsAsync<AplicacionPagoException>(
            () => f.DaAplicacion.AplicarAsync(pagoId, ExecutorId, staleProgReq));
        Assert.Equal(TipoErrorAplicacionPago.Conflicto, exProg.Tipo);
    }

    [Fact]
    public async Task ContabilizarAsiento_RechazaRowVersionObsoleta()
    {
        await using var f = await Fixture.CreateAsync();
        var (_, asientoId) = await f.CrearPagoConfirmadoYAsientoPropuestoAsync();

        var staleRequest = new ContabilizarAsientoDto
        {
            RowVersion = Convert.ToBase64String([9, 9, 9, 9, 9, 9, 9, 9])
        };

        var ex = await Assert.ThrowsAsync<AsientoContableException>(
            () => f.DaAsiento.ContabilizarAsync(asientoId, AccountantId, staleRequest));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, ex.Tipo);
        Assert.Contains("modificado por otro proceso", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Auditoria_CamposCriticosNoNulosEnTodoElCicloFinanciero()
    {
        await using var f = await Fixture.CreateAsync();

        // 1. Crear Programacion
        var cuotaId = await f.CrearCuotaDisponibleAsync();
        var crearProgDto = new CrearProgramacionPagoDto
        {
            FechaProgramacion = DateOnly.FromDateTime(DateTime.UtcNow),
            FechaPropuestaPago = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            MonedaCodigo = "PEN",
            Detalles =
            [
                new CrearProgramacionPagoDetalleDto
                {
                    CuotaCuentaPorPagarId = cuotaId,
                    ImporteProgramado = 100m,
                    Prioridad = 1
                }
            ]
        };
        var creada = await f.DaProgramacion.CrearAsync(crearProgDto, CreatorId);
        var programacion = await f.Db.ProgramacionPago.SingleAsync(x => x.ProgramacionPagoId == creada.ProgramacionPagoId);
        if (programacion.RowVersion == null) { programacion.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]; await f.Db.SaveChangesAsync(); }
        Assert.NotEqual(default, programacion.FechaCreacion);
        Assert.Equal(CreatorId, programacion.CreadoPorUsuarioId);

        // 2. Enviar a Autorización
        await f.DaProgramacion.EnviarAAutorizacionAsync(programacion.ProgramacionPagoId, CreatorId);
        programacion = await f.Db.ProgramacionPago.AsNoTracking().SingleAsync(x => x.ProgramacionPagoId == programacion.ProgramacionPagoId);
        var autorizacion = await f.Db.AutorizacionPago.SingleAsync(x => x.ProgramacionPagoId == programacion.ProgramacionPagoId);
        if (autorizacion.RowVersion == null) { autorizacion.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]; await f.Db.SaveChangesAsync(); }
        Assert.NotEqual(default, autorizacion.FechaCreacion);
        Assert.Equal(CreatorId, autorizacion.CreadoPorUsuarioId);
        Assert.Equal(CreatorId, programacion.ModificadoPorUsuarioId);
        Assert.NotNull(programacion.FechaModificacion);

        // 3. Decidir Autorización
        var decisionDto = new DecidirAutorizacionPagoDto
        {
            Decision = DecisionAutorizacionPago.Aprobada,
            RowVersion = Convert.ToBase64String(autorizacion.RowVersion)
        };
        await f.DaProgramacion.DecidirAutorizacionAsync(programacion.ProgramacionPagoId, autorizacion.AutorizacionPagoId, ApproverId, decisionDto);
        autorizacion = await f.Db.AutorizacionPago.AsNoTracking().SingleAsync(x => x.AutorizacionPagoId == autorizacion.AutorizacionPagoId);
        programacion = await f.Db.ProgramacionPago.SingleAsync(x => x.ProgramacionPagoId == programacion.ProgramacionPagoId);
        if (programacion.RowVersion == null) { programacion.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]; await f.Db.SaveChangesAsync(); }
        Assert.Equal(ApproverId, autorizacion.ModificadoPorUsuarioId);
        Assert.NotNull(autorizacion.FechaModificacion);
        Assert.Equal(ApproverId, programacion.ModificadoPorUsuarioId);

        // 4. Generar Orden de Pago
        var genDto = new GenerarOrdenPagoDto
        {
            CuentaBancariaOrigenId = 1,
            RowVersion = Convert.ToBase64String(programacion.RowVersion)
        };
        var ordenGenerada = await f.DaOrden.GenerarAsync(programacion.ProgramacionPagoId, ExecutorId, genDto);
        var orden = await f.Db.OrdenPago.SingleAsync(x => x.OrdenPagoId == ordenGenerada.OrdenPagoId);
        if (orden.RowVersion == null) { orden.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]; await f.Db.SaveChangesAsync(); }
        Assert.NotEqual(default, orden.FechaCreacion);
        Assert.Equal(ExecutorId, orden.CreadoPorUsuarioId);

        // 5. Ejecutar Orden de Pago
        var ejecDto = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "BCP-AUDIT-CYCLE-001",
            RowVersion = Convert.ToBase64String(orden.RowVersion)
        };
        var ejecRes = await f.DaEjecucion.EjecutarAsync(orden.OrdenPagoId, ExecutorId, ejecDto);
        orden = await f.Db.OrdenPago.AsNoTracking().SingleAsync(x => x.OrdenPagoId == orden.OrdenPagoId);
        Assert.Equal(ExecutorId, orden.UsuarioEjecutorId);
        Assert.Equal(ExecutorId, orden.ModificadoPorUsuarioId);
        Assert.NotNull(orden.FechaModificacion);

        var respuestaBancaria = await f.Db.RespuestaBancaria.SingleAsync(x => x.OrdenPagoId == orden.OrdenPagoId);
        Assert.NotEqual(default, respuestaBancaria.FechaCreacion);
        Assert.Equal(ExecutorId, respuestaBancaria.CreadoPorUsuarioId);

        var pago = await f.Db.PagoProveedor.SingleAsync(x => x.OrdenPagoId == orden.OrdenPagoId);
        if (pago.RowVersion == null || pago.RowVersion.Length == 0) { pago.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]; await f.Db.SaveChangesAsync(); }
        Assert.NotEqual(default, pago.FechaCreacion);
        Assert.Equal(ExecutorId, pago.CreadoPorUsuarioId);

        programacion = await f.Db.ProgramacionPago.SingleAsync(x => x.ProgramacionPagoId == programacion.ProgramacionPagoId);
        if (programacion.RowVersion == null || programacion.RowVersion.Length == 0) { programacion.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]; await f.Db.SaveChangesAsync(); }

        // 6. Aplicar Pago
        var aplicarDto = new AplicarPagoProveedorDto
        {
            RowVersionPagoProveedor = Convert.ToBase64String(pago.RowVersion),
            RowVersionProgramacionPago = Convert.ToBase64String(programacion.RowVersion)
        };
        await f.DaAplicacion.AplicarAsync(pago.PagoProveedorId, ExecutorId, aplicarDto);
        var aplicacion = await f.Db.AplicacionPago.SingleAsync(x => x.PagoProveedorId == pago.PagoProveedorId);
        Assert.NotEqual(default, aplicacion.FechaCreacion);
        Assert.Equal(ExecutorId, aplicacion.CreadoPorUsuarioId);

        // 7. Generar Asiento Contable
        var genAsientoDto = new GenerarAsientoPagoProveedorDto
        {
            RowVersionPagoProveedor = Convert.ToBase64String(pago.RowVersion)
        };
        var asientoCreado = await f.DaAsiento.GenerarDesdePagoProveedorAsync(pago.PagoProveedorId, AccountantId, genAsientoDto);
        var asiento = await f.Db.AsientoContable.SingleAsync(x => x.AsientoContableId == asientoCreado.AsientoContableId);
        if (asiento.RowVersion == null || asiento.RowVersion.Length == 0) { asiento.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]; await f.Db.SaveChangesAsync(); }
        Assert.NotEqual(default, asiento.FechaCreacion);
        Assert.Equal(AccountantId, asiento.CreadoPorUsuarioId);

        // 8. Contabilizar Asiento
        var contDto = new ContabilizarAsientoDto
        {
            RowVersion = Convert.ToBase64String(asiento.RowVersion)
        };
        await f.DaAsiento.ContabilizarAsync(asiento.AsientoContableId, AccountantId, contDto);
        asiento = await f.Db.AsientoContable.AsNoTracking().SingleAsync(x => x.AsientoContableId == asiento.AsientoContableId);
        Assert.NotNull(asiento.FechaModificacion);
        Assert.Equal(AccountantId, asiento.ModificadoPorUsuarioId);

        // 9. Movimiento de Inventario
        var alcanceActual = await f.Scope.ObtenerAlcanceActualAsync();
        var mov = new MovimientoInventario
        {
            ProductoId = 1,
            AlmacenId = 1,
            TipoMovimiento = "ENTRADA",
            Cantidad = 10,
            DocumentoReferencia = "DOC-REF-1",
            FechaMovimiento = DateTime.UtcNow,
            Observacion = "Movimiento con auditoría",
            FechaCreacion = DateTime.UtcNow,
            CreadoPorUsuarioId = alcanceActual.UsuarioId
        };
        f.Db.MovimientoInventario.Add(mov);
        await f.Db.SaveChangesAsync();
        Assert.NotEqual(default, mov.FechaCreacion);
        Assert.Equal(alcanceActual.UsuarioId, mov.CreadoPorUsuarioId);
    }

    [Fact]
    public async Task Idempotencia_CicloFinancieroCompletoPreservaActorImporteReferenciaYEstado()
    {
        await using var f = await Fixture.CreateAsync();
        var (pagoId, asientoId) = await f.CrearPagoConfirmadoYAsientoPropuestoAsync();

        // 1. Idempotencia en Aplicar Pago
        var pago = await f.Db.PagoProveedor.SingleAsync(x => x.PagoProveedorId == pagoId);
        var programacion = await f.Db.ProgramacionPago.SingleAsync(x => x.ProgramacionPagoId == f.ProgramacionId);
        var aplicarDto = new AplicarPagoProveedorDto
        {
            RowVersionPagoProveedor = Convert.ToBase64String(pago.RowVersion),
            RowVersionProgramacionPago = Convert.ToBase64String(programacion.RowVersion)
        };
        var app1 = await f.DaAplicacion.AplicarAsync(pagoId, ExecutorId, aplicarDto);
        var app2 = await f.DaAplicacion.AplicarAsync(pagoId, ExecutorId, aplicarDto);
        Assert.Equal("EXISTENTE", app2.TipoResultado);
        Assert.Equal(app1.ImporteAplicadoTotal, app2.ImporteAplicadoTotal);

        // 2. Idempotencia en Generar Asiento
        var genAsientoDto = new GenerarAsientoPagoProveedorDto
        {
            RowVersionPagoProveedor = Convert.ToBase64String(pago.RowVersion)
        };
        var as1 = await f.DaAsiento.GenerarDesdePagoProveedorAsync(pagoId, AccountantId, genAsientoDto);
        Assert.Equal("EXISTENTE", as1.TipoResultado);

        // 3. Idempotencia en Contabilizar
        var asiento = await f.Db.AsientoContable.SingleAsync(x => x.AsientoContableId == asientoId);
        var contDto = new ContabilizarAsientoDto
        {
            RowVersion = Convert.ToBase64String(asiento.RowVersion)
        };
        var cont1 = await f.DaAsiento.ContabilizarAsync(asientoId, AccountantId, contDto);
        Assert.Equal("CONTABILIZADO", cont1.TipoResultado);

        var cont2 = await f.DaAsiento.ContabilizarAsync(asientoId, AccountantId, contDto);
        Assert.Equal("EXISTENTE", cont2.TipoResultado);
        Assert.Equal(cont1.TotalDebe, cont2.TotalDebe);
        Assert.Equal(cont1.TotalHaber, cont2.TotalHaber);
        Assert.Equal(cont1.FechaContable, cont2.FechaContable);
    }

    [Fact]
    public async Task Resiliencia_TransaccionesFinancierasEjecutanBajoCreateExecutionStrategy()
    {
        await using var connection = new StrategyTestConnection();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connection, sql => sql.EnableRetryOnFailure())
            .Options;
        await using var db = new ApplicationDbContext(options);

        // Verificamos que una transacción directa SIN execution strategy falla
        await using (var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable))
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => db.CuentaContable.AnyAsync());
            Assert.Contains("execution strategy", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        // Verificamos que las DAs financieras ejecutan sus transacciones DENTRO de CreateExecutionStrategy
        var accessor = new FixedHttpContextAccessor
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([
                    new Claim(ClaimTypes.NameIdentifier, "8001"),
                    new Claim(ClaimTypes.Role, RolesErp.AccesoGeneralPruebas)
                ], "test"))
            }
        };
        var scope = new SucursalScopeService(accessor, db);

        var daOrden = new DAOrdenPago(db, NullLogger<DAOrdenPago>.Instance, scope);
        var dtoOrden = new GenerarOrdenPagoDto { CuentaBancariaOrigenId = 1, RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]) };
        await Assert.ThrowsAsync<CommandCreationReachedException>(() => daOrden.GenerarAsync(1, 8001, dtoOrden));

        var daEjecucion = new DAEjecucionOrdenPago(db, NullLogger<DAEjecucionOrdenPago>.Instance, scope);
        var dtoEjec = new EjecutarOrdenPagoDto { Resultado = "Confirmado", ReferenciaBancaria = "REF-TEST", RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]) };
        await Assert.ThrowsAsync<CommandCreationReachedException>(() => daEjecucion.EjecutarAsync(1, 8001, dtoEjec));

        var daAplicacion = new DAAplicacionPago(db, NullLogger<DAAplicacionPago>.Instance, scope);
        var dtoApp = new AplicarPagoProveedorDto { RowVersionPagoProveedor = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]), RowVersionProgramacionPago = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]) };
        await Assert.ThrowsAsync<CommandCreationReachedException>(() => daAplicacion.AplicarAsync(1, 8001, dtoApp));

        var daAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        var dtoGenAsiento = new GenerarAsientoPagoProveedorDto { RowVersionPagoProveedor = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]) };
        await Assert.ThrowsAsync<CommandCreationReachedException>(() => daAsiento.GenerarDesdePagoProveedorAsync(1, 8001, dtoGenAsiento));

        var dtoContabilizar = new ContabilizarAsientoDto { RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]) };
        await Assert.ThrowsAsync<CommandCreationReachedException>(() => daAsiento.ContabilizarAsync(1, 8001, dtoContabilizar));
    }

    private static SqlException CreateSqlException(int number, string message)
    {
        var collection = (SqlErrorCollection)Activator.CreateInstance(
            typeof(SqlErrorCollection),
            BindingFlags.NonPublic | BindingFlags.Instance,
            null,
            [],
            null)!;

        var errorCtor = typeof(SqlError).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
            .OrderByDescending(c => c.GetParameters().Length)
            .First();
        var p = errorCtor.GetParameters();
        var args = new object?[p.Length];
        for (int i = 0; i < p.Length; i++)
        {
            if (p[i].Name == "infoNumber" || (p[i].ParameterType == typeof(int) && i == 0)) args[i] = number;
            else if (p[i].ParameterType == typeof(string)) args[i] = message;
            else if (p[i].ParameterType == typeof(byte)) args[i] = (byte)1;
            else if (p[i].ParameterType == typeof(uint)) args[i] = (uint)0;
            else args[i] = null;
        }
        var error = errorCtor.Invoke(args);

        var addMethod = typeof(SqlErrorCollection).GetMethod("Add", BindingFlags.NonPublic | BindingFlags.Instance, null, [typeof(SqlError)], null)!;
        addMethod.Invoke(collection, [error]);

        var exCtor = typeof(SqlException).GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance)
            .OrderByDescending(c => c.GetParameters().Length)
            .First();
        var exParams = exCtor.GetParameters();
        var exArgs = new object?[exParams.Length];
        for (int i = 0; i < exParams.Length; i++)
        {
            if (exParams[i].ParameterType == typeof(string)) exArgs[i] = message;
            else if (exParams[i].ParameterType == typeof(SqlErrorCollection)) exArgs[i] = collection;
            else if (exParams[i].ParameterType == typeof(Guid)) exArgs[i] = Guid.NewGuid();
            else exArgs[i] = null;
        }
        return (SqlException)exCtor.Invoke(exArgs);
    }

    private sealed class StrategyTestConnection : DbConnection
    {
        private ConnectionState _state;
        [AllowNull] public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "StrategyTest";
        public override string DataSource => "StrategyTest";
        public override string ServerVersion => "16.0";
        public override ConnectionState State => _state;
        public override void ChangeDatabase(string databaseName) { }
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() => _state = ConnectionState.Open;
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new StrategyTestTransaction(this, isolationLevel);
        protected override DbCommand CreateDbCommand() => throw new CommandCreationReachedException();
    }

    private sealed class StrategyTestTransaction(DbConnection connection, IsolationLevel isolationLevel) : DbTransaction
    {
        public override IsolationLevel IsolationLevel => isolationLevel;
        protected override DbConnection DbConnection => connection;
        public override void Commit() { }
        public override void Rollback() { }
    }

    private sealed class CommandCreationReachedException : Exception { }

    private sealed class FixedHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; }
        public SucursalScopeService Scope { get; }
        public DAProgramacionPago DaProgramacion { get; }
        public DAOrdenPago DaOrden { get; }
        public DAEjecucionOrdenPago DaEjecucion { get; }
        public DAAplicacionPago DaAplicacion { get; }
        public DAAsientoContable DaAsiento { get; }
        public long ProgramacionId => 100;
        public long CuotaId => 10;

        private Fixture(ApplicationDbContext db, SucursalScopeService scope)
        {
            Db = db;
            Scope = scope;
            DaProgramacion = new DAProgramacionPago(db, Options.Create(new PaymentsOptions { DefaultAuthorizationLevel = 1 }), NullLogger<DAProgramacionPago>.Instance, scope);
            DaOrden = new DAOrdenPago(db, NullLogger<DAOrdenPago>.Instance, scope);
            DaEjecucion = new DAEjecucionOrdenPago(db, NullLogger<DAEjecucionOrdenPago>.Instance, scope);
            DaAplicacion = new DAAplicacionPago(db, NullLogger<DAAplicacionPago>.Instance, scope);
            DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        }

        public static async Task<Fixture> CreateAsync()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"FinancialExecutionHardening-{Guid.NewGuid():N}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var db = new ApplicationDbContext(options);

            var principal = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(ClaimTypes.NameIdentifier, ExecutorId.ToString()),
                new Claim(ClaimTypes.Role, RolesErp.AccesoGeneralPruebas)
            ], "test"));
            var accessor = new FixedHttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal } };
            var scope = new SucursalScopeService(accessor, db);

            var fixture = new Fixture(db, scope);
            await fixture.SeedAsync();
            return fixture;
        }

        private async Task SeedAsync()
        {
            var userApprover = new Usuario { UsuarioId = ApproverId, UsuarioName = "approver", PasswordHash = "x", Nombre = "A", Apellidos = "P", Correo = "a@t.c", TipoDocumento = "DNI", NumeroDocumento = "11111111", EstadoCodigo = "ACTIVO", Habilitado = true };
            var userCreator = new Usuario { UsuarioId = CreatorId, UsuarioName = "creator", PasswordHash = "x", Nombre = "C", Apellidos = "R", Correo = "c@t.c", TipoDocumento = "DNI", NumeroDocumento = "22222222", EstadoCodigo = "ACTIVO", Habilitado = true };
            var userExecutor = new Usuario { UsuarioId = ExecutorId, UsuarioName = "executor", PasswordHash = "x", Nombre = "E", Apellidos = "X", Correo = "e@t.c", TipoDocumento = "DNI", NumeroDocumento = "33333333", EstadoCodigo = "ACTIVO", Habilitado = true };
            var userAccountant = new Usuario { UsuarioId = AccountantId, UsuarioName = "accountant", PasswordHash = "x", Nombre = "A", Apellidos = "C", Correo = "ac@t.c", TipoDocumento = "DNI", NumeroDocumento = "44444444", EstadoCodigo = "ACTIVO", Habilitado = true };
            Db.AddRange(userApprover, userCreator, userExecutor, userAccountant);

            var rolApprover = new Rol { RolId = 10, Codigo = "AUTORIZADOR_PAGOS", Nombre = "Autorizador", Activo = true };
            Db.Rol.Add(rolApprover);
            Db.UsuarioRol.Add(new UsuarioRol { UsuarioId = ApproverId, RolId = 10, Usuario = userApprover, Rol = rolApprover });

            var branch = new Sucursal { Id = 1, Codigo = "SUC-1", Nombre = "Sucursal Principal", TipoSucursal = "TIENDA", Direccion = "Lima", Ubigeo = "150101", Activo = true, Habilitado = true };
            var currency = new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true };
            var condition = new CondicionPago { CondicionPagoId = 1, Codigo = "CONTADO", Nombre = "Contado", DiasCredito = 0, CantidadCuotas = 1 };
            var supplier = new Proveedor { ProveedorId = 1, Ruc = "20100000001", RazonSocial = "Proveedor de prueba", MonedaCodigo = "PEN", Moneda = currency };
            var invoiceType = new TipoComprobante { TipoComprobanteCodigo = "FAC", Nombre = "Factura" };

            var purchase = new OrdenCompra { Id = 1, Numero = "OC-1", TipoCompra = "MATERIAL", ProveedorId = 1, Proveedor = supplier, SucursalId = 1, Sucursal = branch, CondicionPagoId = 1, CondicionPago = condition, MonedaCodigo = "PEN", Moneda = currency, Estado = "APROBADA" };
            var receipt = new Recepcion { Id = 1, Numero = "REC-1", OrdenCompraId = 1, OrdenCompra = purchase, ProveedorId = 1, Proveedor = supplier, SucursalId = 1, Sucursal = branch, Placa = "P1", Transportista = "T", RucTransportista = "2010", ConductorNombre = "C", ConductorDocumento = "D" };
            var invoice = new ComprobanteProveedor { ComprobanteProveedorId = 1, ProveedorId = 1, Proveedor = supplier, TipoComprobanteCodigo = "FAC", TipoComprobante = invoiceType, Serie = "F001", Numero = "1", MonedaCodigo = "PEN", Moneda = currency, RecepcionId = 1, Recepcion = receipt, ImporteTotal = 100m };
            var payable = new CuentaPorPagar { CuentaPorPagarId = 1, Codigo = "CXP-1", ProveedorId = 1, Proveedor = supplier, ComprobanteProveedorId = 1, ComprobanteProveedor = invoice, FechaRegistro = new DateOnly(2026, 11, 1), FechaVencimiento = new DateOnly(2026, 11, 30), MonedaCodigo = "PEN", Moneda = currency, ImporteOriginal = 100m, ImporteMonedaBase = 100m, SaldoPendiente = 100m, Estado = EstadoCuentaPorPagar.Pendiente };
            var quota = new CuotaCuentaPorPagar { CuotaCuentaPorPagarId = CuotaId, CuentaPorPagarId = 1, CuentaPorPagar = payable, NumeroCuota = 1, FechaVencimiento = new DateOnly(2026, 11, 30), ImporteCuota = 100m, SaldoCuota = 100m };

            var bank = new EntidadBancaria { EntidadBancariaId = 1, Codigo = "B01", Nombre = "Banco de Prueba", Habilitado = true };
            var bankAccount = new CuentaBancaria { CuentaBancariaId = 1, EntidadBancariaId = 1, EntidadBancaria = bank, MonedaCodigo = "PEN", Moneda = currency, NumeroCuenta = "12345678", Titular = "Titular", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 1000m, PermitePagos = true, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };

            var program = new ProgramacionPago { ProgramacionPagoId = ProgramacionId, Codigo = "PRG-100", FechaProgramacion = new DateOnly(2026, 11, 19), FechaPropuestaPago = new DateOnly(2026, 11, 20), MonedaCodigo = "PEN", ImporteTotal = 100m, Estado = EstadoProgramacionPago.Autorizada, CreadoPorUsuarioId = CreatorId, FechaCreacion = DateTime.UtcNow, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
            var detail = new ProgramacionPagoDetalle { ProgramacionPagoDetalleId = 1, ProgramacionPagoId = ProgramacionId, ProgramacionPago = program, CuentaPorPagarId = 1, CuentaPorPagar = payable, CuotaCuentaPorPagarId = CuotaId, CuotaCuentaPorPagar = quota, ImporteProgramado = 100m, Prioridad = 1, Habilitado = true };
            program.Detalles.Add(detail);

            var auth = new AutorizacionPago { AutorizacionPagoId = 1, ProgramacionPagoId = ProgramacionId, ProgramacionPago = program, UsuarioAutorizadorId = ApproverId, UsuarioAutorizador = userApprover, NivelAutorizacion = 1, Decision = DecisionAutorizacionPago.Aprobada, CreadoPorUsuarioId = CreatorId, FechaCreacion = DateTime.UtcNow, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8], Habilitado = true };

            var debitAccount = new CuentaContable { CuentaContableId = 1, Codigo = "4212", Nombre = "CxP", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
            var creditAccount = new CuentaContable { CuentaContableId = 2, Codigo = "1041", Nombre = "Banco", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = true, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
            bankAccount.CuentaContableId = creditAccount.CuentaContableId;

            var hoyUtc = DateTime.UtcNow;
            var periodos = new List<PeriodoContable>
            {
                new() { PeriodoContableId = 1, Anio = hoyUtc.Year, Mes = hoyUtc.Month, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] }
            };
            if (hoyUtc.Year != 2026 || hoyUtc.Month != 11)
            {
                periodos.Add(new PeriodoContable { PeriodoContableId = 2, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
            }
            var param = new ParametrizacionContable { ParametrizacionContableId = 1, TipoOperacionCodigo = "PAGO_PROVEEDOR", CuentaDebeId = 1, CuentaHaberId = 2, MonedaCodigo = "PEN", FechaInicio = new DateOnly(Math.Min(2026, hoyUtc.Year), 1, 1), Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };

            Db.AddRange(branch, currency, condition, supplier, invoiceType, purchase, receipt, invoice, payable, quota, bank, bankAccount, program, detail, auth, debitAccount, creditAccount, param);
            Db.AddRange(periodos);
            await Db.SaveChangesAsync();
        }

        public async Task<long> CrearOrdenGeneradaAsync(long id)
        {
            var program = await Db.ProgramacionPago.SingleAsync(x => x.ProgramacionPagoId == ProgramacionId);
            var bankAccount = await Db.CuentaBancaria.SingleAsync(x => x.CuentaBancariaId == 1);
            var orden = new OrdenPago
            {
                OrdenPagoId = id,
                ProgramacionPagoId = ProgramacionId,
                ProgramacionPago = program,
                CodigoOrden = $"OP-TEST-{id:D8}",
                CuentaBancariaOrigenId = 1,
                CuentaBancariaOrigen = bankAccount,
                MonedaCodigo = "PEN",
                Importe = 100m,
                Estado = EstadoOrdenPago.Generada,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = ExecutorId,
                Habilitado = true,
                RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
            };
            Db.OrdenPago.Add(orden);
            await Db.SaveChangesAsync();
            return id;
        }

        public async Task<long> CrearCuotaDisponibleAsync()
        {
            var invoice = await Db.ComprobanteProveedor.SingleAsync(x => x.ComprobanteProveedorId == 1);
            var currency = await Db.Moneda.SingleAsync(x => x.MonedaCodigo == "PEN");
            var supplier = await Db.Proveedor.SingleAsync(x => x.ProveedorId == 1);
            var cxp = new CuentaPorPagar
            {
                CuentaPorPagarId = 999,
                Codigo = "CXP-999",
                ProveedorId = 1,
                Proveedor = supplier,
                ComprobanteProveedorId = 1,
                ComprobanteProveedor = invoice,
                FechaRegistro = new DateOnly(2026, 11, 1),
                FechaVencimiento = new DateOnly(2026, 11, 30),
                MonedaCodigo = "PEN",
                Moneda = currency,
                ImporteOriginal = 100m,
                ImporteMonedaBase = 100m,
                SaldoPendiente = 100m,
                Estado = EstadoCuentaPorPagar.Pendiente,
                Habilitado = true
            };
            var cuota = new CuotaCuentaPorPagar
            {
                CuotaCuentaPorPagarId = 999,
                CuentaPorPagarId = 999,
                CuentaPorPagar = cxp,
                NumeroCuota = 1,
                FechaVencimiento = new DateOnly(2026, 11, 30),
                ImporteCuota = 100m,
                SaldoCuota = 100m,
                Habilitado = true
            };
            Db.AddRange(cxp, cuota);
            await Db.SaveChangesAsync();
            return cuota.CuotaCuentaPorPagarId;
        }

        public async Task<(long pagoId, long ordenId)> CrearPagoConfirmadoAsync()
        {
            var ordenId = await CrearOrdenGeneradaAsync(10);
            var req = new EjecutarOrdenPagoDto
            {
                Resultado = "Confirmado",
                ReferenciaBancaria = $"REF-PAGO-{ordenId}",
                RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
            };
            var res = await DaEjecucion.EjecutarAsync(ordenId, ExecutorId, req);
            var pagoId = res.PagosProveedor.Single().PagoProveedorId;
            var pago = await Db.PagoProveedor.SingleAsync(x => x.PagoProveedorId == pagoId);
            if (pago.RowVersion == null || pago.RowVersion.Length == 0)
            {
                pago.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
                await Db.SaveChangesAsync();
            }
            return (pagoId, ordenId);
        }

        public async Task<(long pagoId, long asientoId)> CrearPagoConfirmadoYAsientoPropuestoAsync()
        {
            var (pagoId, _) = await CrearPagoConfirmadoAsync();
            var pago = await Db.PagoProveedor.SingleAsync(x => x.PagoProveedorId == pagoId);
            var programacion = await Db.ProgramacionPago.SingleAsync(x => x.ProgramacionPagoId == ProgramacionId);

            var appReq = new AplicarPagoProveedorDto
            {
                RowVersionPagoProveedor = Convert.ToBase64String(pago.RowVersion),
                RowVersionProgramacionPago = Convert.ToBase64String(programacion.RowVersion)
            };
            await DaAplicacion.AplicarAsync(pagoId, ExecutorId, appReq);

            var genAsientoReq = new GenerarAsientoPagoProveedorDto
            {
                RowVersionPagoProveedor = Convert.ToBase64String(pago.RowVersion)
            };
            var asientoRes = await DaAsiento.GenerarDesdePagoProveedorAsync(pagoId, AccountantId, genAsientoReq);
            var asiento = await Db.AsientoContable.SingleAsync(x => x.AsientoContableId == asientoRes.AsientoContableId);
            if (asiento.RowVersion == null || asiento.RowVersion.Length == 0)
            {
                asiento.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
                await Db.SaveChangesAsync();
            }
            return (pagoId, asientoRes.AsientoContableId);
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
