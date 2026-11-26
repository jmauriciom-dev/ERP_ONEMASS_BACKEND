using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Pagos;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.DTOs.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class FinancialTerritorialScopeTests
{
    private const int UserId = 7001;
    private const int BranchA = 10;
    private const int BranchB = 11;

    [Fact]
    public async Task UsuarioSucursalAConsultaSoloAEnFiltroDeServidor()
    {
        await using var fixture = await CreateFixtureAsync([new Assignment(BranchA, CanRead: true, CanOperate: true)]);
        var scope = await fixture.Scope.ObtenerAlcanceActualAsync();
        var filtered = await fixture.Scope.AplicarFiltroConsultaSucursales(
                fixture.Db.Sucursal.AsNoTracking(), scope)
            .Select(branch => branch.Id)
            .ToListAsync();

        Assert.True(await fixture.Scope.PuedeConsultarSucursalAsync(BranchA));
        Assert.False(await fixture.Scope.PuedeConsultarSucursalAsync(BranchB));
        Assert.Equal([BranchA], filtered);
    }

    [Fact]
    public async Task PuedeConsultarSinPuedeOperarNoAutorizaEscritura()
    {
        await using var fixture = await CreateFixtureAsync([new Assignment(BranchA, CanRead: true, CanOperate: false)]);

        Assert.True(await fixture.Scope.PuedeConsultarSucursalAsync(BranchA));
        Assert.False(await fixture.Scope.PuedeOperarSucursalAsync(BranchA));
        var exception = await Assert.ThrowsAsync<AlcanceSucursalException>(
            () => fixture.Scope.ValidarOperacionSucursalAsync(BranchA));
        Assert.Equal(TipoErrorAlcanceSucursal.AccesoDenegado, exception.Tipo);
    }

    [Fact]
    public async Task PuedeOperarPermiteEscrituraEnSucursalAsignada()
    {
        await using var fixture = await CreateFixtureAsync([new Assignment(BranchA, CanRead: true, CanOperate: true)]);

        await fixture.Scope.ValidarOperacionSucursalAsync(BranchA);
        Assert.True(await fixture.Scope.PuedeOperarSucursalAsync(BranchA));
    }

    [Fact]
    public async Task AuditorTieneConsultaGlobalSinOperacionGlobal()
    {
        await using var fixture = await CreateFixtureAsync([], "AUDITOR");
        var scope = await fixture.Scope.ObtenerAlcanceActualAsync();
        var visible = await fixture.Scope.AplicarFiltroConsultaSucursales(
                fixture.Db.Sucursal.AsNoTracking(), scope)
            .Select(branch => branch.Id)
            .ToListAsync();

        Assert.True(scope.AlcanceGlobalConsulta);
        Assert.False(scope.AlcanceGlobalOperacion);
        Assert.Equal([BranchA, BranchB], visible.Order().ToArray());
        Assert.False(await fixture.Scope.PuedeOperarSucursalAsync(BranchA));
    }

    [Fact]
    public async Task AccesoGeneralPruebasTieneOperacionGlobalEnEntornoAislado()
    {
        await using var fixture = await CreateFixtureAsync([], RolesErp.AccesoGeneralPruebas);
        var scope = await fixture.Scope.ObtenerAlcanceActualAsync();

        Assert.True(scope.AlcanceGlobalConsulta);
        Assert.True(scope.AlcanceGlobalOperacion);
        Assert.True(await fixture.Scope.PuedeOperarSucursalAsync(BranchB));
    }

    [Fact]
    public async Task UsuarioSucursalAConsultaSoloSusComprobantesYCuentasPorPagar()
    {
        await using var fixture = await CreateFixtureAsync([new Assignment(BranchA, CanRead: true, CanOperate: true)]);
        await fixture.SetupDomainEntitiesAsync();

        var comprobantes = await fixture.DaComprobante.ListarAsync();
        Assert.Single(comprobantes);
        Assert.Equal(1, comprobantes[0].ComprobanteProveedorId);
        Assert.Null(await fixture.DaComprobante.ObtenerPorIdAsync(2));

        var cuentas = await fixture.DaCuentaPorPagar.ListarAsync();
        Assert.Single(cuentas);
        Assert.Equal(1, cuentas[0].CuentaPorPagarId);
        Assert.Null(await fixture.DaCuentaPorPagar.ObtenerPorIdAsync(2));
    }

    [Fact]
    public async Task UsuarioSucursalANoPuedeProgramarCuotasDeSucursalB()
    {
        await using var fixture = await CreateFixtureAsync([new Assignment(BranchA, CanRead: true, CanOperate: true)]);
        await fixture.SetupDomainEntitiesAsync();

        var dto = new CrearProgramacionPagoDto
        {
            FechaProgramacion = DateOnly.FromDateTime(DateTime.UtcNow),
            FechaPropuestaPago = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            MonedaCodigo = "PEN",
            Detalles =
            [
                new CrearProgramacionPagoDetalleDto
                {
                    CuotaCuentaPorPagarId = 102, // Perteneciente a Sucursal B
                    ImporteProgramado = 10m,
                    Prioridad = 1
                }
            ]
        };

        var ex = await Assert.ThrowsAsync<ProgramacionPagoException>(
            () => fixture.DaProgramacion.CrearAsync(dto, UserId));
        Assert.Equal(TipoErrorProgramacionPago.NoAutorizado, ex.Tipo);
    }

    [Fact]
    public async Task ProgramacionRechazaCuotasDeMultiplesSucursales()
    {
        await using var fixture = await CreateFixtureAsync(
            [new Assignment(BranchA, CanRead: true, CanOperate: true), new Assignment(BranchB, CanRead: true, CanOperate: true)]);
        await fixture.SetupDomainEntitiesAsync();

        var dto = new CrearProgramacionPagoDto
        {
            FechaProgramacion = DateOnly.FromDateTime(DateTime.UtcNow),
            FechaPropuestaPago = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            MonedaCodigo = "PEN",
            Detalles =
            [
                new CrearProgramacionPagoDetalleDto
                {
                    CuotaCuentaPorPagarId = 101, // Sucursal A
                    ImporteProgramado = 5m,
                    Prioridad = 1
                },
                new CrearProgramacionPagoDetalleDto
                {
                    CuotaCuentaPorPagarId = 102, // Sucursal B
                    ImporteProgramado = 5m,
                    Prioridad = 2
                }
            ]
        };

        var ex = await Assert.ThrowsAsync<ProgramacionPagoException>(
            () => fixture.DaProgramacion.CrearAsync(dto, UserId));
        Assert.Equal(TipoErrorProgramacionPago.Conflicto, ex.Tipo);
        Assert.Contains("una sola sucursal", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProgramacionRechazaCuotasSinSucursal()
    {
        await using var fixture = await CreateFixtureAsync([], RolesErp.AccesoGeneralPruebas);
        await fixture.SetupDomainEntitiesAsync();

        var dto = new CrearProgramacionPagoDto
        {
            FechaProgramacion = DateOnly.FromDateTime(DateTime.UtcNow),
            FechaPropuestaPago = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1),
            MonedaCodigo = "PEN",
            Detalles =
            [
                new CrearProgramacionPagoDetalleDto
                {
                    CuotaCuentaPorPagarId = 103, // Recepción sin sucursal
                    ImporteProgramado = 10m,
                    Prioridad = 1
                }
            ]
        };

        var ex = await Assert.ThrowsAsync<ProgramacionPagoException>(
            () => fixture.DaProgramacion.CrearAsync(dto, UserId));
        Assert.Equal(TipoErrorProgramacionPago.Conflicto, ex.Tipo);
        Assert.Contains("recepción", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AuditorYAccesoGlobalConsultantTodasLasSucursales()
    {
        await using var fixture = await CreateFixtureAsync([], "AUDITOR");
        await fixture.SetupDomainEntitiesAsync();

        var comprobantes = await fixture.DaComprobante.ListarAsync();
        Assert.True(comprobantes.Count >= 2);
        Assert.Contains(comprobantes, c => c.ComprobanteProveedorId == 1);
        Assert.Contains(comprobantes, c => c.ComprobanteProveedorId == 2);

        var cuentas = await fixture.DaCuentaPorPagar.ListarAsync();
        Assert.True(cuentas.Count >= 2);
        Assert.Contains(cuentas, c => c.CuentaPorPagarId == 1);
        Assert.Contains(cuentas, c => c.CuentaPorPagarId == 2);

        var programaciones = await fixture.DaProgramacion.ListarAsync();
        Assert.True(programaciones.Count >= 2);
        Assert.Contains(programaciones, p => p.ProgramacionPagoId == 501);
        Assert.Contains(programaciones, p => p.ProgramacionPagoId == 502);
    }

    [Fact]
    public async Task GeneracionYEjecucionDeOrdenValidaTerritorialidad()
    {
        await using var fixture = await CreateFixtureAsync([new Assignment(BranchA, CanRead: true, CanOperate: true)]);
        await fixture.SetupDomainEntitiesAsync();

        // Intento de generar orden para programación de Sucursal B
        var generarDto = new GenerarOrdenPagoDto
        {
            CuentaBancariaOrigenId = 1,
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };
        var exGen = await Assert.ThrowsAsync<OrdenPagoException>(
            () => fixture.DaOrden.GenerarAsync(502, UserId, generarDto));
        Assert.Equal(TipoErrorOrdenPago.NoEncontrado, exGen.Tipo);

        // Intento de ejecutar orden para programación de Sucursal B
        var ejecutarDto = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "REF-TERR-TEST-1",
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };
        var exEjec = await Assert.ThrowsAsync<EjecucionOrdenPagoException>(
            () => fixture.DaEjecucion.EjecutarAsync(702, UserId, ejecutarDto));
        Assert.Equal(TipoErrorEjecucionOrdenPago.NoEncontrado, exEjec.Tipo);
    }

    private static async Task<Fixture> CreateFixtureAsync(IEnumerable<Assignment> assignments, string? role = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"FinancialScope-{Guid.NewGuid():N}")
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var db = new ApplicationDbContext(options);
        var user = new Usuario
        {
            UsuarioId = UserId,
            UsuarioName = "scope-test",
            PasswordHash = "not-a-real-password",
            Nombre = "Territorial",
            Apellidos = "Test",
            Correo = "territorial@example.test",
            TipoDocumento = "DNI",
            NumeroDocumento = "70010001",
            EstadoCodigo = "ACTIVO",
            Habilitado = true
        };
        var branches = new[]
        {
            new Sucursal { Id = BranchA, Codigo = "BR-A", Nombre = "Sucursal A", TipoSucursal = "TIENDA", Direccion = "A", Ubigeo = "150101", Activo = true, Habilitado = true },
            new Sucursal { Id = BranchB, Codigo = "BR-B", Nombre = "Sucursal B", TipoSucursal = "TIENDA", Direccion = "B", Ubigeo = "150102", Activo = true, Habilitado = true }
        };
        db.Usuario.Add(user);
        db.Sucursal.AddRange(branches);
        if (role is not null)
        {
            db.UsuarioRol.Add(new UsuarioRol
            {
                UsuarioId = UserId,
                Usuario = user,
                Rol = new Rol { RolId = 1, Codigo = role, Nombre = role, Activo = true }
            });
        }
        foreach (var assignment in assignments)
        {
            var branch = branches.Single(item => item.Id == assignment.BranchId);
            db.UsuarioSucursal.Add(new UsuarioSucursal
            {
                UsuarioId = UserId,
                Usuario = user,
                SucursalId = branch.Id,
                Sucursal = branch,
                PuedeConsultar = assignment.CanRead,
                PuedeOperar = assignment.CanOperate,
                FechaInicio = DateTime.UtcNow.AddDays(-1),
                Habilitado = true
            });
        }
        await db.SaveChangesAsync();
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, UserId.ToString()) };
        if (role is not null)
            claims.Add(new Claim(ClaimTypes.Role, role));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "isolated-test"));
        var accessor = new FixedHttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal } };
        var scope = new SucursalScopeService(accessor, db);
        var daComprobante = new DAComprobanteProveedor(db, scope);
        var daCuentaPorPagar = new DACuentaPorPagar(db, scope);
        var daProgramacion = new DAProgramacionPago(db, Options.Create(new PaymentsOptions()), NullLogger<DAProgramacionPago>.Instance, scope);
        var daOrden = new DAOrdenPago(db, NullLogger<DAOrdenPago>.Instance, scope);
        var daEjecucion = new DAEjecucionOrdenPago(db, NullLogger<DAEjecucionOrdenPago>.Instance, scope);

        return new Fixture(db, scope, daComprobante, daCuentaPorPagar, daProgramacion, daOrden, daEjecucion);
    }

    private sealed record Assignment(int BranchId, bool CanRead, bool CanOperate);

    private sealed class FixedHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }

    private sealed class Fixture(
        ApplicationDbContext db,
        SucursalScopeService scope,
        DAComprobanteProveedor daComprobante,
        DACuentaPorPagar daCuentaPorPagar,
        DAProgramacionPago daProgramacion,
        DAOrdenPago daOrden,
        DAEjecucionOrdenPago daEjecucion) : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; } = db;
        public SucursalScopeService Scope { get; } = scope;
        public DAComprobanteProveedor DaComprobante { get; } = daComprobante;
        public DACuentaPorPagar DaCuentaPorPagar { get; } = daCuentaPorPagar;
        public DAProgramacionPago DaProgramacion { get; } = daProgramacion;
        public DAOrdenPago DaOrden { get; } = daOrden;
        public DAEjecucionOrdenPago DaEjecucion { get; } = daEjecucion;

        public async Task SetupDomainEntitiesAsync()
        {
            var currency = new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true };
            var condition = new CondicionPago { CondicionPagoId = 1, Codigo = "CONTADO", Nombre = "Contado", DiasCredito = 0, CantidadCuotas = 1 };
            var supplier = new Proveedor { ProveedorId = 1, Ruc = "20100000001", RazonSocial = "Proveedor de prueba", MonedaCodigo = "PEN", Moneda = currency };
            var invoiceType = new TipoComprobante { TipoComprobanteCodigo = "FAC", Nombre = "Factura" };

            var branchA = await Db.Sucursal.SingleAsync(x => x.Id == BranchA);
            var branchB = await Db.Sucursal.SingleAsync(x => x.Id == BranchB);

            var ocA = new OrdenCompra { Id = 10, Numero = "OC-A", TipoCompra = "MATERIAL", ProveedorId = 1, Proveedor = supplier, SucursalId = BranchA, Sucursal = branchA, CondicionPagoId = 1, CondicionPago = condition, MonedaCodigo = "PEN", Moneda = currency, Estado = "APROBADA" };
            var ocB = new OrdenCompra { Id = 20, Numero = "OC-B", TipoCompra = "MATERIAL", ProveedorId = 1, Proveedor = supplier, SucursalId = BranchB, Sucursal = branchB, CondicionPagoId = 1, CondicionPago = condition, MonedaCodigo = "PEN", Moneda = currency, Estado = "APROBADA" };
            var ocSin = new OrdenCompra { Id = 30, Numero = "OC-SIN", TipoCompra = "MATERIAL", ProveedorId = 1, Proveedor = supplier, CondicionPagoId = 1, CondicionPago = condition, MonedaCodigo = "PEN", Moneda = currency, Estado = "APROBADA" };

            var recA = new Recepcion { Id = 10, Numero = "REC-A", OrdenCompraId = ocA.Id, OrdenCompra = ocA, ProveedorId = 1, Proveedor = supplier, SucursalId = BranchA, Sucursal = branchA, Placa = "A1", Transportista = "T", RucTransportista = "2010", ConductorNombre = "C", ConductorDocumento = "D1" };
            var recB = new Recepcion { Id = 20, Numero = "REC-B", OrdenCompraId = ocB.Id, OrdenCompra = ocB, ProveedorId = 1, Proveedor = supplier, SucursalId = BranchB, Sucursal = branchB, Placa = "B1", Transportista = "T", RucTransportista = "2010", ConductorNombre = "C", ConductorDocumento = "D2" };
            var recSin = new Recepcion { Id = 30, Numero = "REC-SIN", OrdenCompraId = ocSin.Id, OrdenCompra = ocSin, ProveedorId = 1, Proveedor = supplier, SucursalId = null, Placa = "S1", Transportista = "T", RucTransportista = "2010", ConductorNombre = "C", ConductorDocumento = "D3" };

            var compA = new ComprobanteProveedor { ComprobanteProveedorId = 1, ProveedorId = 1, Proveedor = supplier, TipoComprobanteCodigo = "FAC", TipoComprobante = invoiceType, Serie = "F001", Numero = "1", MonedaCodigo = "PEN", Moneda = currency, RecepcionId = recA.Id, Recepcion = recA, ImporteTotal = 100m };
            var compB = new ComprobanteProveedor { ComprobanteProveedorId = 2, ProveedorId = 1, Proveedor = supplier, TipoComprobanteCodigo = "FAC", TipoComprobante = invoiceType, Serie = "F002", Numero = "1", MonedaCodigo = "PEN", Moneda = currency, RecepcionId = recB.Id, Recepcion = recB, ImporteTotal = 100m };
            var compSin = new ComprobanteProveedor { ComprobanteProveedorId = 3, ProveedorId = 1, Proveedor = supplier, TipoComprobanteCodigo = "FAC", TipoComprobante = invoiceType, Serie = "F003", Numero = "1", MonedaCodigo = "PEN", Moneda = currency, RecepcionId = recSin.Id, Recepcion = recSin, ImporteTotal = 100m };

            var cxpA = new CuentaPorPagar { CuentaPorPagarId = 1, Codigo = "CXP-A", ProveedorId = 1, Proveedor = supplier, ComprobanteProveedorId = 1, ComprobanteProveedor = compA, FechaRegistro = new DateOnly(2026, 11, 1), FechaVencimiento = new DateOnly(2026, 11, 30), MonedaCodigo = "PEN", Moneda = currency, ImporteOriginal = 100m, ImporteMonedaBase = 100m, SaldoPendiente = 100m, Estado = EstadoCuentaPorPagar.Pendiente };
            var cxpB = new CuentaPorPagar { CuentaPorPagarId = 2, Codigo = "CXP-B", ProveedorId = 1, Proveedor = supplier, ComprobanteProveedorId = 2, ComprobanteProveedor = compB, FechaRegistro = new DateOnly(2026, 11, 1), FechaVencimiento = new DateOnly(2026, 11, 30), MonedaCodigo = "PEN", Moneda = currency, ImporteOriginal = 100m, ImporteMonedaBase = 100m, SaldoPendiente = 100m, Estado = EstadoCuentaPorPagar.Pendiente };
            var cxpSin = new CuentaPorPagar { CuentaPorPagarId = 3, Codigo = "CXP-SIN", ProveedorId = 1, Proveedor = supplier, ComprobanteProveedorId = 3, ComprobanteProveedor = compSin, FechaRegistro = new DateOnly(2026, 11, 1), FechaVencimiento = new DateOnly(2026, 11, 30), MonedaCodigo = "PEN", Moneda = currency, ImporteOriginal = 100m, ImporteMonedaBase = 100m, SaldoPendiente = 100m, Estado = EstadoCuentaPorPagar.Pendiente };

            var cuotaA = new CuotaCuentaPorPagar { CuotaCuentaPorPagarId = 101, CuentaPorPagarId = 1, CuentaPorPagar = cxpA, NumeroCuota = 1, FechaVencimiento = new DateOnly(2026, 11, 30), ImporteCuota = 100m, SaldoCuota = 100m };
            var cuotaB = new CuotaCuentaPorPagar { CuotaCuentaPorPagarId = 102, CuentaPorPagarId = 2, CuentaPorPagar = cxpB, NumeroCuota = 1, FechaVencimiento = new DateOnly(2026, 11, 30), ImporteCuota = 100m, SaldoCuota = 100m };
            var cuotaSin = new CuotaCuentaPorPagar { CuotaCuentaPorPagarId = 103, CuentaPorPagarId = 3, CuentaPorPagar = cxpSin, NumeroCuota = 1, FechaVencimiento = new DateOnly(2026, 11, 30), ImporteCuota = 100m, SaldoCuota = 100m };

            var prgA = new ProgramacionPago { ProgramacionPagoId = 501, Codigo = "PRG-A", FechaProgramacion = new DateOnly(2026, 11, 19), FechaPropuestaPago = new DateOnly(2026, 11, 20), MonedaCodigo = "PEN", ImporteTotal = 50m, Estado = EstadoProgramacionPago.Autorizada, CreadoPorUsuarioId = UserId, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8], Habilitado = true };
            var detA = new ProgramacionPagoDetalle { ProgramacionPagoDetalleId = 5011, ProgramacionPagoId = 501, ProgramacionPago = prgA, CuentaPorPagarId = 1, CuentaPorPagar = cxpA, CuotaCuentaPorPagarId = 101, CuotaCuentaPorPagar = cuotaA, ImporteProgramado = 50m, Prioridad = 1, Habilitado = true };
            prgA.Detalles.Add(detA);

            var prgB = new ProgramacionPago { ProgramacionPagoId = 502, Codigo = "PRG-B", FechaProgramacion = new DateOnly(2026, 11, 19), FechaPropuestaPago = new DateOnly(2026, 11, 20), MonedaCodigo = "PEN", ImporteTotal = 50m, Estado = EstadoProgramacionPago.Autorizada, CreadoPorUsuarioId = UserId, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8], Habilitado = true };
            var detB = new ProgramacionPagoDetalle { ProgramacionPagoDetalleId = 5021, ProgramacionPagoId = 502, ProgramacionPago = prgB, CuentaPorPagarId = 2, CuentaPorPagar = cxpB, CuotaCuentaPorPagarId = 102, CuotaCuentaPorPagar = cuotaB, ImporteProgramado = 50m, Prioridad = 1, Habilitado = true };
            prgB.Detalles.Add(detB);

            var bank = new EntidadBancaria { EntidadBancariaId = 1, Codigo = "B01", Nombre = "Banco", Habilitado = true };
            var bankAccount = new CuentaBancaria { CuentaBancariaId = 1, EntidadBancariaId = 1, EntidadBancaria = bank, MonedaCodigo = "PEN", Moneda = currency, NumeroCuenta = "123", Titular = "Titular", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 1000m, PermitePagos = true, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };

            var ordenA = new OrdenPago { OrdenPagoId = 701, ProgramacionPagoId = 501, ProgramacionPago = prgA, CodigoOrden = "OP-A", CuentaBancariaOrigenId = 1, CuentaBancariaOrigen = bankAccount, MonedaCodigo = "PEN", Moneda = currency, Importe = 50m, Estado = EstadoOrdenPago.Generada, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
            var ordenB = new OrdenPago { OrdenPagoId = 702, ProgramacionPagoId = 502, ProgramacionPago = prgB, CodigoOrden = "OP-B", CuentaBancariaOrigenId = 1, CuentaBancariaOrigen = bankAccount, MonedaCodigo = "PEN", Moneda = currency, Importe = 50m, Estado = EstadoOrdenPago.Generada, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };

            Db.AddRange(currency, condition, supplier, invoiceType, ocA, ocB, ocSin, recA, recB, recSin, compA, compB, compSin, cxpA, cxpB, cxpSin, cuotaA, cuotaB, cuotaSin, prgA, prgB, bank, bankAccount, ordenA, ordenB);
            await Db.SaveChangesAsync();
        }

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }
}
