using System.Security.Claims;
using System.Text;
using ERP_ONEMASS_BACKEND.Controllers.Contabilidad;
using ERP_ONEMASS_BACKEND.Controllers.Tesoreria;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Tesoreria;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Contabilidad;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using ERP_ONEMASS_BACKEND.Servicios.Tesoreria;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase3SeguridadYLibrosTests
{
    private static ClaimsPrincipal UsuarioConRol(string rol, int id = 700) => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.NameIdentifier, id.ToString()),
        new Claim(ClaimTypes.Role, rol)
    ], "TestAuth"));

    // =========================================================================
    // 56..65 RBAC Y SEPARACIÓN ESTRICTA EN ACCESOMODULOSAPI + CONTROLLERS
    // =========================================================================

    [Fact]
    public void Seguridad_MatrizRolesFase3_EnforcePoliticasGranularesEnAccesoModulosApi()
    {
        var analistaIng = UsuarioConRol(RolesErp.AnalistaIngresos);
        var analistaEgr = UsuarioConRol(RolesErp.AnalistaEgresos);
        var aprobador   = UsuarioConRol(RolesErp.AprobadorEgresos);
        var cajero      = UsuarioConRol(RolesErp.CajeroTesoreria);
        var respFondo   = UsuarioConRol(RolesErp.ResponsableFondoFijo);
        var ejecutor    = UsuarioConRol("EJECUTOR_TESORERIA");
        var contador    = UsuarioConRol("CONTADOR");
        var contGen     = UsuarioConRol(RolesErp.ContadorGeneral);
        var auditor     = UsuarioConRol(RolesErp.Auditor);
        var gerencia    = UsuarioConRol(RolesErp.Gerencia);
        var admin       = UsuarioConRol(RolesErp.Administrador);

        // 56. ANALISTA_INGRESOS: sí registra/confirma ingresos; NO aprueba solicitudes ni ejecuta egresos ni contabiliza
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/ingresos-tesoreria"), "POST", analistaIng));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/ingresos-tesoreria/1/confirmar"), "POST", analistaIng));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/solicitudes-egreso/1/decidir"), "POST", analistaIng));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/egresos-tesoreria"), "POST", analistaIng));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/ingreso-tesoreria/1"), "POST", analistaIng));

        // 57. ANALISTA_EGRESOS y APROBADOR_EGRESOS segregados estrictamente
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/solicitudes-egreso"), "POST", analistaEgr));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/solicitudes-egreso/1/enviar-aprobacion"), "POST", analistaEgr));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/solicitudes-egreso/1/decidir"), "POST", analistaEgr));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/egresos-tesoreria"), "POST", analistaEgr));

        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/solicitudes-egreso/1/decidir"), "POST", aprobador));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/rendiciones-fondo/1/decidir"), "POST", aprobador));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/transferencias-bancarias/1/autorizar"), "POST", aprobador));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/egresos-tesoreria/1/ejecutar"), "POST", aprobador));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/1/contabilizar"), "POST", aprobador));

        // 58. CAJERO_TESORERIA opera caja y depósitos/retiros, NO contabiliza ni toca parametrizaciones
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cajas/1/abrir"), "POST", cajero));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cajas/1/movimientos"), "POST", cajero));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cajas/1/arqueos"), "POST", cajero));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cajas/1/cerrar"), "POST", cajero));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/movimientos-bancarios/deposito-caja-banco"), "POST", cajero));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/periodos-contables"), "POST", cajero));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/parametrizaciones-contables"), "POST", cajero));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/cierre-caja-diferencia/1"), "POST", cajero));

        // 59. RESPONSABLE_FONDO_FIJO registra rendición, NO aprueba ni repone ni contabiliza
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/rendiciones-fondo"), "POST", respFondo));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/rendiciones-fondo/1/decidir"), "POST", respFondo));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/rendiciones-fondo/1/reponer"), "POST", respFondo));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/rendicion-fondo/1"), "POST", respFondo));

        // 60. EJECUTOR_TESORERIA ejecuta pagos/transferencias/comisiones/reposiciones, NO aprueba ni contabiliza
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/egresos-tesoreria/1/ejecutar"), "POST", ejecutor));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/transferencias-bancarias/1/ejecutar"), "POST", ejecutor));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/comisiones-bancarias"), "POST", ejecutor));
        Assert.True(AccesoModulosApi.Permitido(new PathString("/api/rendiciones-fondo/1/reponer"), "POST", ejecutor));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/solicitudes-egreso/1/decidir"), "POST", ejecutor));
        Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/1/contabilizar"), "POST", ejecutor));

        // 61..63. CONTADOR y CONTADOR_GENERAL contabilizan y leen, pero NO operan caja ni aprueban ni ejecutan tesorería
        foreach (var rolCont in new[] { contador, contGen })
        {
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/ingresos-tesoreria"), "GET", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/movimientos-bancarios"), "GET", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/contabilidad/libro-diario"), "GET", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/ingreso-tesoreria/1"), "POST", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/egreso-tesoreria/1"), "POST", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/cierre-caja-diferencia/1"), "POST", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/transferencia-bancaria/1"), "POST", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/rendicion-fondo/1"), "POST", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/reposicion-fondo/1"), "POST", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/comision-bancaria/1"), "POST", rolCont));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/1/contabilizar"), "POST", rolCont));

            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cajas/1/abrir"), "POST", rolCont));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cajas/1/cerrar"), "POST", rolCont));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/solicitudes-egreso/1/decidir"), "POST", rolCont));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/egresos-tesoreria/1/ejecutar"), "POST", rolCont));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/transferencias-bancarias/1/ejecutar"), "POST", rolCont));
        }

        // 64. AUDITOR y GERENCIA exclusivamente lectura (GET permitido, POST denegado)
        foreach (var sup in new[] { auditor, gerencia })
        {
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/ingresos-tesoreria"), "GET", sup));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/cajas"), "GET", sup));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/fondos-fijos"), "GET", sup));
            Assert.True(AccesoModulosApi.Permitido(new PathString("/api/movimientos-bancarios"), "GET", sup));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/ingresos-tesoreria"), "POST", sup));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/cajas/1/abrir"), "POST", sup));
            Assert.False(AccesoModulosApi.Permitido(new PathString("/api/asientos-contables/egreso-tesoreria/1"), "POST", sup));
        }

        // 65. ADMIN_ERP bloqueado de todo endpoint financiero Fase 3
        foreach (var ruta in new[]
        {
            "/api/ingresos-tesoreria", "/api/solicitudes-egreso", "/api/egresos-tesoreria",
            "/api/cajas", "/api/fondos-fijos", "/api/rendiciones-fondo",
            "/api/movimientos-bancarios", "/api/transferencias-bancarias", "/api/comisiones-bancarias",
            "/api/asientos-contables/ingreso-tesoreria/1"
        })
        {
            Assert.False(AccesoModulosApi.Permitido(new PathString(ruta), "GET", admin));
            Assert.False(AccesoModulosApi.Permitido(new PathString(ruta), "POST", admin));
        }
    }

    [Fact]
    public void Seguridad_AtributosAuthorizeEnControladoresFase3_CoherentesConPolitica()
    {
        var authIngReg = typeof(IngresosEgresosTesoreriaController).GetMethod(nameof(IngresosEgresosTesoreriaController.RegistrarIngreso))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RolesErp.AnalistaIngresos, authIngReg.Roles!);
        Assert.DoesNotContain(RolesErp.Administrador, authIngReg.Roles!);

        var authAbrirCaja = typeof(CajaFondoFijoController).GetMethod(nameof(CajaFondoFijoController.AbrirCaja))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RolesErp.CajeroTesoreria, authAbrirCaja.Roles!);
        Assert.DoesNotContain("CONTADOR", authAbrirCaja.Roles!);

        var authEjTrf = typeof(BancosTesoreriaController).GetMethod(nameof(BancosTesoreriaController.EjecutarTransferencia))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains("EJECUTOR_TESORERIA", authEjTrf.Roles!);

        var authAsientoIng = typeof(AsientoContableBackController).GetMethod(nameof(AsientoContableBackController.GenerarAsientoIngresoTesoreria))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RolesErp.ContadorGeneral, authAsientoIng.Roles!);
        Assert.Contains("CONTADOR", authAsientoIng.Roles!);

        var authLibros = typeof(LibrosContablesController).GetMethod(nameof(LibrosContablesController.LibroDiario))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single();
        Assert.Contains(RolesErp.CajeroTesoreria, authLibros.Roles!);
        Assert.Contains(RolesErp.ContadorGeneral, authLibros.Roles!);
    }

    // =========================================================================
    // 66. ALCANCE TERRITORIAL USUARIOSUCURSAL E INTER-SUCURSAL
    // =========================================================================

    [Fact]
    public async Task Territorialidad_UsuarioSucursalRestringida_BloqueaConsultaYOperacionEnSucursalAjena()
    {
        await using var fx = await LibrosFixture.CrearInMemoryAsync(permitidas: [1]); // Solo Sucursal 1

        await Assert.ThrowsAsync<AlcanceSucursalException>(() =>
            fx.IngresosEgresos.ListarIngresosAsync(2, CancellationToken.None));

        await Assert.ThrowsAsync<AlcanceSucursalException>(() =>
            fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
            {
                Codigo = "CAJ-S2", Nombre = "Caja Sucursal 2", SucursalId = 2,
                MonedaCodigo = "PEN", CuentaContableId = fx.Id1011
            }, 208, CancellationToken.None));

        await Assert.ThrowsAsync<AlcanceSucursalException>(() =>
            fx.CajaFondo.CrearFondoFijoAsync(new CrearFondoFijoDto
            {
                Codigo = "FF-S2", Nombre = "Fondo Sucursal 2", SucursalId = 2, ResponsableUsuarioId = 205,
                MonedaCodigo = "PEN", ImporteAutorizado = 300m, CuentaContableId = fx.Id1021
            }, 208, CancellationToken.None));
    }

    [Fact]
    public async Task Territorialidad_TransferenciaInterSucursalExigePermisoEnOrigenYDestino()
    {
        await using var fx = await LibrosFixture.CrearInMemoryAsync(permitidas: [1]);

        // Consulta en Sucursal 2 -> AlcanceSucursalException (403)
        await Assert.ThrowsAsync<AlcanceSucursalException>(() =>
            fx.IngresosEgresos.ListarIngresosAsync(2, CancellationToken.None));

        // Transferencia Sucursal 1 -> Sucursal 2 teniendo permiso solo en 1 -> 403
        await Assert.ThrowsAsync<AlcanceSucursalException>(() =>
            fx.Bancos.CrearTransferenciaAsync(new CrearTransferenciaBancariaDto
            {
                CuentaOrigenId = 1, CuentaDestinoId = 2,
                SucursalOrigenId = 1, SucursalDestinoId = 2,
                ImporteOrigen = 100m, Referencia = "INTER-FORBID", Concepto = "Sin permiso destino"
            }, 207, CancellationToken.None));

        // Con permiso en Sucursal 1 y 2 -> permitido
        fx.Scope.Permitidas = [1, 2];
        var trf = await fx.Bancos.CrearTransferenciaAsync(new CrearTransferenciaBancariaDto
        {
            CuentaOrigenId = 1, CuentaDestinoId = 2,
            SucursalOrigenId = 1, SucursalDestinoId = 2,
            ImporteOrigen = 100m, Referencia = "INTER-OK", Concepto = "Permitido ambas"
        }, 207, CancellationToken.None);
        Assert.Equal("Registrada", trf.Estado);
    }

    // =========================================================================
    // 67..69 INTEGRACIÓN COMPLETA LIBRO DIARIO, MAYOR, BALANCE, CSV Y BANCOS
    // =========================================================================

    [Fact]
    public async Task IntegracionTotalFase3_Diario_Mayor1011y1041y1042y1021_BalanceCuadrado_Y_ExportCsv()
    {
        await using var fx = await LibrosFixture.CrearInMemoryAsync(permitidas: null);
        var hoy = HoraPeru.Hoy();

        var catIng = await fx.IngresosEgresos.CrearCategoriaIngresoAsync(new CrearCategoriaIngresoDto
        {
            Codigo = "INT_L", Nombre = "Intereses", CuentaContableId = fx.Id772
        }, 208, CancellationToken.None);
        var catEgr = await fx.IngresosEgresos.CrearCategoriaEgresoAsync(new CrearCategoriaEgresoDto
        {
            Codigo = "SER_L", Nombre = "Servicios", CuentaContableId = fx.Id636
        }, 208, CancellationToken.None);

        // 1. Ingreso banco 1041: 500.00 (Debe 1041 / Haber 772)
        var ing = await fx.IngresosEgresos.RegistrarIngresoAsync(new RegistrarIngresoTesoreriaDto
        {
            CategoriaIngresoId = catIng.CategoriaIngresoId, SucursalId = 1, MonedaCodigo = "PEN",
            Importe = 500m, MedioPagoCodigo = "TRANSFERENCIA", CuentaBancariaId = 1,
            Referencia = "ING-LIB-1", DocumentoTipo = "NOTA", DocumentoNumero = "N-1", Concepto = "Interes 500"
        }, 201, CancellationToken.None);
        var ingConf = await fx.IngresosEgresos.ConfirmarIngresoAsync(ing.IngresoTesoreriaId,
            new ConfirmarIngresoTesoreriaDto { RowVersion = ing.RowVersion }, 201, CancellationToken.None);
        var asIng = await fx.Contabilidad.GenerarAsientoIngresoAsync(ingConf.IngresoTesoreriaId, 208);
        await fx.DaAsiento.ContabilizarAsync(asIng.AsientoContableId, 208, new ContabilizarAsientoDto { RowVersion = asIng.RowVersionAsiento });

        // 2. Caja abierta (300) + Depósito a banco 200 (Debe 1041 / Haber 1011)
        var caja = await fx.CajaFondo.CrearCajaAsync(new CrearCajaDto
        {
            Codigo = "CAJ-LIB", Nombre = "Caja Libros", SucursalId = 1, MonedaCodigo = "PEN", CuentaContableId = fx.Id1011
        }, 208, CancellationToken.None);
        await fx.CajaFondo.AbrirCajaAsync(caja.CajaId, new AbrirCajaDto { SaldoInicial = 300m }, 204, CancellationToken.None);
        var dep = await fx.Bancos.RegistrarDepositoCajaBancoAsync(new OperacionCajaBancoDto
        {
            CajaId = caja.CajaId, CuentaBancariaId = 1, Importe = 200m, Referencia = "DEP-LIB-1", Concepto = "Deposito banco"
        }, 204, CancellationToken.None);
        var asDepRead = await fx.DaAsiento.ObtenerPorIdAsync(dep.AsientoContableId);
        await fx.DaAsiento.ContabilizarAsync(dep.AsientoContableId, 208, new ContabilizarAsientoDto { RowVersion = asDepRead!.RowVersion });

        // 3. Retiro banco->caja 50 (Debe 1011 / Haber 1041)
        var ret = await fx.Bancos.RegistrarRetiroBancoCajaAsync(new OperacionCajaBancoDto
        {
            CajaId = caja.CajaId, CuentaBancariaId = 1, Importe = 50m, Referencia = "RET-LIB-1", Concepto = "Retiro sencillo"
        }, 204, CancellationToken.None);
        var asRetRead = await fx.DaAsiento.ObtenerPorIdAsync(ret.AsientoContableId);
        await fx.DaAsiento.ContabilizarAsync(ret.AsientoContableId, 208, new ContabilizarAsientoDto { RowVersion = asRetRead!.RowVersion });

        // 4. Transferencia propia Cuenta 1 (1041) -> Cuenta 2 (1042) por 150
        var trf = await fx.Bancos.CrearTransferenciaAsync(new CrearTransferenciaBancariaDto
        {
            CuentaOrigenId = 1, CuentaDestinoId = 2, SucursalOrigenId = 1, SucursalDestinoId = 1,
            ImporteOrigen = 150m, Referencia = "TRF-LIB-1", Concepto = "Traslado propio"
        }, 207, CancellationToken.None);
        var trfAut = await fx.Bancos.AutorizarTransferenciaAsync(trf.TransferenciaBancariaId,
            new AutorizarTransferenciaBancariaDto { RowVersion = trf.RowVersion }, 203, CancellationToken.None);
        var trfEj = await fx.Bancos.EjecutarTransferenciaAsync(trfAut.TransferenciaBancariaId,
            new EjecutarTransferenciaBancariaDto { RowVersion = trfAut.RowVersion }, 206, CancellationToken.None);
        var asTrf = await fx.Contabilidad.GenerarAsientoTransferenciaBancariaAsync(trfEj.TransferenciaBancariaId, 208);
        await fx.DaAsiento.ContabilizarAsync(asTrf.AsientoContableId, 208, new ContabilizarAsientoDto { RowVersion = asTrf.RowVersionAsiento });

        // 5. Comisión bancaria 15 (Debe 6391 / Haber 1041)
        var com = await fx.Bancos.RegistrarComisionBancariaAsync(new RegistrarComisionBancariaDto
        {
            CuentaBancariaId = 1, SucursalId = 1, Importe = 15m, Referencia = "COMI-LIB-1", Concepto = "Portes"
        }, 206, CancellationToken.None);
        var asCom = await fx.Contabilidad.GenerarAsientoComisionBancariaAsync(com.ComisionBancariaId, 208);
        await fx.DaAsiento.ContabilizarAsync(asCom.AsientoContableId, 208, new ContabilizarAsientoDto { RowVersion = asCom.RowVersionAsiento });

        // 6. Fondo Fijo: entrega 200 (no asiento), rendición 120 (Debe 636 / Haber 1021), reposición 120 (Debe 1021 / Haber 1041)
        var ff = await fx.CajaFondo.CrearFondoFijoAsync(new CrearFondoFijoDto
        {
            Codigo = "FF-LIB", Nombre = "Caja Chica Libros", SucursalId = 1, ResponsableUsuarioId = 205,
            MonedaCodigo = "PEN", ImporteAutorizado = 300m, CuentaContableId = fx.Id1021
        }, 208, CancellationToken.None);
        var ent = await fx.CajaFondo.EntregarFondoFijoAsync(ff.FondoFijoId, new EntregarFondoFijoDto
        {
            ImporteEntregado = 200m, MedioPagoCodigo = "TRANSFERENCIA", CuentaBancariaId = 1, Referencia = "FF-LIB-ENT"
        }, 206, CancellationToken.None);
        var ren = await fx.CajaFondo.RegistrarRendicionAsync(new RegistrarRendicionFondoDto
        {
            FondoFijoId = ff.FondoFijoId, EntregaFondoFijoId = ent.EntregaFondoFijoId,
            Detalles =
            [
                new RendicionFondoDetalleCrearDto
                {
                    FechaGasto = hoy, CategoriaEgresoId = catEgr.CategoriaEgresoId, CentroCostoId = 1,
                    TipoDocumento = "BOLETA", SerieDocumento = "B001", NumeroDocumento = "777",
                    RucProveedor = "20100047218", NombreProveedor = "Servicios SA", Concepto = "Agua", Importe = 120m
                }
            ]
        }, 205, CancellationToken.None);
        var renApr = await fx.CajaFondo.DecidirRendicionAsync(ren.RendicionFondoFijoId,
            new DecidirRendicionFondoDto { RowVersion = ren.RowVersion, Decision = "APROBAR" }, 203, CancellationToken.None);
        var asRen = await fx.Contabilidad.GenerarAsientoRendicionFondoAsync(renApr.RendicionFondoFijoId, 208);
        await fx.DaAsiento.ContabilizarAsync(asRen.AsientoContableId, 208, new ContabilizarAsientoDto { RowVersion = asRen.RowVersionAsiento });

        var renUpdated = await fx.CajaFondo.ObtenerRendicionPorIdAsync(renApr.RendicionFondoFijoId, CancellationToken.None);
        var rep = await fx.CajaFondo.ReponerFondoFijoAsync(renUpdated.RendicionFondoFijoId, new ReponerFondoFijoDto
        {
            RowVersionRendicion = renUpdated.RowVersion, ImporteRepuesto = 120m,
            MedioPagoCodigo = "TRANSFERENCIA", CuentaBancariaId = 1, Referencia = "FF-LIB-REP"
        }, 206, CancellationToken.None);
        var asRep = await fx.Contabilidad.GenerarAsientoReposicionFondoAsync(rep.ReposicionFondoFijoId, 208);
        await fx.DaAsiento.ContabilizarAsync(asRep.AsientoContableId, 208, new ContabilizarAsientoDto { RowVersion = asRep.RowVersionAsiento });

        // LIBRO DIARIO
        var diario = await fx.DaLibros.ConsultarLibroDiarioAsync(new LibroDiarioFiltroDto
        {
            Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, TamanoPagina = 100
        });
        Assert.Equal(diario.TotalDebeConsulta, diario.TotalHaberConsulta);
        Assert.Equal(1155.00m, diario.TotalDebeConsulta); // 500 + 200 + 50 + 150 + 15 + 120 + 120

        var csvDiario = await fx.DaLibros.ExportarLibroDiarioCsvAsync(new LibroDiarioFiltroDto
        {
            Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1
        }, "contador@tiendasmass.pe");
        var txtDiario = Encoding.UTF8.GetString(csvDiario);
        Assert.Contains("TOTALES,,,,,,1155.00,1155.00", txtDiario);

        // LIBRO MAYOR
        var mayor1041 = await fx.DaLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto
        {
            Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, CuentaCodigo = "1041"
        });
        var cta1041 = Assert.Single(mayor1041.Cuentas);
        Assert.Equal(700m, cta1041.MovimientoDebe);  // 500 + 200
        Assert.Equal(335m, cta1041.MovimientoHaber); // 50 + 150 + 15 + 120
        Assert.Equal(365m, cta1041.SaldoFinal);

        var mayor1042 = await fx.DaLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto
        {
            Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, CuentaCodigo = "1042"
        });
        var cta1042 = Assert.Single(mayor1042.Cuentas);
        Assert.Equal(150m, cta1042.SaldoFinal);

        var mayor1021 = await fx.DaLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto
        {
            Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1, CuentaCodigo = "1021"
        });
        var cta1021 = Assert.Single(mayor1021.Cuentas);
        Assert.Equal(120m, cta1021.MovimientoDebe);
        Assert.Equal(120m, cta1021.MovimientoHaber);
        Assert.Equal(0m, cta1021.SaldoFinal);

        // BALANCE DE COMPROBACIÓN
        var balance = await fx.DaLibros.ConsultarBalanceComprobacionAsync(new BalanceComprobacionFiltroDto
        {
            Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1
        });
        Assert.True(balance.CuadraMovimientos);
        Assert.True(balance.CuadraSaldos);
        Assert.Equal(1155.00m, balance.TotalMovimientoDebe);
        Assert.Equal(1155.00m, balance.TotalMovimientoHaber);

        var csvBalance = await fx.DaLibros.ExportarBalanceComprobacionCsvAsync(new BalanceComprobacionFiltroDto
        {
            Ejercicio = hoy.Year, Periodo = hoy.Month, SucursalId = 1
        }, "contador@tiendasmass.pe");
        var txtBalance = Encoding.UTF8.GetString(csvBalance);
        Assert.Contains("1041", txtBalance);
        Assert.Contains("TOTALES,,,,0.00,0.00,1155.00,1155.00", txtBalance);

        // CONCILIACIÓN DE MOVIMIENTOS BANCARIOS CUENTA 1 (sin duplicar movimientos de Fase 1/2)
        var movsBanco1 = await fx.Bancos.ListarMovimientosBancariosAsync(1, null, null, CancellationToken.None);
        Assert.Equal(7, movsBanco1.Count); // Ingreso(1), Dep(1), Ret(1), TrfSal(1), Comi(1), EntFF(1), RepFF(1)
        var totalAbonoBanco1 = movsBanco1.Sum(m => m.Abono);
        var totalCargoBanco1 = movsBanco1.Sum(m => m.Cargo);
        Assert.Equal(700m, totalAbonoBanco1); // 500 + 200
        Assert.Equal(535m, totalCargoBanco1); // 50 + 150 + 15 + 200 (entrega fondo) + 120 (reposición fondo)
    }
}

file sealed class LibrosFixture : IAsyncDisposable
{
    public ApplicationDbContext Db { get; }
    public LibrosStubScope Scope { get; }
    public IngresosEgresosTesoreriaService IngresosEgresos { get; }
    public CajaFondoFijoService CajaFondo { get; }
    public ContabilidadFase3Service Contabilidad { get; }
    public BancosTesoreriaService Bancos { get; }
    public DAAsientoContable DaAsiento { get; }
    public DALibrosContables DaLibros { get; }

    public int Id1011 { get; private set; }
    public int Id1021 { get; private set; }
    public int Id1041 { get; private set; }
    public int Id1042 { get; private set; }
    public int Id636 { get; private set; }
    public int Id6391 { get; private set; }
    public int Id6591 { get; private set; }
    public int Id7591 { get; private set; }
    public int Id772 { get; private set; }

    private LibrosFixture(ApplicationDbContext db, LibrosStubScope scope)
    {
        Db = db;
        Scope = scope;
        IngresosEgresos = new IngresosEgresosTesoreriaService(db, scope);
        CajaFondo = new CajaFondoFijoService(db, scope);
        var motor = new MotorContableService(db, new GeneradorAsientoService(db), scope, NullLogger<MotorContableService>.Instance);
        Contabilidad = new ContabilidadFase3Service(db, motor, scope);
        Bancos = new BancosTesoreriaService(db, scope, Contabilidad);
        DaAsiento = new DAAsientoContable(db, NullLogger<DAAsientoContable>.Instance, scope);
        DaLibros = new DALibrosContables(db, scope);
    }

    public static async Task<LibrosFixture> CrearInMemoryAsync(HashSet<int>? permitidas)
    {
        var opts = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"Fase3Libros_{Guid.NewGuid():N}")
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var fx = new LibrosFixture(new ApplicationDbContext(opts), new LibrosStubScope(permitidas));
        await fx.SembrarAsync();
        return fx;
    }

    private async Task SembrarAsync()
    {
        var ahora = DateTime.UtcNow;
        var hoy = HoraPeru.Hoy();
        byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

        Db.Moneda.Add(new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true });
        Db.Sucursal.AddRange(
            new Sucursal { Id = 1, Codigo = "S01", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new Sucursal { Id = 2, Codigo = "S02", Nombre = "Sucursal 2", TipoSucursal = "TIENDA", Activo = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });
        Db.CentroCosto.Add(new CentroCosto { CentroCostoId = 1, Codigo = "CC-01", Nombre = "Operaciones Tienda" });
        Db.PeriodoContable.Add(new PeriodoContable
        {
            Anio = hoy.Year, Mes = hoy.Month, Estado = EstadoPeriodoContable.Abierto,
            FechaCreacion = ahora, CreadoPorUsuarioId = 1, Habilitado = true, RowVersion = rv
        });

        for (var uid = 201; uid <= 210; uid++)
        {
            Db.Usuario.Add(new Usuario
            {
                UsuarioId = uid, UsuarioName = $"u{uid}", Correo = $"u{uid}@test.pe", PasswordHash = "x",
                Nombre = "User", Apellidos = $"{uid}", FechaCreacion = ahora, Habilitado = true, RowVersion = rv
            });
        }

        Db.EntidadBancaria.Add(new EntidadBancaria { EntidadBancariaId = 1, CodigoSbs = "0002", Nombre = "Banco Crédito", FechaCreacion = ahora, Habilitado = true, RowVersion = rv });
        await Db.SaveChangesAsync();

        var pcge = new PlanContablePcgeService(Db);
        await pcge.CargarCatalogoVersionadoAsync("PCGE_2026", 208);

        Id1011 = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "1011")).CuentaContableId;
        Id1021 = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "1021")).CuentaContableId;
        Id1041 = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "1041")).CuentaContableId;
        Id1042 = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "1042")).CuentaContableId;
        Id636  = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "636")).CuentaContableId;
        Id6391 = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "6391")).CuentaContableId;
        Id6591 = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "6591")).CuentaContableId;
        Id7591 = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "7591")).CuentaContableId;
        Id772  = (await Db.CuentaContable.AsNoTracking().FirstAsync(c => c.Codigo == "772")).CuentaContableId;

        Db.CuentaBancaria.AddRange(
            new CuentaBancaria { CuentaBancariaId = 1, EntidadBancariaId = 1, MonedaCodigo = "PEN", CuentaContableId = Id1041, NumeroCuenta = "191-0001", Titular = "OneMASS", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 100000m, PermitePagos = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv },
            new CuentaBancaria { CuentaBancariaId = 2, EntidadBancariaId = 1, MonedaCodigo = "PEN", CuentaContableId = Id1042, NumeroCuenta = "191-0002", Titular = "OneMASS", TipoCuentaCodigo = "CORRIENTE", LimiteOperacion = 100000m, PermitePagos = true, FechaCreacion = ahora, Habilitado = true, RowVersion = rv });

        var ini = new DateOnly(hoy.Year, 1, 1);
        Db.ParametrizacionContable.AddRange(
            CrearParam(DAParametrizacionContable.IngresoTesoreria, null, Id1041, Id772, "CAJA", "INGRESO", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.EgresoTesoreria, null, Id636, Id1041, "EGRESO", "CAJA", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.CierreCajaDiferencia, "FALTANTE", Id6591, Id1011, "DIFERENCIA_CAJA", "CAJA", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.RendicionFondoFijo, null, Id636, Id1021, "EGRESO", "FONDO_FIJO", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.ReposicionFondoFijo, null, Id1021, Id1041, "FONDO_FIJO", "REPOSICION", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.TransferenciaBancaria, null, Id1042, Id1041, "BANCO_DESTINO", "BANCO_ORIGEN", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.DepositoCajaBanco, null, Id1041, Id1011, "BANCO_DESTINO", "CAJA", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.RetiroBancoCaja, null, Id1011, Id1041, "CAJA", "BANCO_ORIGEN", ini, ahora, rv),
            CrearParam(DAParametrizacionContable.ComisionBancaria, null, Id6391, Id1041, "COMISION", "BANCO_ORIGEN", ini, ahora, rv));

        await Db.SaveChangesAsync();
    }

    private static ParametrizacionContable CrearParam(string op, string? tipoMov, int debe, int haber, string cDebe, string cHaber, DateOnly ini, DateTime ahora, byte[] rv) => new()
    {
        TipoOperacionCodigo = op,
        TipoMovimientoCodigo = tipoMov,
        CuentaDebeId = debe,
        CuentaHaberId = haber,
        FechaInicio = ini,
        FechaCreacion = ahora,
        Habilitado = true,
        RowVersion = rv,
        Detalles =
        [
            new() { Orden = 1, TipoLinea = "DEBE", Concepto = cDebe, CuentaContableId = debe, Habilitado = true },
            new() { Orden = 2, TipoLinea = "HABER", Concepto = cHaber, CuentaContableId = haber, Habilitado = true }
        ]
    };

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}

file sealed class LibrosStubScope : ISucursalScopeService
{
    public HashSet<int>? Permitidas { get; set; }
    public LibrosStubScope(HashSet<int>? permitidas) => Permitidas = permitidas;

    public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(CancellationToken cancellationToken = default)
    {
        var global = Permitidas is null;
        var set = Permitidas ?? new HashSet<int>();
        return Task.FromResult(new AlcanceTerritorialUsuario(1, true, false, global, global, set.FirstOrDefault(), [], set, set));
    }

    public Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<SucursalAutorizadaItem>>([]);

    public Task<bool> PuedeConsultarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
        => Task.FromResult(Permitidas is null || Permitidas.Contains(sucursalId));

    public Task<bool> PuedeOperarSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
        => Task.FromResult(Permitidas is null || Permitidas.Contains(sucursalId));

    public Task ValidarConsultaSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (Permitidas is not null && !Permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso de consulta en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }

    public Task ValidarOperacionSucursalAsync(int sucursalId, CancellationToken cancellationToken = default)
    {
        if (Permitidas is not null && !Permitidas.Contains(sucursalId))
            throw new AlcanceSucursalException(TipoErrorAlcanceSucursal.AccesoDenegado, $"Sin permiso de operación en sucursal {sucursalId}.");
        return Task.CompletedTask;
    }

    public Task ValidarConsultaAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task ValidarOperacionAlmacenAsync(int almacenId, int? sucursalIdEsperada = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(IQueryable<Sucursal> query, AlcanceTerritorialUsuario alcance) => query;
    public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(IQueryable<Almacen> query, AlcanceTerritorialUsuario alcance) => query;
}
