using System.Reflection;
using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.Maestros;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Maestros;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Pagos;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class ContabilidadMantenimientoTests
{
    private const int UserId = 42;

    [Theory]
    [InlineData("ACREEDORA", "4212")]
    [InlineData("DEUDORA", "1041")]
    [InlineData("A", "2110")]
    [InlineData("PASIVO", "2111")]
    [InlineData("D", "1010")]
    [InlineData("ACTIVO", "1011")]
    public async Task CuentaContableAceptaNaturalezasSoportadasYRegistraAuditoria(string naturaleza, string codigo)
    {
        await using var f = await Fixture.CrearAsync();
        var result = Assert.IsType<CreatedAtActionResult>(await f.Cuentas.Crear(new CuentaContableCrearDto
        {
            Codigo = codigo,
            Nombre = "Cuenta Académica",
            NaturalezaCodigo = naturaleza,
            PermiteMovimiento = true
        }, CancellationToken.None));
        var response = Assert.IsType<CuentaContableDto>(result.Value);
        var entity = await f.Db.CuentaContable.SingleAsync();
        Assert.Equal(naturaleza, entity.NaturalezaCodigo);
        Assert.Equal(UserId, entity.CreadoPorUsuarioId);
        Assert.NotEqual(default, entity.FechaCreacion);
        Assert.Equal(nameof(CuentaContableBackController.ObtenerPorId), result.ActionName);
        Assert.Equal(entity.CuentaContableId, response.CuentaContableId);
    }

    [Fact]
    public async Task CuentaContableListaYConsultaPorIdIncluyendoRowVersion()
    {
        await using var f = await Fixture.CrearAsync();
        f.Db.CuentaContable.Add(Fixture.Cuenta(1, "4212", "CxP", "ACREEDORA"));
        await f.Db.SaveChangesAsync();
        var listado = Assert.IsType<OkObjectResult>(await f.Cuentas.Listar(CancellationToken.None));
        Assert.Single(Assert.IsType<List<CuentaContableDto>>(listado.Value));
        var consulta = Assert.IsType<OkObjectResult>(await f.Cuentas.ObtenerPorId(1, CancellationToken.None));
        Assert.Equal(Convert.ToBase64String([1, 2, 3, 4, 5, 6, 7, 8]), Assert.IsType<CuentaContableDto>(consulta.Value).RowVersion);
    }

    [Fact]
    public async Task CuentaContableRechazaCodigoDuplicadoYNaturalezaNoSoportada()
    {
        await using var f = await Fixture.CrearAsync();
        f.Db.CuentaContable.Add(Fixture.Cuenta(1, "4212", "CxP", "ACREEDORA"));
        await f.Db.SaveChangesAsync();
        var duplicated = await f.Cuentas.Crear(new CuentaContableCrearDto { Codigo = "4212", Nombre = "Duplicada", NaturalezaCodigo = "ACREEDORA", PermiteMovimiento = true }, CancellationToken.None);
        var invalid = await f.Cuentas.Crear(new CuentaContableCrearDto { Codigo = "X", Nombre = "Invalida", NaturalezaCodigo = "DEBITO", PermiteMovimiento = true }, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(duplicated);
        Assert.IsType<BadRequestObjectResult>(invalid);
        Assert.Single(await f.Db.CuentaContable.ToListAsync());
    }

    [Fact]
    public async Task CuentaContableEditaConRowVersionYRechazaVersionObsoleta()
    {
        await using var f = await Fixture.CrearAsync();
        var account = Fixture.Cuenta(1, "4212", "CxP", "ACREEDORA");
        f.Db.CuentaContable.Add(account);
        await f.Db.SaveChangesAsync();
        var dto = new CuentaContableEditarDto { Codigo = "4212-A", Nombre = "CxP editada", NaturalezaCodigo = "A", PermiteMovimiento = true, RowVersion = Convert.ToBase64String(account.RowVersion) };
        var saved = Assert.IsType<OkObjectResult>(await f.Cuentas.Actualizar(1, dto, CancellationToken.None));
        Assert.Equal("4212-A", Assert.IsType<CuentaContableDto>(saved.Value).Codigo);
        Assert.Equal(UserId, (await f.Db.CuentaContable.SingleAsync()).ModificadoPorUsuarioId);
        var staleDto = new CuentaContableEditarDto { Codigo = dto.Codigo, Nombre = dto.Nombre, NaturalezaCodigo = dto.NaturalezaCodigo,
            PermiteMovimiento = dto.PermiteMovimiento, RowVersion = Convert.ToBase64String([8, 8, 8, 8, 8, 8, 8, 8]) };
        var stale = await f.Cuentas.Actualizar(1, staleDto, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(stale);
    }

    [Fact]
    public async Task CuentaContableNoPermiteDesactivarCuentaUsadaPorBanco()
    {
        await using var f = await Fixture.CrearAsync();
        var account = Fixture.Cuenta(1, "1041", "Banco", "DEUDORA");
        f.Db.CuentaContable.Add(account);
        f.Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = 4, Codigo = "TEST", Nombre = "Banco Test", Habilitado = true });
        f.Db.CuentaBancaria.Add(Fixture.BankAccount(1, 4, account.CuentaContableId));
        await f.Db.SaveChangesAsync();
        var result = await f.Cuentas.CambiarEstado(1, new EstadoMaestroContableDto { Habilitado = false, RowVersion = Convert.ToBase64String(account.RowVersion) }, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(result);
        Assert.True((await f.Db.CuentaContable.SingleAsync()).Habilitado);
    }

    [Fact]
    public async Task CuentaContableNoPermiteDesactivarCuentaUsadaPorParametrizacionOAsientoContabilizado()
    {
        await using var porParam = await Fixture.CrearAsync(withAccountingReferences: true);
        porParam.Db.ParametrizacionContable.Add(new ParametrizacionContable { ParametrizacionContableId = 1, TipoOperacionCodigo = "PAGO_PROVEEDOR", CuentaDebeId = 1, CuentaHaberId = 2, MonedaCodigo = "PEN", FechaInicio = new DateOnly(2026, 1, 1), Habilitado = true });
        await porParam.Db.SaveChangesAsync();
        var usedByParam = await porParam.Cuentas.CambiarEstado(1, new EstadoMaestroContableDto { Habilitado = false, RowVersion = Convert.ToBase64String((await porParam.Db.CuentaContable.SingleAsync(x => x.CuentaContableId == 1)).RowVersion) }, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(usedByParam);

        await using var porAsiento = await Fixture.CrearAsync(withAccountingReferences: true);
        var posted = new AsientoContable { AsientoContableId = 1, NumeroAsiento = "ASI-POSTED", FechaContable = new DateOnly(2026, 11, 19), TipoOperacionCodigo = "PAGO_PROVEEDOR", MonedaCodigo = "PEN", Glosa = "Posted", TotalDebe = 59, TotalHaber = 59, Estado = EstadoAsientoContable.Contabilizado };
        porAsiento.Db.AsientoContable.Add(posted);
        porAsiento.Db.AsientoContableDetalle.Add(new AsientoContableDetalle { AsientoContableDetalleId = 1, AsientoContableId = 1, AsientoContable = posted, CuentaContableId = 1, Debe = 59, Haber = 0 });
        await porAsiento.Db.SaveChangesAsync();
        var usedByEntry = await porAsiento.Cuentas.CambiarEstado(1, new EstadoMaestroContableDto { Habilitado = false, RowVersion = Convert.ToBase64String((await porAsiento.Db.CuentaContable.SingleAsync(x => x.CuentaContableId == 1)).RowVersion) }, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(usedByEntry);
    }

    [Fact]
    public async Task CuentaContableCambiaEstadoYAuditaCuandoNoTieneReferencias()
    {
        await using var f = await Fixture.CrearAsync();
        var account = Fixture.Cuenta(1, "4212", "CxP", "ACREEDORA");
        f.Db.CuentaContable.Add(account);
        await f.Db.SaveChangesAsync();
        var result = Assert.IsType<OkObjectResult>(await f.Cuentas.CambiarEstado(1,
            new EstadoMaestroContableDto { Habilitado = false, RowVersion = Convert.ToBase64String(account.RowVersion) }, CancellationToken.None));
        Assert.False(Assert.IsType<CuentaContableDto>(result.Value).Habilitado);
        Assert.Equal(UserId, (await f.Db.CuentaContable.SingleAsync()).ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task PeriodoContableCreaAbiertoAuditaYRechazaDuplicadoYRangoInvalido()
    {
        await using var f = await Fixture.CrearAsync();
        var created = Assert.IsType<CreatedAtActionResult>(await f.Periodos.Crear(new PeriodoContableCrearDto { Anio = 2026, Mes = 11, Estado = "Abierto" }, CancellationToken.None));
        var dto = Assert.IsType<PeriodoContableDto>(created.Value);
        var entity = await f.Db.PeriodoContable.SingleAsync();
        Assert.Equal("Abierto", dto.Estado);
        Assert.Equal(UserId, entity.CreadoPorUsuarioId);
        Assert.Equal(nameof(PeriodoContableController.ObtenerPorId), created.ActionName);
        Assert.IsType<ConflictObjectResult>(await f.Periodos.Crear(new PeriodoContableCrearDto { Anio = 2026, Mes = 11, Estado = "Abierto" }, CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await f.Periodos.Crear(new PeriodoContableCrearDto { Anio = 2026, Mes = 13, Estado = "Abierto" }, CancellationToken.None));
        Assert.Single(await f.Db.PeriodoContable.ToListAsync());
    }

    [Fact]
    public async Task PeriodoContableCierraYReabreSoloConRowVersionYAuditoria()
    {
        await using var f = await Fixture.CrearAsync();
        var period = new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
        f.Db.PeriodoContable.Add(period);
        await f.Db.SaveChangesAsync();
        var rv = Convert.ToBase64String(period.RowVersion);
        var closed = Assert.IsType<OkObjectResult>(await f.Periodos.CambiarEstado(1, new PeriodoContableEstadoDto { Estado = "Cerrado", RowVersion = rv }, CancellationToken.None));
        Assert.Equal("Cerrado", Assert.IsType<PeriodoContableDto>(closed.Value).Estado);
        Assert.Equal(UserId, (await f.Db.PeriodoContable.SingleAsync()).CerradoPorUsuarioId);
        var reopened = Assert.IsType<OkObjectResult>(await f.Periodos.CambiarEstado(1, new PeriodoContableEstadoDto { Estado = "Abierto", RowVersion = rv }, CancellationToken.None));
        Assert.Equal("Abierto", Assert.IsType<PeriodoContableDto>(reopened.Value).Estado);
        Assert.Equal(UserId, (await f.Db.PeriodoContable.SingleAsync()).ReabiertoPorUsuarioId);
        Assert.IsType<ConflictObjectResult>(await f.Periodos.CambiarEstado(1, new PeriodoContableEstadoDto { Estado = "Cerrado", RowVersion = Convert.ToBase64String([8, 8, 8, 8, 8, 8, 8, 8]) }, CancellationToken.None));
    }

    [Fact]
    public async Task PeriodoContableListaYConsultaPorIdYDevuelve404ParaNoExistente()
    {
        await using var f = await Fixture.CrearAsync();
        f.Db.PeriodoContable.Add(new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
        await f.Db.SaveChangesAsync();
        Assert.Single(Assert.IsType<List<PeriodoContableDto>>(Assert.IsType<OkObjectResult>(await f.Periodos.Listar(CancellationToken.None)).Value));
        Assert.Equal(1, Assert.IsType<PeriodoContableDto>(Assert.IsType<OkObjectResult>(await f.Periodos.ObtenerPorId(1, CancellationToken.None)).Value).PeriodoContableId);
        Assert.IsType<NotFoundObjectResult>(await f.Periodos.ObtenerPorId(2, CancellationToken.None));
    }

    [Fact]
    public async Task PeriodoContableNoPermiteTransicionDesconocidaNiCerrarConAsientoPendiente()
    {
        await using var f = await Fixture.CrearAsync();
        var period = new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] };
        f.Db.PeriodoContable.Add(period);
        f.Db.AsientoContable.Add(new AsientoContable { AsientoContableId = 1, NumeroAsiento = "ASI-TEST", FechaContable = new DateOnly(2026, 11, 19), TipoOperacionCodigo = "PAGO_PROVEEDOR", MonedaCodigo = "PEN", Glosa = "Test", TotalDebe = 59, TotalHaber = 59, Estado = EstadoAsientoContable.Propuesto });
        await f.Db.SaveChangesAsync();
        Assert.IsType<BadRequestObjectResult>(await f.Periodos.CambiarEstado(1, new PeriodoContableEstadoDto { Estado = "Desconocido", RowVersion = Convert.ToBase64String(period.RowVersion) }, CancellationToken.None));
        Assert.IsType<ConflictObjectResult>(await f.Periodos.CambiarEstado(1, new PeriodoContableEstadoDto { Estado = "Cerrado", RowVersion = Convert.ToBase64String(period.RowVersion) }, CancellationToken.None));
    }

    [Fact]
    public async Task ParametrizacionAceptaPAGO_PROVEEDORVigenciaAbiertaYAudita()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true);
        var created = Assert.IsType<CreatedAtActionResult>(await f.Parametrizaciones.Crear(f.ParamDto(), CancellationToken.None));
        var dto = Assert.IsType<ParametrizacionContableDto>(created.Value);
        var entity = await f.Db.ParametrizacionContable.SingleAsync();
        Assert.Equal("PAGO_PROVEEDOR", dto.TipoOperacionCodigo);
        Assert.Null(dto.FechaFin);
        Assert.Equal(UserId, entity.CreadoPorUsuarioId);
        Assert.Equal(1, dto.CuentaDebeId);
        Assert.Equal(2, dto.CuentaHaberId);
        Assert.Equal(nameof(ParametrizacionContableController.ObtenerPorId), created.ActionName);
    }

    [Fact]
    public async Task ParametrizacionRechazaCuentasIgualesYOperacionNoSoportada()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true);
        Assert.IsType<BadRequestObjectResult>(await f.Parametrizaciones.Crear(f.ParamDto(cuentaHaberId: 1), CancellationToken.None));
        Assert.IsType<BadRequestObjectResult>(await f.Parametrizaciones.Crear(f.ParamDto(operacion: "OTRA"), CancellationToken.None));
        Assert.Empty(await f.Db.ParametrizacionContable.ToListAsync());
    }

    [Theory]
    [InlineData(1, 2, true, true, "DEUDORA", "DEUDORA", 422)]
    [InlineData(1, 2, true, true, "ACREEDORA", "ACREEDORA", 422)]
    [InlineData(1, 2, false, true, "ACREEDORA", "DEUDORA", 422)]
    [InlineData(1, 99, true, true, "ACREEDORA", "DEUDORA", 404)]
    public async Task ParametrizacionValidaExistenciaNaturalezaYEstadoDeCuentas(int debeId, int haberId, bool debeActivo, bool haberActivo, string naturalezaDebe, string naturalezaHaber, int expectedStatus)
    {
        await using var f = await Fixture.CrearAsync();
        f.Db.CuentaContable.AddRange(
            Fixture.Cuenta(1, "4212", "CxP", naturalezaDebe, debeActivo),
            Fixture.Cuenta(2, "1041", "Banco", naturalezaHaber, haberActivo));
        f.Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", Habilitada = true });
        await f.Db.SaveChangesAsync();
        var result = await f.Parametrizaciones.Crear(f.ParamDto(debeId: debeId, cuentaHaberId: haberId), CancellationToken.None);
        Assert.Equal(expectedStatus, result switch { NotFoundObjectResult => 404, UnprocessableEntityObjectResult => 422, BadRequestObjectResult => 400, _ => 0 });
        Assert.Empty(await f.Db.ParametrizacionContable.ToListAsync());
    }

    [Fact]
    public async Task ParametrizacionRechazaCuentaSinPermisoDeMovimientoYVigenciaInvertida()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true);
        var bankAccount = await f.Db.CuentaContable.SingleAsync(x => x.CuentaContableId == 2);
        bankAccount.PermiteMovimiento = false;
        await f.Db.SaveChangesAsync();
        Assert.IsType<UnprocessableEntityObjectResult>(await f.Parametrizaciones.Crear(f.ParamDto(), CancellationToken.None));
        bankAccount.PermiteMovimiento = true;
        await f.Db.SaveChangesAsync();
        Assert.IsType<BadRequestObjectResult>(await f.Parametrizaciones.Crear(f.ParamDto(fechaInicio: new DateOnly(2026, 12, 1), fechaFin: new DateOnly(2026, 11, 1)), CancellationToken.None));
        Assert.Empty(await f.Db.ParametrizacionContable.ToListAsync());
    }

    [Fact]
    public async Task ParametrizacionRechazaVigenciasSolapadasYRowVersionObsoleta()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true);
        var original = Assert.IsType<CreatedAtActionResult>(await f.Parametrizaciones.Crear(f.ParamDto(fechaFin: new DateOnly(2026, 12, 31)), CancellationToken.None));
        Assert.IsType<ParametrizacionContableDto>(original.Value);
        Assert.IsType<ConflictObjectResult>(await f.Parametrizaciones.Crear(f.ParamDto(fechaInicio: new DateOnly(2026, 11, 1)), CancellationToken.None));
        var entity = await f.Db.ParametrizacionContable.SingleAsync();
        Assert.IsType<ConflictObjectResult>(await f.Parametrizaciones.Actualizar(entity.ParametrizacionContableId,
            new ParametrizacionContableEditarDto { TipoOperacionCodigo = "PAGO_PROVEEDOR", CuentaDebeId = 1, CuentaHaberId = 2, MonedaCodigo = "PEN", FechaInicio = new DateOnly(2026, 1, 1), RowVersion = Convert.ToBase64String([8, 8, 8, 8, 8, 8, 8, 8]) }, CancellationToken.None));
    }

    [Fact]
    public async Task ParametrizacionListaConsultaYEditaConRowVersion()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true);
        var created = Assert.IsType<CreatedAtActionResult>(await f.Parametrizaciones.Crear(f.ParamDto(fechaFin: new DateOnly(2026, 12, 31)), CancellationToken.None));
        var entity = await f.Db.ParametrizacionContable.SingleAsync();
        entity.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
        await f.Db.SaveChangesAsync();
        var edited = Assert.IsType<OkObjectResult>(await f.Parametrizaciones.Actualizar(entity.ParametrizacionContableId,
            new ParametrizacionContableEditarDto { TipoOperacionCodigo = "PAGO_PROVEEDOR", CuentaDebeId = 1, CuentaHaberId = 2, MonedaCodigo = "PEN", FechaInicio = new DateOnly(2026, 1, 1), FechaFin = null, RowVersion = Convert.ToBase64String(entity.RowVersion) }, CancellationToken.None));
        Assert.Null(Assert.IsType<ParametrizacionContableDto>(edited.Value).FechaFin);
        Assert.Single(Assert.IsType<List<ParametrizacionContableDto>>(Assert.IsType<OkObjectResult>(await f.Parametrizaciones.Listar(CancellationToken.None)).Value));
        Assert.IsType<NotFoundObjectResult>(await f.Parametrizaciones.ObtenerPorId(99, CancellationToken.None));
        Assert.IsType<ParametrizacionContableDto>(created.Value);
        Assert.Equal(UserId, (await f.Db.ParametrizacionContable.SingleAsync()).ModificadoPorUsuarioId);
    }

    [Fact]
    public async Task ParametrizacionPermiteVigenciaAbiertaYNoDesactivaSiTieneAsientoContabilizado()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true);
        var result = Assert.IsType<CreatedAtActionResult>(await f.Parametrizaciones.Crear(f.ParamDto(), CancellationToken.None));
        Assert.IsType<ParametrizacionContableDto>(result.Value);
        var param = await f.Db.ParametrizacionContable.SingleAsync();
        param.RowVersion = [1, 2, 3, 4, 5, 6, 7, 8];
        var posted = new AsientoContable { AsientoContableId = 5, NumeroAsiento = "ASI-POSTED", FechaContable = new DateOnly(2026, 11, 19), TipoOperacionCodigo = "PAGO_PROVEEDOR", MonedaCodigo = "PEN", Glosa = "Posted", TotalDebe = 59, TotalHaber = 59, Estado = EstadoAsientoContable.Contabilizado };
        f.Db.AsientoContable.Add(posted);
        f.Db.AsientoContableDetalle.Add(new AsientoContableDetalle { AsientoContableDetalleId = 1, AsientoContableId = 5, AsientoContable = posted, CuentaContableId = 1, Debe = 59, Haber = 0 });
        await f.Db.SaveChangesAsync();
        var state = await f.Parametrizaciones.CambiarEstado(param.ParametrizacionContableId,
            new EstadoMaestroContableDto { Habilitado = false, RowVersion = Convert.ToBase64String(param.RowVersion) }, CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(state);
    }

    [Fact]
    public async Task CuentaBancariaAsignaSoloCuentaContableDeudoraYTransaccional()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true);
        f.Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = 4, Codigo = "TEST", Nombre = "Banco de prueba", Habilitado = true });
        f.Db.CuentaBancaria.Add(Fixture.BankAccount(1, 4, null));
        await f.Db.SaveChangesAsync();
        var account = await f.Db.CuentaBancaria.SingleAsync();
        var da = new DACuentaBancaria(f.Db);
        var body = new ERP_ONEMASS_BACKEND.Models.DTOs.Maestros.CuentaBancariaEditarDto
        {
            EntidadBancariaId = 4, MonedaCodigo = "PEN", NumeroCuenta = "TEST-001", Titular = "Académica", TipoCuentaCodigo = "CORRIENTE",
            LimiteOperacion = 59m, PermitePagos = true, CuentaContableId = 2, RowVersion = Convert.ToBase64String(account.RowVersion)
        };
        var updated = await da.ActualizarAsync(1, body, UserId);
        Assert.Equal(2, updated.CuentaContableId);
        var invalidBody = new ERP_ONEMASS_BACKEND.Models.DTOs.Maestros.CuentaBancariaEditarDto
        {
            EntidadBancariaId = body.EntidadBancariaId, MonedaCodigo = body.MonedaCodigo, NumeroCuenta = body.NumeroCuenta,
            Titular = body.Titular, TipoCuentaCodigo = body.TipoCuentaCodigo, LimiteOperacion = body.LimiteOperacion,
            PermitePagos = body.PermitePagos, CuentaContableId = 1, RowVersion = updated.RowVersion
        };
        await Assert.ThrowsAsync<CuentaBancariaError>(() => da.ActualizarAsync(1, invalidBody, UserId));
    }

    [Fact]
    public async Task SeguridadContablePermiteSoloRolesDeMantenimientoYLecturaDeclarados()
    {
        var noRole = Usuario("OPERADOR_RECEPCION");
        var counter = Usuario("CONTADOR");
        var manager = Usuario("GESTOR_MAESTROS");
        var testRole = Usuario(RolesErp.AccesoGeneralPruebas);
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizarAsync(typeof(CuentaContableBackController), nameof(CuentaContableBackController.Crear), noRole));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizarAsync(typeof(CuentaContableBackController), nameof(CuentaContableBackController.Crear), counter));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizarAsync(typeof(CuentaContableBackController), nameof(CuentaContableBackController.Crear), manager));
        Assert.Equal(StatusCodes.Status200OK, await AuthorizarAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.Crear), testRole));
        Assert.Equal(StatusCodes.Status403Forbidden, await AuthorizarAsync(typeof(PeriodoContableController), nameof(PeriodoContableController.Crear), manager));
        Assert.True(AccesoModulosApi.Permitido("/api/parametrizaciones-contables", "POST", counter));
        Assert.False(AccesoModulosApi.Permitido("/api/parametrizaciones-contables", "POST", noRole));
    }

    [Fact]
    public async Task DAAsientoRechazaGeneracionCuandoPeriodoEstaCerrado()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true, withPayment: true);
        var period = await f.Db.PeriodoContable.SingleAsync();
        period.Estado = EstadoPeriodoContable.Cerrado;
        await f.Db.SaveChangesAsync();
        var da = new DAAsientoContable(f.Db, NullLogger<DAAsientoContable>.Instance);
        var ex = await Assert.ThrowsAsync<AsientoContableException>(() => da.GenerarDesdePagoProveedorAsync(1, UserId, null));
        Assert.Equal(TipoErrorAsientoContable.Conflicto, ex.Tipo);
        Assert.Empty(await f.Db.AsientoContable.ToListAsync());
    }

    [Fact]
    public async Task DAAsientoGeneraDosLineasCuadradasYEsIdempotente()
    {
        await using var f = await Fixture.CrearAsync(withAccountingReferences: true, withPayment: true);
        var da = new DAAsientoContable(f.Db, NullLogger<DAAsientoContable>.Instance);
        var result = await da.GenerarDesdePagoProveedorAsync(1, UserId, null);
        Assert.Equal("CREADO", result.TipoResultado);
        Assert.Equal(EstadoAsientoContable.Propuesto.ToString(), result.Estado);
        Assert.Equal(59m, result.TotalDebe);
        Assert.Equal(59m, result.TotalHaber);
        Assert.Equal(2, result.Detalles.Count);
        Assert.Equal(59m, result.Detalles.Single(x => x.Debe > 0).Debe);
        Assert.Equal(59m, result.Detalles.Single(x => x.Haber > 0).Haber);
        var contabilizar = await da.ContabilizarAsync(result.AsientoContableId, UserId, null);
        Assert.Equal("CONTABILIZADO", contabilizar.TipoResultado);
        Assert.Equal(EstadoAsientoContable.Contabilizado.ToString(), contabilizar.Estado);
        Assert.Equal(UserId, (await f.Db.AsientoContable.SingleAsync()).ModificadoPorUsuarioId);
        var contabilizarAgain = await da.ContabilizarAsync(result.AsientoContableId, UserId, null);
        Assert.Equal("EXISTENTE", contabilizarAgain.TipoResultado);
        var again = await da.GenerarDesdePagoProveedorAsync(1, UserId, null);
        Assert.Equal("EXISTENTE", again.TipoResultado);
        Assert.Single(await f.Db.AsientoContable.ToListAsync());
    }

    private static ClaimsPrincipal Usuario(string rol) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, UserId.ToString()), new Claim(ClaimTypes.Role, rol)], "tests"));

    private static async Task<int> AuthorizarAsync(Type controllerType, string action, ClaimsPrincipal user)
    {
        var method = controllerType.GetMethod(action)!;
        var authorization = method.GetCustomAttribute<AuthorizeAttribute>()!;
        var endpoint = new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(authorization), action);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, TestAuthorizationResultHandler>();
        using var provider = services.BuildServiceProvider();
        var middleware = new AuthorizationMiddleware(_ => Task.CompletedTask, provider.GetRequiredService<IAuthorizationPolicyProvider>());
        var context = new DefaultHttpContext { RequestServices = provider, User = user };
        context.SetEndpoint(endpoint);
        await middleware.Invoke(context);
        return context.Response.StatusCode;
    }

    private sealed class TestAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
    {
        public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
        {
            context.Response.StatusCode = result.Succeeded ? StatusCodes.Status200OK : result.Challenged ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        private Fixture(ApplicationDbContext db)
        {
            Db = db;
            Cuentas = new CuentaContableBackController(new DACuentaContable(db), NullLogger<CuentaContableBackController>.Instance);
            Periodos = new PeriodoContableController(new DAPeriodoContable(db), NullLogger<PeriodoContableController>.Instance);
            Parametrizaciones = new ParametrizacionContableController(new DAParametrizacionContable(db), NullLogger<ParametrizacionContableController>.Instance);
            var context = new ControllerContext { HttpContext = new DefaultHttpContext { User = Usuario(RolesErp.AccesoGeneralPruebas) } };
            Cuentas.ControllerContext = context;
            Periodos.ControllerContext = context;
            Parametrizaciones.ControllerContext = context;
        }

        public ApplicationDbContext Db { get; }
        public CuentaContableBackController Cuentas { get; }
        public PeriodoContableController Periodos { get; }
        public ParametrizacionContableController Parametrizaciones { get; }

        public static async Task<Fixture> CrearAsync(bool withAccountingReferences = false, bool withPayment = false)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase($"Accounting-{Guid.NewGuid():N}")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            var fixture = new Fixture(new ApplicationDbContext(options));
            if (withAccountingReferences || withPayment)
            {
                var currency = new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", Habilitada = true, EsMonedaBase = true };
                var debit = Cuenta(1, "4212", "CxP académica", "ACREEDORA");
                var credit = Cuenta(2, "1041", "Banco académico", "DEUDORA");
                fixture.Db.AddRange(currency, debit, credit);
                if (withPayment)
                {
                    var bank = new EntidadBancaria { EntidadBancariaId = 4, Codigo = "TEST", Nombre = "Banco académico", Habilitado = true };
                    var cuentaBancaria = BankAccount(1, 4, credit.CuentaContableId);
                    cuentaBancaria.EntidadBancaria = bank;
                    cuentaBancaria.Moneda = currency;
                    var proveedor = new Proveedor { ProveedorId = 1, Ruc = "20100000001", RazonSocial = "Proveedor académico", MonedaCodigo = "PEN", Moneda = currency };
                    var tipo = new TipoComprobante { TipoComprobanteCodigo = "FAC", Nombre = "Factura" };
                    var comprobante = new ComprobanteProveedor { ComprobanteProveedorId = 1, ProveedorId = 1, Proveedor = proveedor, TipoComprobanteCodigo = "FAC", TipoComprobante = tipo, Serie = "F001", Numero = "1", MonedaCodigo = "PEN", Moneda = currency, ImporteTotal = 59m };
                    var cxp = new CuentaPorPagar { CuentaPorPagarId = 1, Codigo = "CXP-TEST", ProveedorId = 1, Proveedor = proveedor, ComprobanteProveedorId = 1, ComprobanteProveedor = comprobante, FechaRegistro = new DateOnly(2026, 11, 1), FechaVencimiento = new DateOnly(2026, 11, 30), MonedaCodigo = "PEN", Moneda = currency, ImporteOriginal = 59m, ImporteMonedaBase = 59m, SaldoPendiente = 0m, Estado = EstadoCuentaPorPagar.Pagada };
                    var programacion = new ProgramacionPago { ProgramacionPagoId = 1, Codigo = "PRG-TEST", FechaProgramacion = new DateOnly(2026, 11, 1), FechaPropuestaPago = new DateOnly(2026, 11, 19), MonedaCodigo = "PEN", ImporteTotal = 59m, Estado = EstadoProgramacionPago.Ejecutada };
                    var order = new OrdenPago { OrdenPagoId = 1, ProgramacionPagoId = 1, ProgramacionPago = programacion, CodigoOrden = "OP-TEST", CuentaBancariaOrigenId = 1, CuentaBancariaOrigen = cuentaBancaria, MonedaCodigo = "PEN", Moneda = currency, Importe = 59m, Estado = EstadoOrdenPago.Confirmada };
                    var response = new RespuestaBancaria { RespuestaBancariaId = 1, OrdenPagoId = 1, OrdenPago = order, ReferenciaBancaria = "ACADEMICO-OP-TEST", FechaRespuesta = new DateTimeOffset(2026, 11, 19, 12, 0, 0, TimeSpan.Zero), Resultado = ResultadoBancario.Confirmado, ImporteConfirmado = 59m };
                    var pago = new PagoProveedor { PagoProveedorId = 1, OrdenPagoId = 1, OrdenPago = order, ProveedorId = 1, Proveedor = proveedor, FechaPago = new DateOnly(2026, 11, 19), MonedaCodigo = "PEN", Moneda = currency, ImporteConfirmado = 59m, ReferenciaBancaria = "ACADEMICO-OP-TEST" };
                    var application = new AplicacionPago { AplicacionPagoId = 1, PagoProveedorId = 1, PagoProveedor = pago, CuentaPorPagarId = 1, CuentaPorPagar = cxp, ImporteAplicado = 59m, SaldoAnterior = 59m, SaldoPosterior = 0m, TipoAplicacion = TipoAplicacionPago.Total };
                    fixture.Db.AddRange(bank, cuentaBancaria, proveedor, tipo, comprobante, cxp, programacion, order, response, pago, application);
                    fixture.Db.PeriodoContable.Add(new PeriodoContable { PeriodoContableId = 1, Anio = 2026, Mes = 11, Estado = EstadoPeriodoContable.Abierto, Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
                    fixture.Db.ParametrizacionContable.Add(new ParametrizacionContable { ParametrizacionContableId = 1, TipoOperacionCodigo = "PAGO_PROVEEDOR", CuentaDebeId = 1, CuentaHaberId = 2, MonedaCodigo = "PEN", FechaInicio = new DateOnly(2026, 1, 1), Habilitado = true, RowVersion = [1, 2, 3, 4, 5, 6, 7, 8] });
                }
            }
            await fixture.Db.SaveChangesAsync();
            return fixture;
        }

        public ParametrizacionContableCrearDto ParamDto(int debeId = 1, int cuentaHaberId = 2, string operacion = "PAGO_PROVEEDOR", DateOnly? fechaInicio = null, DateOnly? fechaFin = null) => new()
        {
            TipoOperacionCodigo = operacion,
            CuentaDebeId = debeId,
            CuentaHaberId = cuentaHaberId,
            MonedaCodigo = "PEN",
            FechaInicio = fechaInicio ?? new DateOnly(2026, 1, 1),
            FechaFin = fechaFin
        };

        public static CuentaContable Cuenta(int id, string codigo, string nombre, string naturaleza, bool habilitado = true) => new()
        {
            CuentaContableId = id,
            Codigo = codigo,
            Nombre = nombre,
            NaturalezaCodigo = naturaleza,
            PermiteMovimiento = true,
            Habilitado = habilitado,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };

        public static CuentaBancaria BankAccount(int id, int bankId, int? accountingId) => new()
        {
            CuentaBancariaId = id,
            EntidadBancariaId = bankId,
            MonedaCodigo = "PEN",
            NumeroCuenta = "ACADEMIC-TEST-1",
            Titular = "Cuenta de prueba",
            TipoCuentaCodigo = "CORRIENTE",
            LimiteOperacion = 59m,
            PermitePagos = true,
            CuentaContableId = accountingId,
            Habilitado = true,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8]
        };

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

}
