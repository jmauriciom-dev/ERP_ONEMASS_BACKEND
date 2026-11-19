using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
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
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class PaymentAuthorizationAssignmentTests
{
    private const int CreatorId = 7001;
    private const int AssignedApproverId = 7002;
    private const int OtherApproverId = 7003;
    private const int ExecutorId = 7004;
    private const int IncompatibleSuperUserId = 7099;
    private const long ProgramId = 50;
    private const long AuthorizationId = 80;

    [Theory]
    [InlineData(CreatorId)]
    [InlineData(OtherApproverId)]
    public async Task CreatorAndUnassignedUserCannotDecideAuthorization(int userId)
    {
        await using var fixture = await Fixture.CreateAsync(userId);

        var response = await fixture.Controller.DecidirAutorizacion(
            ProgramId,
            AuthorizationId,
            DecisionDto(DecisionAutorizacionPago.Aprobada),
            CancellationToken.None);

        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(response).StatusCode);
        var authorization = await fixture.Db.AutorizacionPago.SingleAsync();
        Assert.Equal(DecisionAutorizacionPago.Pendiente, authorization.Decision);
        Assert.Null(authorization.ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task AssignedApproverCanDecideAndAuditUsesThatUser()
    {
        await using var fixture = await Fixture.CreateAsync(AssignedApproverId);

        var result = await fixture.Da.DecidirAutorizacionAsync(
            ProgramId,
            AuthorizationId,
            AssignedApproverId,
            DecisionDto(DecisionAutorizacionPago.Aprobada));

        var authorization = await fixture.Db.AutorizacionPago.SingleAsync();
        var program = await fixture.Db.ProgramacionPago.SingleAsync();
        Assert.Equal(DecisionAutorizacionPago.Aprobada, authorization.Decision);
        Assert.Equal(AssignedApproverId, authorization.ModificadoPorUsuarioId);
        Assert.NotNull(authorization.FechaModificacion);
        Assert.Equal(AssignedApproverId, program.ModificadoPorUsuarioId);
        Assert.NotNull(program.FechaModificacion);
        Assert.Equal(EstadoProgramacionPago.Autorizada.ToString(), result.EstadoProgramacion);
    }

    [Fact]
    public async Task SameDecisionRetryIsIdempotentAndDifferentDecisionConflicts()
    {
        await using var fixture = await Fixture.CreateAsync(AssignedApproverId);
        var request = DecisionDto(DecisionAutorizacionPago.Aprobada);

        await fixture.Da.DecidirAutorizacionAsync(ProgramId, AuthorizationId, AssignedApproverId, request);
        var repeated = await fixture.Da.DecidirAutorizacionAsync(ProgramId, AuthorizationId, AssignedApproverId, request);
        var conflict = await Assert.ThrowsAsync<ProgramacionPagoException>(() => fixture.Da.DecidirAutorizacionAsync(
            ProgramId,
            AuthorizationId,
            AssignedApproverId,
            DecisionDto(DecisionAutorizacionPago.Rechazada, "No procede")));

        Assert.Contains("ya tenía", repeated.Mensaje, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(TipoErrorProgramacionPago.Conflicto, conflict.Tipo);
        Assert.Equal(1, await fixture.Db.AutorizacionPago.CountAsync(x => x.Decision == DecisionAutorizacionPago.Aprobada));
    }

    [Fact]
    public async Task AutorizadorAsignadoNoPuedeEjecutarOrdenDePago()
    {
        await using var fixture = await Fixture.CreateAsync(AssignedApproverId);
        await fixture.SetUpOrderAsync();

        var request = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "REF-APPROVER-EXEC-1",
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };

        var response = await fixture.OrderController.Ejecutar(1, request, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(response);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);

        var order = await fixture.Db.OrdenPago.SingleAsync();
        Assert.Equal(EstadoOrdenPago.Generada, order.Estado);
        Assert.Null(order.UsuarioEjecutorId);
        Assert.Empty(await fixture.Db.RespuestaBancaria.ToListAsync());
        Assert.Empty(await fixture.Db.PagoProveedor.ToListAsync());
    }

    [Fact]
    public async Task EjecutorDePagoNoPuedeContabilizarAsiento()
    {
        await using var fixture = await Fixture.CreateAsync(ExecutorId);
        var asientoId = await fixture.SetUpPostedPaymentAndProposedEntryAsync(ExecutorId);

        var request = new ContabilizarAsientoDto
        {
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };

        var response = await fixture.AccountingController.Contabilizar(asientoId, request, CancellationToken.None);

        var forbidden = Assert.IsType<ObjectResult>(response);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidden.StatusCode);

        var asiento = await fixture.Db.AsientoContable.SingleAsync(x => x.AsientoContableId == asientoId);
        Assert.Equal(EstadoAsientoContable.Propuesto, asiento.Estado);
        Assert.Null(asiento.ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task UsuarioConMultiplesRolesIncompatiblesSigueSujetoASeparacionDeFunciones()
    {
        await using var fixture = await Fixture.CreateAsync(IncompatibleSuperUserId, withAllRoles: true);

        // 1. Si el superusuario creó la programación, no puede autorizarla
        fixture.SetCurrentUser(IncompatibleSuperUserId);
        var decisionResponse = await fixture.Controller.DecidirAutorizacion(
            ProgramId,
            AuthorizationId,
            DecisionDto(DecisionAutorizacionPago.Aprobada),
            CancellationToken.None);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(decisionResponse).StatusCode);
        Assert.Equal(DecisionAutorizacionPago.Pendiente, (await fixture.Db.AutorizacionPago.SingleAsync()).Decision);

        // 2. Si el superusuario fue el autorizador asignado, no puede ejecutar la orden
        await fixture.AssignApproverAsync(IncompatibleSuperUserId);
        await fixture.SetUpOrderAsync();
        var execRequest = new EjecutarOrdenPagoDto
        {
            Resultado = "Confirmado",
            ReferenciaBancaria = "REF-MULTIROLE-1",
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };
        var execResponse = await fixture.OrderController.Ejecutar(1, execRequest, CancellationToken.None);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(execResponse).StatusCode);
        Assert.Equal(EstadoOrdenPago.Generada, (await fixture.Db.OrdenPago.SingleAsync()).Estado);
        Assert.Empty(await fixture.Db.PagoProveedor.ToListAsync());

        // 3. Si el superusuario fue el ejecutor del pago, no puede contabilizar el asiento
        var asientoId = await fixture.SetUpPostedPaymentAndProposedEntryAsync(IncompatibleSuperUserId);
        var postRequest = new ContabilizarAsientoDto
        {
            RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
        };
        var postResponse = await fixture.AccountingController.Contabilizar(asientoId, postRequest, CancellationToken.None);
        Assert.Equal(StatusCodes.Status403Forbidden, Assert.IsType<ObjectResult>(postResponse).StatusCode);
        Assert.Equal(EstadoAsientoContable.Propuesto, (await fixture.Db.AsientoContable.SingleAsync(x => x.AsientoContableId == asientoId)).Estado);
    }

    private static DecidirAutorizacionPagoDto DecisionDto(DecisionAutorizacionPago decision, string? comentario = null) => new()
    {
        Decision = decision,
        Comentario = comentario,
        RowVersion = Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8])
    };

    private sealed class Fixture(
        ApplicationDbContext db,
        DAProgramacionPago da,
        ProgramacionPagoBackController controller,
        DAEjecucionOrdenPago executionDa,
        OrdenPagoBackController orderController,
        DAAsientoContable accountingDa,
        AsientoContableBackController accountingController,
        FixedHttpContextAccessor accessor) : IAsyncDisposable
    {
        public ApplicationDbContext Db { get; } = db;
        public DAProgramacionPago Da { get; } = da;
        public ProgramacionPagoBackController Controller { get; } = controller;
        public DAEjecucionOrdenPago ExecutionDa { get; } = executionDa;
        public OrdenPagoBackController OrderController { get; } = orderController;
        public DAAsientoContable AccountingDa { get; } = accountingDa;
        public AsientoContableBackController AccountingController { get; } = accountingController;
        public FixedHttpContextAccessor Accessor { get; } = accessor;

        public void SetCurrentUser(int userId, params string[] roles)
        {
            var effectiveRoles = roles.Length > 0 ? roles :
            [
                RolesErp.AccesoGeneralPruebas,
                "PROGRAMADOR_PAGOS",
                "AUTORIZADOR_PAGOS",
                "EJECUTOR_TESORERIA",
                "CONTADOR"
            ];

            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
            claims.AddRange(effectiveRoles.Select(r => new Claim(ClaimTypes.Role, r)));
            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "isolated-test"));
            Accessor.HttpContext = new DefaultHttpContext { User = principal };
            Controller.ControllerContext = new ControllerContext { HttpContext = Accessor.HttpContext };
            OrderController.ControllerContext = new ControllerContext { HttpContext = Accessor.HttpContext };
            AccountingController.ControllerContext = new ControllerContext { HttpContext = Accessor.HttpContext };
        }

        public async Task AssignApproverAsync(int approverId)
        {
            var authorization = await Db.AutorizacionPago.SingleAsync();
            authorization.UsuarioAutorizadorId = approverId;
            await Db.SaveChangesAsync();
        }

        public async Task SetUpOrderAsync()
        {
            if (await Db.OrdenPago.AnyAsync()) return;

            var bank = new EntidadBancaria { EntidadBancariaId = 1, Codigo = "B01", Nombre = "Banco de Prueba", Habilitado = true };
            var bankAccount = new CuentaBancaria
            {
                CuentaBancariaId = 1,
                EntidadBancariaId = 1,
                EntidadBancaria = bank,
                MonedaCodigo = "PEN",
                NumeroCuenta = "111222333444",
                Titular = "Titular Prueba",
                TipoCuentaCodigo = "CORRIENTE",
                LimiteOperacion = 1000m,
                PermitePagos = true,
                Habilitado = true,
                RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
            };
            var program = await Db.ProgramacionPago.SingleAsync();
            var order = new OrdenPago
            {
                OrdenPagoId = 1,
                ProgramacionPagoId = program.ProgramacionPagoId,
                ProgramacionPago = program,
                CodigoOrden = "OP-2026-00000001",
                CuentaBancariaOrigenId = 1,
                CuentaBancariaOrigen = bankAccount,
                MonedaCodigo = "PEN",
                Importe = 10m,
                Estado = EstadoOrdenPago.Generada,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = CreatorId,
                Habilitado = true,
                RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
            };
            Db.AddRange(bank, bankAccount, order);
            await Db.SaveChangesAsync();
        }

        public async Task<long> SetUpPostedPaymentAndProposedEntryAsync(int executorId)
        {
            await SetUpOrderAsync();
            var order = await Db.OrdenPago.SingleAsync(x => x.OrdenPagoId == 1);
            order.Estado = EstadoOrdenPago.Confirmada;
            order.UsuarioEjecutorId = executorId;
            order.FechaEnvio = DateTimeOffset.UtcNow;
            order.ReferenciaEnvio = "REF-TEST-EXEC";

            var response = new RespuestaBancaria
            {
                RespuestaBancariaId = 1,
                OrdenPagoId = order.OrdenPagoId,
                ReferenciaBancaria = "REF-TEST-EXEC",
                FechaRespuesta = DateTimeOffset.UtcNow,
                Resultado = ResultadoBancario.Confirmado,
                ImporteConfirmado = 10m,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = executorId
            };

            var supplier = await Db.Proveedor.SingleAsync();
            var currency = await Db.Moneda.SingleAsync(x => x.MonedaCodigo == "PEN");
            var pago = new PagoProveedor
            {
                PagoProveedorId = 1,
                OrdenPagoId = order.OrdenPagoId,
                OrdenPago = order,
                ProveedorId = supplier.ProveedorId,
                Proveedor = supplier,
                FechaPago = DateOnly.FromDateTime(DateTime.UtcNow),
                MonedaCodigo = "PEN",
                Moneda = currency,
                ImporteConfirmado = 10m,
                ReferenciaBancaria = "REF-TEST-EXEC",
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = executorId
            };

            var payable = await Db.CuentaPorPagar.SingleAsync();
            var application = new AplicacionPago
            {
                AplicacionPagoId = 1,
                PagoProveedorId = 1,
                PagoProveedor = pago,
                CuentaPorPagarId = payable.CuentaPorPagarId,
                CuentaPorPagar = payable,
                ImporteAplicado = 10m,
                SaldoAnterior = 10m,
                SaldoPosterior = 0m,
                TipoAplicacion = TipoAplicacionPago.Total,
                Habilitado = true,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = executorId
            };

            var debitAccount = new CuentaContable { CuentaContableId = 1, Codigo = "4212", Nombre = "CxP", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
            var creditAccount = new CuentaContable { CuentaContableId = 2, Codigo = "1041", Nombre = "Banco", NaturalezaCodigo = "DEUDORA", PermiteMovimiento = true, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };

            var bankAccount = await Db.CuentaBancaria.SingleAsync();
            bankAccount.CuentaContableId = creditAccount.CuentaContableId;

            var period = new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
            var param = new ParametrizacionContable { ParametrizacionContableId = 1, TipoOperacionCodigo = "PAGO_PROVEEDOR", CuentaDebeId = 1, CuentaHaberId = 2, MonedaCodigo = "PEN", FechaInicio = new DateOnly(2026, 1, 1), Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };

            var asiento = new AsientoContable
            {
                AsientoContableId = 10,
                NumeroAsiento = "ASI-2026-00000010",
                FechaContable = DateOnly.FromDateTime(DateTime.UtcNow),
                TipoOperacionCodigo = "PAGO_PROVEEDOR",
                MonedaCodigo = "PEN",
                Glosa = "Asiento pago proveedor de prueba",
                TotalDebe = 10m,
                TotalHaber = 10m,
                Estado = EstadoAsientoContable.Propuesto,
                FechaCreacion = DateTime.UtcNow,
                CreadoPorUsuarioId = 9999,
                Habilitado = true,
                RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
            };
            var d1 = new AsientoContableDetalle { AsientoContableDetalleId = 1, AsientoContableId = 10, AsientoContable = asiento, CuentaContableId = 1, Debe = 10m, Haber = 0m };
            var d2 = new AsientoContableDetalle { AsientoContableDetalleId = 2, AsientoContableId = 10, AsientoContable = asiento, CuentaContableId = 2, Debe = 0m, Haber = 10m };
            asiento.Detalles.Add(d1);
            asiento.Detalles.Add(d2);

            pago.AsientoContableId = asiento.AsientoContableId;

            Db.AddRange(response, pago, application, debitAccount, creditAccount, period, param, asiento);
            await Db.SaveChangesAsync();
            return asiento.AsientoContableId;
        }

        public static async Task<Fixture> CreateAsync(int currentUserId, bool withAllRoles = false)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"PaymentAuthorization-{Guid.NewGuid():N}")
                .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var db = new ApplicationDbContext(options);
            var users = new[] { CreatorId, AssignedApproverId, OtherApproverId, ExecutorId, IncompatibleSuperUserId, currentUserId }
                .Distinct()
                .ToDictionary(id => id, NewUser);
            var approver = users[AssignedApproverId];
            var branch = new Sucursal
            {
                Id = 70,
                Codigo = "TEST-70",
                Nombre = "Sucursal de prueba",
                TipoSucursal = "TIENDA",
                Direccion = "Dirección de prueba",
                Ubigeo = "150101",
                Activo = true,
                Habilitado = true
            };
            var currency = new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true };
            var condition = new CondicionPago { CondicionPagoId = 1, Codigo = "CONTADO", Nombre = "Contado", DiasCredito = 0, CantidadCuotas = 1 };
            var supplier = new Proveedor { ProveedorId = 1, Ruc = "20100000001", RazonSocial = "Proveedor de prueba", MonedaCodigo = "PEN", Moneda = currency };
            var purchase = new OrdenCompra
            {
                Id = 1,
                Numero = "OC-TEST-1",
                TipoCompra = "MATERIAL",
                ProveedorId = supplier.ProveedorId,
                Proveedor = supplier,
                SucursalId = branch.Id,
                Sucursal = branch,
                CondicionPagoId = condition.CondicionPagoId,
                CondicionPago = condition,
                MonedaCodigo = "PEN",
                Moneda = currency,
                Estado = "APROBADA"
            };
            var receipt = new Recepcion
            {
                Id = 1,
                Numero = "REC-TEST-1",
                OrdenCompraId = purchase.Id,
                OrdenCompra = purchase,
                ProveedorId = supplier.ProveedorId,
                Proveedor = supplier,
                SucursalId = branch.Id,
                Sucursal = branch,
                Placa = "ABC-123",
                Transportista = "Transportista test",
                RucTransportista = "20100000001",
                ConductorNombre = "Conductor test",
                ConductorDocumento = "12345678"
            };
            var invoiceType = new TipoComprobante { TipoComprobanteCodigo = "FAC", Nombre = "Factura" };
            var invoice = new ComprobanteProveedor
            {
                ComprobanteProveedorId = 1,
                ProveedorId = supplier.ProveedorId,
                Proveedor = supplier,
                TipoComprobanteCodigo = "FAC",
                TipoComprobante = invoiceType,
                Serie = "F001",
                Numero = "1",
                MonedaCodigo = "PEN",
                Moneda = currency,
                RecepcionId = receipt.Id,
                Recepcion = receipt
            };
            var payable = new CuentaPorPagar
            {
                CuentaPorPagarId = 1,
                Codigo = "CXP-TEST-1",
                ProveedorId = supplier.ProveedorId,
                Proveedor = supplier,
                ComprobanteProveedorId = invoice.ComprobanteProveedorId,
                ComprobanteProveedor = invoice,
                FechaRegistro = new DateOnly(2026, 11, 1),
                FechaVencimiento = new DateOnly(2026, 11, 30),
                MonedaCodigo = "PEN",
                Moneda = currency,
                ImporteOriginal = 10,
                ImporteMonedaBase = 10,
                SaldoPendiente = 10,
                Estado = EstadoCuentaPorPagar.Pendiente
            };
            var quota = new CuotaCuentaPorPagar
            {
                CuotaCuentaPorPagarId = 1,
                CuentaPorPagarId = payable.CuentaPorPagarId,
                CuentaPorPagar = payable,
                NumeroCuota = 1,
                FechaVencimiento = new DateOnly(2026, 11, 30),
                ImporteCuota = 10,
                SaldoCuota = 10
            };
            var program = new ProgramacionPago
            {
                ProgramacionPagoId = ProgramId,
                Codigo = "PRG-TEST-50",
                FechaProgramacion = new DateOnly(2026, 11, 19),
                FechaPropuestaPago = new DateOnly(2026, 11, 20),
                MonedaCodigo = "PEN",
                ImporteTotal = 10,
                Estado = EstadoProgramacionPago.EnAutorizacion,
                CreadoPorUsuarioId = withAllRoles ? currentUserId : CreatorId,
                RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
            };
            var detail = new ProgramacionPagoDetalle
            {
                ProgramacionPagoDetalleId = 1,
                ProgramacionPagoId = ProgramId,
                ProgramacionPago = program,
                CuentaPorPagarId = payable.CuentaPorPagarId,
                CuentaPorPagar = payable,
                CuotaCuentaPorPagarId = quota.CuotaCuentaPorPagarId,
                CuotaCuentaPorPagar = quota,
                ImporteProgramado = 10,
                Prioridad = 1
            };
            program.Detalles.Add(detail);
            var authorization = new AutorizacionPago
            {
                AutorizacionPagoId = AuthorizationId,
                ProgramacionPagoId = ProgramId,
                ProgramacionPago = program,
                UsuarioAutorizadorId = AssignedApproverId,
                UsuarioAutorizador = approver,
                NivelAutorizacion = 1,
                Decision = DecisionAutorizacionPago.Pendiente,
                CreadoPorUsuarioId = withAllRoles ? currentUserId : CreatorId,
                RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
            };
            db.AddRange(users.Values);
            db.AddRange(branch, currency, condition, supplier, purchase, receipt, invoiceType, invoice, payable, quota, program, detail, authorization);
            await db.SaveChangesAsync();

            var roleClaims = withAllRoles
                ? new[] { RolesErp.AccesoGeneralPruebas, "PROGRAMADOR_PAGOS", "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA", "CONTADOR" }
                : new[] { RolesErp.AccesoGeneralPruebas, "AUTORIZADOR_PAGOS", "EJECUTOR_TESORERIA", "CONTADOR" };

            var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, currentUserId.ToString()) };
            claims.AddRange(roleClaims.Select(r => new Claim(ClaimTypes.Role, r)));

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "isolated-test"));
            var accessor = new FixedHttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal } };
            var scope = new SucursalScopeService(accessor, db);
            var da = new DAProgramacionPago(db, Options.Create(new PaymentsOptions()), NullLogger<DAProgramacionPago>.Instance, scope);
            var orderDa = new DAOrdenPago(db, NullLogger<DAOrdenPago>.Instance, scope);
            var controller = new ProgramacionPagoBackController(da, orderDa, NullLogger<ProgramacionPagoBackController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = accessor.HttpContext }
            };
            var executionDa = new DAEjecucionOrdenPago(db, NullLogger<DAEjecucionOrdenPago>.Instance, scope);
            var orderController = new OrdenPagoBackController(executionDa, NullLogger<OrdenPagoBackController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = accessor.HttpContext }
            };
            var accountingDa = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
            var accountingController = new AsientoContableBackController(accountingDa, NullLogger<AsientoContableBackController>.Instance)
            {
                ControllerContext = new ControllerContext { HttpContext = accessor.HttpContext }
            };
            return new Fixture(db, da, controller, executionDa, orderController, accountingDa, accountingController, accessor);
        }

        private static Usuario NewUser(int id) => new()
        {
            UsuarioId = id,
            UsuarioName = $"user-{id}",
            PasswordHash = "not-a-real-password",
            Nombre = "Usuario",
            Apellidos = "Test",
            Correo = $"user{id}@example.test",
            TipoDocumento = "DNI",
            NumeroDocumento = id.ToString("D8"),
            EstadoCodigo = "ACTIVO",
            Habilitado = true
        };

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    private sealed class FixedHttpContextAccessor : IHttpContextAccessor
    {
        public HttpContext? HttpContext { get; set; }
    }
}
