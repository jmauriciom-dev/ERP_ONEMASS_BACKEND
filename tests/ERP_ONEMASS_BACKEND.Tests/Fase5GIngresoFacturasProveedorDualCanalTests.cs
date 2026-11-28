using System.IO.Compression;
using System.Reflection;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ERP_ONEMASS_BACKEND.Controllers;
using ERP_ONEMASS_BACKEND.Controllers.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Controllers.Integraciones;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Configuracion;
using ERP_ONEMASS_BACKEND.Models.DTOs.Integraciones;
using ERP_ONEMASS_BACKEND.Models.DTOs.Recepciones;
using ERP_ONEMASS_BACKEND.Models.Entidades;
using ERP_ONEMASS_BACKEND.Models.Entidades.CuentasPorPagar;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Services.Comprobantes;
using ERP_ONEMASS_BACKEND.Servicios;
using ERP_ONEMASS_BACKEND.Servicios.Comprobantes;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ERP_ONEMASS_BACKEND.Tests;

public sealed class Fase5GIngresoFacturasProveedorDualCanalTests
{
    private const int UserCxpSuc1 = 9601;
    private const int UserOtroSuc1 = 9602;
    private const int UserGlobalPruebas = 9603;

    [Fact]
    public async Task CierreRecepcionSinFacturaPrevia_NoAutogeneraFactura_Y_QuedaPendienteFacturacion()
    {
        await using var fx = await DualCanalFixture.CrearAsync();
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);

        var (recId, _) = await fx.CrearRecepcionEnProcesoListaParaCierreAsync("OC-CIERRE-01", "REC-CIERRE-01", 10m);
        var cierre = new DACierreRecepcion(fx.Db, new DARecepcion(fx.Db, fx.Scope), fx.Scope);
        var recepCtrl = fx.CrearRecepcionesController(cierre);

        var emitido = Assert.IsType<OkObjectResult>(await recepCtrl.EmitirOrdenIngreso(recId, new EmitirOrdenIngresoDto { AlmacenId = 101 }));
        var resOi = Assert.IsType<OrdenIngresoEmitidaDto>(emitido.Value);
        Assert.Equal("Conforme", resOi.EstadoRecepcion);
        Assert.Equal(0, await fx.Db.ComprobanteProveedor.CountAsync());

        var facCtrl = fx.CrearFacturasController();
        var pendRes = Assert.IsType<OkObjectResult>(await facCtrl.ListarRecepcionesPendientesFacturacion(1, null, null, null, CancellationToken.None));
        var lista = Assert.IsType<List<RecepcionPendienteFacturacionDto>>(pendRes.Value);
        var hallada = Assert.Single(lista, r => r.RecepcionId == recId);
        Assert.Equal("PENDIENTE_FACTURA", hallada.EstadoFacturacion);
        Assert.Equal(10m, hallada.SaldoPendienteTotal);
    }

    [Fact]
    public async Task CanalXmlCompleto_FirmaYCdrSeparado_FlujoHastaGenerarCxP()
    {
        await using var fx = await DualCanalFixture.CrearAsync();
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);

        var facCtrl = fx.CrearFacturasController();
        var compCtrl = fx.CrearComprobanteProveedorController();

        var xml = fx.ConstruirXmlUbl(
            ruc: "20111222331",
            serieNumero: "F001-00001001",
            fechaEmision: "2026-11-20",
            moneda: "PEN",
            ocNumero: "OC-2026-1001",
            recNumeros: ["REC-2026-1001"],
            subtotal: 100m,
            igv: 18m,
            total: 118m,
            sku: "SKU-001",
            cantidad: 10m,
            precio: 10m,
            conFirma: true);

        var fileXml = CrearFormFile("factura-f001.xml", xml, "application/xml");
        var simRes = Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(fileXml, null, null, CancellationToken.None));
        var sim = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(simRes.Value);

        Assert.Equal("XML", sim.CanalOrigen);
        Assert.False(sim.EsDocumentoSimulado);
        Assert.True(sim.PuedeConfirmar);
        Assert.True(sim.ContieneFirmaDigital);
        Assert.Equal("PRESENTE_NO_VERIFICADA", sim.EstadoFirmaDigital);
        Assert.False(sim.FirmaDigitalVerificadaCriptograficamente);
        Assert.Equal("SIN_EVIDENCIA_CDR", sim.EstadoSunatCdr);
        Assert.Equal(1, sim.SucursalId);
        Assert.Equal(fx.Oc1Id, sim.OrdenCompraId);
        Assert.Equal([fx.Rec1Id], sim.RecepcionIds);
        Assert.Equal(0, await fx.Db.ComprobanteProveedor.CountAsync());

        // Paso 2: Confirmar
        var confObj = Assert.IsType<ObjectResult>(await facCtrl.ConfirmarSimulacion(
            sim.SimulacionId,
            new ConfirmarSimulacionFacturaDto { HashContenidoValidado = sim.HashContenidoValidado, IdempotencyKey = "XML-KEY-1" },
            CancellationToken.None));
        Assert.Equal(StatusCodes.Status201Created, confObj.StatusCode);
        var conf = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(confObj.Value);
        Assert.NotNull(conf.DocumentoProveedorRecibidoId);
        Assert.Equal("XML", conf.CanalOrigen);
        Assert.Equal("PENDIENTE_VALIDACION", conf.Estado);

        // Adjuntar CDR de otro comprobante -> 422
        var cdrAjeno = CrearFormFile("R-ajeno.xml", fx.ConstruirCdrXml("F999-00009999", "0", "Aceptada"), "application/xml");
        AssertStatus(422, await facCtrl.AdjuntarCdr(conf.DocumentoProveedorRecibidoId!.Value, cdrAjeno, CancellationToken.None));

        // Adjuntar CDR válido en ZIP por separado -> 200 y NO declara firma verificada
        var cdrZip = CrearZipFormFile("R-F001-1001.zip", "R-20111222331-01-F001-00001001.xml", fx.ConstruirCdrXml("F001-00001001", "0", "La Factura numero F001-00001001, ha sido aceptada"));
        var cdrOk = Assert.IsType<OkObjectResult>(await facCtrl.AdjuntarCdr(conf.DocumentoProveedorRecibidoId.Value, cdrZip, CancellationToken.None));
        var cdrDto = Assert.IsType<AdjuntarCdrRespuestaDto>(cdrOk.Value);
        Assert.Equal("CDR_ACEPTADO_CON_EVIDENCIA_DOCUMENTAL", cdrDto.EstadoSunatCdr);
        Assert.False(cdrDto.FirmaCdrVerificadaCriptograficamente);
        Assert.Equal("0", cdrDto.CodigoRespuestaCdr);

        // Validar tres vías y Generar CxP
        var valRes = Assert.IsType<OkObjectResult>(await compCtrl.Validar(conf.ComprobanteProveedorId, CancellationToken.None));
        var docRec = await fx.Db.DocumentoProveedorRecibido.AsNoTracking().SingleAsync(d => d.DocumentoProveedorRecibidoId == conf.DocumentoProveedorRecibidoId.Value);
        Assert.Equal(xml.Trim(), docRec.ContenidoXml);
        Assert.Equal("PRESENTE_NO_VERIFICADA", docRec.EstadoFirmaDigital);
        Assert.Equal("CDR_ACEPTADO_CON_EVIDENCIA_DOCUMENTAL", docRec.EstadoSunatCdr);

        var cxpRes = Assert.IsType<OkObjectResult>(await compCtrl.GenerarCuentaPorPagar(conf.ComprobanteProveedorId, CancellationToken.None));
        Assert.NotNull(cxpRes.Value);
        var cxp = await fx.Db.CuentaPorPagar.AsNoTracking().SingleAsync(c => c.ComprobanteProveedorId == conf.ComprobanteProveedorId);
        Assert.Equal(118m, cxp.ImporteOriginal);
    }

    [Fact]
    public async Task CanalSimuladorJson_ExigeSerieSimEntornoYRol_NoGeneraXml_Y_CompletaFlujo()
    {
        await using var fx = await DualCanalFixture.CrearAsync();
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        var facCtrl = fx.CrearFacturasController();
        var compCtrl = fx.CrearComprobanteProveedorController();

        // Serie sin prefijo SIM -> 400
        var dtoMalaSerie = fx.CrearDtoSimulado("F001", "1", fx.Oc1Id, [fx.Rec1Id], 10m, 10m);
        AssertStatus(400, await facCtrl.SimularJson(dtoMalaSerie, CancellationToken.None));

        // Sin rol ACCESO_GENERAL_PRUEBAS -> 403
        fx.UsarUsuario(UserCxpSuc1, "ANALISTA_CXP");
        var facCtrlAnalista = fx.CrearFacturasController();
        var dtoOk = fx.CrearDtoSimulado("SIM1", "1", fx.Oc1Id, [fx.Rec1Id], 10m, 10m);
        AssertStatus(403, await facCtrlAnalista.SimularJson(dtoOk, CancellationToken.None));
        Assert.False(AccesoModulosApi.Permitido("/api/integraciones/proveedores/facturas/simulador/simular", "POST", facCtrlAnalista.User, entornoPruebas: true));

        // En Production -> 403 incluso para ACCESO_GENERAL_PRUEBAS
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        fx.Env.EnvironmentName = Environments.Production;
        var facCtrlProd = fx.CrearFacturasController();
        AssertStatus(403, await facCtrlProd.SimularJson(dtoOk, CancellationToken.None));
        Assert.False(AccesoModulosApi.Permitido("/api/integraciones/proveedores/facturas/simulador/simular", "POST", facCtrlProd.User, entornoPruebas: false));

        // Flujo exitoso en Development/Testing
        fx.Env.EnvironmentName = Environments.Development;
        var facCtrlDev = fx.CrearFacturasController();
        var simRes = Assert.IsType<OkObjectResult>(await facCtrlDev.SimularJson(dtoOk, CancellationToken.None));
        var sim = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(simRes.Value);
        Assert.Equal("SIMULADOR", sim.CanalOrigen);
        Assert.True(sim.EsDocumentoSimulado);
        Assert.Null(sim.NombreArchivoXml);
        Assert.True(sim.PuedeConfirmar);

        var confObj = Assert.IsType<ObjectResult>(await facCtrlDev.ConfirmarSimulacion(
            sim.SimulacionId,
            new ConfirmarSimulacionFacturaDto { HashContenidoValidado = sim.HashContenidoValidado, IdempotencyKey = "SIM-KEY-1" },
            CancellationToken.None));
        Assert.Equal(StatusCodes.Status201Created, confObj.StatusCode);
        var conf = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(confObj.Value);
        Assert.Null(conf.DocumentoProveedorRecibidoId);
        Assert.Equal(0, await fx.Db.DocumentoProveedorRecibido.CountAsync());

        var comp = await fx.Db.ComprobanteProveedor.AsNoTracking().SingleAsync(c => c.ComprobanteProveedorId == conf.ComprobanteProveedorId);
        Assert.Equal("SIMULADOR", comp.CanalOrigen);
        Assert.True(comp.EsDocumentoSimulado);

        Assert.IsType<OkObjectResult>(await compCtrl.Validar(conf.ComprobanteProveedorId, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await compCtrl.GenerarCuentaPorPagar(conf.ComprobanteProveedorId, CancellationToken.None));
        Assert.Equal(1, await fx.Db.CuentaPorPagar.CountAsync(c => c.ComprobanteProveedorId == conf.ComprobanteProveedorId));
    }

    [Fact]
    public async Task XML_Malformado_DtdXxe_Vacio_Y_TamanoExcedido_Devuelven400()
    {
        await using var fx = await DualCanalFixture.CrearAsync(tamanoMaximoXmlBytes: 512);
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        var facCtrl = fx.CrearFacturasController();

        // Vacío
        AssertStatus(400, await facCtrl.SimularXml(CrearFormFile("vacio.xml", "", "application/xml"), null, null, CancellationToken.None));
        // Malformado
        AssertStatus(400, await facCtrl.SimularXml(CrearFormFile("mal.xml", "<Invoice><NoCierra></Invoice>", "application/xml"), null, null, CancellationToken.None));
        // DTD / XXE
        var xxe = "<?xml version=\"1.0\"?><!DOCTYPE foo [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]><Invoice>&xxe;</Invoice>";
        AssertStatus(400, await facCtrl.SimularXml(CrearFormFile("xxe.xml", xxe, "application/xml"), null, null, CancellationToken.None));
        // Tamaño excedido (> 512 bytes)
        var xmlGrande = fx.ConstruirXmlUbl("20111222331", "F001-00001002", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 100m, 18m, 118m, "SKU-001", 10m, 10m);
        Assert.True(Encoding.UTF8.GetByteCount(xmlGrande) > 512);
        AssertStatus(400, await facCtrl.SimularXml(CrearFormFile("grande.xml", xmlGrande, "application/xml"), null, null, CancellationToken.None));
    }

    [Fact]
    public async Task DuplicidadHashYSerieNumero_ProveedorDesconocido_SucursalNoAutorizada_OcRecepcionIncompatibles()
    {
        await using var fx = await DualCanalFixture.CrearAsync();
        var compCtrl = fx.CrearComprobanteProveedorController();

        // 1. Confirmar un XML en Suc1
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        var facCtrl = fx.CrearFacturasController();
        var xml1 = fx.ConstruirXmlUbl("20111222331", "F001-00002001", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 50m, 9m, 59m, "SKU-001", 5m, 10m);
        var sim1 = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("u1.xml", xml1, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.True(sim1.PuedeConfirmar);
        AssertStatus(201, await facCtrl.ConfirmarSimulacion(sim1.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = sim1.HashContenidoValidado }, CancellationToken.None));

        // Mismo hash XML -> DuplicadoPorHash = true, Confirmar -> 409
        var simDupHash = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("u1_dup.xml", xml1, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.True(simDupHash.DuplicadoPorHash);
        Assert.False(simDupHash.PuedeConfirmar);
        AssertStatus(409, await facCtrl.ConfirmarSimulacion(simDupHash.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simDupHash.HashContenidoValidado }, CancellationToken.None));

        // XML distinto (espacio/descripción) pero misma serie/número -> DuplicadoPorSerieNumero = true, Confirmar -> 409
        var xmlMismaSerie = fx.ConstruirXmlUbl("20111222331", "F001-00002001", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 50m, 9m, 59m, "SKU-001", 5m, 10m, conFirma: true);
        var simDupSerie = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("u1_serie.xml", xmlMismaSerie, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.False(simDupSerie.DuplicadoPorHash);
        Assert.True(simDupSerie.DuplicadoPorSerieNumero);
        Assert.False(simDupSerie.PuedeConfirmar);
        AssertStatus(409, await facCtrl.ConfirmarSimulacion(simDupSerie.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simDupSerie.HashContenidoValidado }, CancellationToken.None));

        // Proveedor desconocido -> PuedeConfirmar = false, Confirmar -> 422
        var xmlProvDesconocido = fx.ConstruirXmlUbl("20999888771", "F001-00002002", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 50m, 9m, 59m, "SKU-001", 5m, 10m);
        var simProv = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("prov.xml", xmlProvDesconocido, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.False(simProv.ProveedorValido);
        Assert.False(simProv.PuedeConfirmar);
        AssertStatus(422, await facCtrl.ConfirmarSimulacion(simProv.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simProv.HashContenidoValidado }, CancellationToken.None));

        // OC / recepción incompatibles (Rec de Suc2 con OC de Suc1) -> PuedeConfirmar = false, Confirmar -> 422
        var xmlIncomp = fx.ConstruirXmlUbl("20111222331", "F001-00002003", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-2001"], 50m, 9m, 59m, "SKU-001", 5m, 10m);
        var simIncomp = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("incomp.xml", xmlIncomp, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.False(simIncomp.PuedeConfirmar);
        Assert.Contains(simIncomp.Diferencias, d => d.Codigo == "RECEPCION_OC_INCOMPATIBLE");
        AssertStatus(422, await facCtrl.ConfirmarSimulacion(simIncomp.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simIncomp.HashContenidoValidado }, CancellationToken.None));

        // Sucursal no autorizada (usuario restringido a Suc1 intenta Suc2) -> 403 Forbidden
        fx.UsarUsuario(UserCxpSuc1, "ANALISTA_CXP");
        var facCtrlRest = fx.CrearFacturasController();
        AssertStatus(403, await facCtrlRest.ListarRecepcionesPendientesFacturacion(2, null, null, null, CancellationToken.None));
        var xmlSuc2 = fx.ConstruirXmlUbl("20111222331", "F002-00002004", "2026-11-20", "PEN", "OC-2026-2001", ["REC-2026-2001"], 100m, 18m, 118m, "SKU-001", 10m, 10m);
        AssertStatus(403, await facCtrlRest.SimularXml(CrearFormFile("suc2.xml", xmlSuc2, "application/xml"), null, null, CancellationToken.None));
    }

    [Fact]
    public async Task CantidadesDiferentes_PreciosDiferentes_IgvIncorrecto_Y_MonedaExtranjera()
    {
        await using var fx = await DualCanalFixture.CrearAsync();
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        var facCtrl = fx.CrearFacturasController();
        var compCtrl = fx.CrearComprobanteProveedorController();

        // 1. Exceso de cantidad (12 > 10 aceptados) -> PuedeConfirmar = false -> 422
        var xmlExceso = fx.ConstruirXmlUbl("20111222331", "F001-00003001", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 120m, 21.60m, 141.60m, "SKU-001", 12m, 10m);
        var simExc = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("exc.xml", xmlExceso, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.False(simExc.CantidadesValidas);
        Assert.False(simExc.PuedeConfirmar);
        AssertStatus(422, await facCtrl.ConfirmarSimulacion(simExc.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simExc.HashContenidoValidado }, CancellationToken.None));

        // 2. IGV incorrecto (10.00 en lugar de 18.00) -> IgvValido = false -> 422
        var xmlIgvMalo = fx.ConstruirXmlUbl("20111222331", "F001-00003002", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 100m, 10m, 110m, "SKU-001", 10m, 10m);
        var simIgv = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("igv.xml", xmlIgvMalo, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.False(simIgv.IgvValido);
        Assert.False(simIgv.PuedeConfirmar);
        AssertStatus(422, await facCtrl.ConfirmarSimulacion(simIgv.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simIgv.HashContenidoValidado }, CancellationToken.None));

        // 3. Precio diferente (12 en lugar de 10) -> Simular marca PreciosCoinciden=false, Confirmar pasa a PendienteValidacion y ValidarTresVias queda OBSERVADO
        var xmlPrecioDiff = fx.ConstruirXmlUbl("20111222331", "F001-00003003", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 60m, 10.80m, 70.80m, "SKU-001", 5m, 12m);
        var simPrecio = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("precio.xml", xmlPrecioDiff, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.False(simPrecio.PreciosCoinciden);
        Assert.Equal("OBSERVADO", simPrecio.ResultadoEsperadoTresVias);
        Assert.True(simPrecio.PuedeConfirmar);

        var confPrecio = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(Assert.IsType<ObjectResult>(await facCtrl.ConfirmarSimulacion(simPrecio.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simPrecio.HashContenidoValidado }, CancellationToken.None)).Value);
        await compCtrl.Validar(confPrecio.ComprobanteProveedorId, CancellationToken.None);
        var valObs = await fx.Db.ValidacionDocumentaria.AsNoTracking().SingleAsync(v => v.ComprobanteProveedorId == confPrecio.ComprobanteProveedorId);
        Assert.Equal("OBSERVADO", valObs.ResultadoCodigo);
        // Al estar OBSERVADO, generar CxP debe rechazarse (400)
        AssertStatus(400, await compCtrl.GenerarCuentaPorPagar(confPrecio.ComprobanteProveedorId, CancellationToken.None));

        // 4. Moneda extranjera USD con tipo de cambio desde TipoCambio (3.75) -> CxP usa TipoCambio=3.75 y ImporteMonedaBase
        var xmlUsd = fx.ConstruirXmlUbl("20111222331", "F001-00003004", "2026-11-20", "USD", "OC-2026-USD1", ["REC-2026-USD1"], 100m, 18m, 118m, "SKU-001", 10m, 10m);
        var simUsd = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("usd.xml", xmlUsd, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.Equal("USD", simUsd.MonedaCodigo);
        Assert.Equal(3.75m, simUsd.TipoCambio);
        Assert.Equal(442.50m, simUsd.ImporteTotalMonedaBase);
        Assert.True(simUsd.PuedeConfirmar);

        var confUsd = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(Assert.IsType<ObjectResult>(await facCtrl.ConfirmarSimulacion(simUsd.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simUsd.HashContenidoValidado }, CancellationToken.None)).Value);
        Assert.IsType<OkObjectResult>(await compCtrl.Validar(confUsd.ComprobanteProveedorId, CancellationToken.None));
        Assert.IsType<OkObjectResult>(await compCtrl.GenerarCuentaPorPagar(confUsd.ComprobanteProveedorId, CancellationToken.None));
        var cxpUsd = await fx.Db.CuentaPorPagar.AsNoTracking().SingleAsync(c => c.ComprobanteProveedorId == confUsd.ComprobanteProveedorId);
        Assert.Equal("USD", cxpUsd.MonedaCodigo);
        Assert.Equal(3.75m, cxpUsd.TipoCambio);
        Assert.Equal(442.50m, cxpUsd.ImporteMonedaBase);
    }

    [Fact]
    public async Task ParcialesYMultiRecepciones_SeguridadSimulacionExpiradaManipuladaEIdempotente()
    {
        await using var fx = await DualCanalFixture.CrearAsync();
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        var facCtrl = fx.CrearFacturasController();
        var compCtrl = fx.CrearComprobanteProveedorController();

        // 1. Simulación manipulada (hash alterado) -> 422; otro usuario -> 403; expirada -> 422
        var xmlBase = fx.ConstruirXmlUbl("20111222331", "F001-00004001", "2026-11-20", "PEN", "OC-2026-MULTI", ["REC-2026-M1", "REC-2026-M2"], 100m, 18m, 118m, "SKU-001", 10m, 10m);
        var simMulti = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("multi.xml", xmlBase, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.Equal(2, simMulti.RecepcionIds.Count); // REC-2026-M1 (6u) + REC-2026-M2 (4u) = 10u
        Assert.True(simMulti.PuedeConfirmar);

        // Manipulación posterior del hash -> 422
        AssertStatus(422, await facCtrl.ConfirmarSimulacion(simMulti.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = new string('a', 64) }, CancellationToken.None));

        // Otro usuario intenta confirmar simulación ajena -> 403
        fx.UsarUsuario(UserOtroSuc1, "ANALISTA_CXP");
        var facCtrlOtro = fx.CrearFacturasController();
        AssertStatus(403, await facCtrlOtro.ConfirmarSimulacion(simMulti.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simMulti.HashContenidoValidado }, CancellationToken.None));

        // Confirmación idempotente (primero 201, segundo 200 sin duplicar)
        fx.UsarUsuario(UserGlobalPruebas, RolesErp.AccesoGeneralPruebas);
        var c1Obj = Assert.IsType<ObjectResult>(await facCtrl.ConfirmarSimulacion(simMulti.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simMulti.HashContenidoValidado, IdempotencyKey = "IDEM-MULTI-1" }, CancellationToken.None));
        Assert.Equal(StatusCodes.Status201Created, c1Obj.StatusCode);
        var c1 = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(c1Obj.Value);
        Assert.False(c1.EsIdempotente);

        var c2Obj = Assert.IsType<OkObjectResult>(await facCtrl.ConfirmarSimulacion(simMulti.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simMulti.HashContenidoValidado, IdempotencyKey = "IDEM-MULTI-1" }, CancellationToken.None));
        var c2 = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(c2Obj.Value);
        Assert.True(c2.EsIdempotente);
        Assert.Equal(c1.ComprobanteProveedorId, c2.ComprobanteProveedorId);
        Assert.Equal(1, await fx.Db.ComprobanteProveedor.CountAsync(c => c.Serie == "F001" && c.Numero == "00004001"));

        // Validación 3 vías de 1 factura asociada a 2 recepciones -> CONFORME
        Assert.IsType<OkObjectResult>(await compCtrl.Validar(c1.ComprobanteProveedorId, CancellationToken.None));
        var valMulti = await fx.Db.ValidacionDocumentaria.AsNoTracking().SingleAsync(v => v.ComprobanteProveedorId == c1.ComprobanteProveedorId);
        Assert.Equal("CONFORME", valMulti.ResultadoCodigo);

        // Expiración de simulación -> 422
        var xmlExp = fx.ConstruirXmlUbl("20111222331", "F001-00004002", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 30m, 5.40m, 35.40m, "SKU-001", 3m, 10m);
        var simExp = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("exp.xml", xmlExp, "application/xml"), null, null, CancellationToken.None)).Value);
        var entSimExp = await fx.Db.SimulacionIngresoFacturaProveedor.FirstAsync(s => s.SimulacionId == simExp.SimulacionId);
        entSimExp.ExpiraEnUtc = DateTime.UtcNow.AddMinutes(-5);
        await fx.Db.SaveChangesAsync();

        AssertStatus(422, await facCtrl.ConfirmarSimulacion(simExp.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = simExp.HashContenidoValidado }, CancellationToken.None));

        // 2. Varias facturas parciales sobre una misma recepción (REC-2026-1001 tiene 10u: factura parcial 4u + 6u)
        var xmlP1 = fx.ConstruirXmlUbl("20111222331", "F001-00004010", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 40m, 7.20m, 47.20m, "SKU-001", 4m, 10m);
        var sp1 = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("p1.xml", xmlP1, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.True(sp1.EsFacturacionParcial);
        Assert.True(sp1.PuedeConfirmar);
        var cp1 = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(Assert.IsType<ObjectResult>(await facCtrl.ConfirmarSimulacion(sp1.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = sp1.HashContenidoValidado }, CancellationToken.None)).Value);
        Assert.IsType<OkObjectResult>(await compCtrl.Validar(cp1.ComprobanteProveedorId, CancellationToken.None));
        Assert.Equal("CONFORME", (await fx.Db.ValidacionDocumentaria.AsNoTracking().SingleAsync(v => v.ComprobanteProveedorId == cp1.ComprobanteProveedorId)).ResultadoCodigo);

        // Consulta recepciones pendientes ahora muestra FACTURADA_PARCIAL con saldo 6
        var pendMid = Assert.IsType<List<RecepcionPendienteFacturacionDto>>(Assert.IsType<OkObjectResult>(await facCtrl.ListarRecepcionesPendientesFacturacion(1, null, fx.Oc1Id, null, CancellationToken.None)).Value);
        var recMid = Assert.Single(pendMid, p => p.RecepcionId == fx.Rec1Id);
        Assert.Equal("FACTURADA_PARCIAL", recMid.EstadoFacturacion);
        Assert.Equal(6m, recMid.SaldoPendienteTotal);

        // Segunda factura parcial por las 6u restantes -> cierra saldo pendiente
        var xmlP2 = fx.ConstruirXmlUbl("20111222331", "F001-00004011", "2026-11-20", "PEN", "OC-2026-1001", ["REC-2026-1001"], 60m, 10.80m, 70.80m, "SKU-001", 6m, 10m);
        var sp2 = Assert.IsType<SimulacionFacturaProveedorRespuestaDto>(Assert.IsType<OkObjectResult>(await facCtrl.SimularXml(CrearFormFile("p2.xml", xmlP2, "application/xml"), null, null, CancellationToken.None)).Value);
        Assert.True(sp2.PuedeConfirmar);
        var cp2 = Assert.IsType<ConfirmacionFacturaProveedorRespuestaDto>(Assert.IsType<ObjectResult>(await facCtrl.ConfirmarSimulacion(sp2.SimulacionId, new ConfirmarSimulacionFacturaDto { HashContenidoValidado = sp2.HashContenidoValidado }, CancellationToken.None)).Value);
        Assert.IsType<OkObjectResult>(await compCtrl.Validar(cp2.ComprobanteProveedorId, CancellationToken.None));

        var pendFin = Assert.IsType<List<RecepcionPendienteFacturacionDto>>(Assert.IsType<OkObjectResult>(await facCtrl.ListarRecepcionesPendientesFacturacion(1, null, fx.Oc1Id, null, CancellationToken.None)).Value);
        Assert.DoesNotContain(pendFin, p => p.RecepcionId == fx.Rec1Id);
    }

    private static IFormFile CrearFormFile(string nombreArchivo, string contenido, string contentType)
    {
        var bytes = Encoding.UTF8.GetBytes(contenido);
        var ms = new MemoryStream(bytes);
        return new FormFile(ms, 0, bytes.Length, "file", nombreArchivo)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static IFormFile CrearZipFormFile(string zipNombre, string entryNombre, string contenidoXml)
    {
        using var zipMs = new MemoryStream();
        using (var archive = new ZipArchive(zipMs, ZipArchiveMode.Create, leaveOpen: true))
        {
            var entry = archive.CreateEntry(entryNombre);
            using var entryStream = entry.Open();
            using var writer = new StreamWriter(entryStream, new UTF8Encoding(false));
            writer.Write(contenidoXml);
        }
        var bytes = zipMs.ToArray();
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "archivoCdr", zipNombre)
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/zip"
        };
    }

    private static void AssertStatus(int expectedStatus, IActionResult result)
    {
        var obj = Assert.IsAssignableFrom<ObjectResult>(result);
        Assert.Equal(expectedStatus, obj.StatusCode);
    }
}

file sealed class DualCanalFixture : IAsyncDisposable
{
    private const int UserCxpSuc1 = 9601;
    private const int UserOtroSuc1 = 9602;
    private const int UserGlobalPruebas = 9603;
    private readonly SqliteConnection _conn;
        private readonly HttpContextAccessor _httpAccessor = new();
        public ApplicationDbContext Db { get; }
        public ISucursalScopeService Scope { get; private set; }
        public DualHostEnv Env { get; } = new();
        public IngresoFacturaProveedorOptions OptionsCfg { get; }

        public long Oc1Id { get; private set; }
        public long Rec1Id { get; private set; }
        public long Oc2Id { get; private set; }
        public long Rec2Id { get; private set; }
        public long OcUsdId { get; private set; }
        public long RecUsdId { get; private set; }
        public long OcMultiId { get; private set; }
        public long RecMulti1Id { get; private set; }
        public long RecMulti2Id { get; private set; }

        private DualCanalFixture(ApplicationDbContext db, SqliteConnection conn, long tamanoMaximoXmlBytes)
        {
            Db = db;
            _conn = conn;
            Scope = new SucursalScopeService(_httpAccessor, db);
            OptionsCfg = new IngresoFacturaProveedorOptions
            {
                TamanoMaximoXmlBytes = tamanoMaximoXmlBytes,
                TamanoMaximoCdrBytes = 5 * 1024 * 1024,
                MinutosExpiracionSimulacion = 30
            };
        }

        public void UsarUsuario(int userId, string rol)
        {
            _httpAccessor.HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, userId.ToString()), new Claim(ClaimTypes.Role, rol), new Claim(ClaimTypes.Name, $"user{userId}")],
                    "TestAuth"))
            };
            Scope = new SucursalScopeService(_httpAccessor, Db);
        }

        private T ConCtx<T>(T ctrl) where T : ControllerBase
        {
            ctrl.ControllerContext = new ControllerContext
            {
                HttpContext = _httpAccessor.HttpContext ?? new DefaultHttpContext()
            };
            return ctrl;
        }

        public FacturasProveedorIntegracionController CrearFacturasController()
        {
            var lector = new LectorFacturaXmlService(Options.Create(OptionsCfg));
            var daRec = new DARecepcion(Db, Scope);
            var ingreso = new IngresoFacturaProveedorService(Db, lector, daRec, Scope, Env, Options.Create(OptionsCfg));
            return ConCtx(new FacturasProveedorIntegracionController(Db, lector, Scope, ingreso, daRec, Env));
        }

        public ComprobanteProveedorBackController CrearComprobanteProveedorController()
            => ConCtx(new ComprobanteProveedorBackController(new DAComprobanteProveedor(Db, Scope), Db, Scope));

        public RecepcionesController CrearRecepcionesController(DACierreRecepcion cierre)
        {
            var da = new DARecepcion(Db, Scope);
            var sunat = new SunatSimulado();
            return ConCtx(new RecepcionesController(
                da,
                new DARecepcionDocumental(Db, da, sunat, Scope),
                new DAConteoRecepcion(Db, da),
                new DAInspeccionCalidad(Db, da),
                new DAComprobanteRecepcion(Db, da),
                cierre,
                new DASimulacionFacturaProveedor(Db, Scope, NullLogger<DASimulacionFacturaProveedor>.Instance),
                Env,
                NullLogger<RecepcionesController>.Instance));
        }

        public SimularFacturaDualDto CrearDtoSimulado(string serie, string numero, long ocId, List<long> recIds, decimal cantidad, decimal precio)
        {
            var sub = Math.Round(cantidad * precio, 2);
            var igv = Math.Round(sub * 0.18m, 2);
            return new SimularFacturaDualDto
            {
                RucProveedor = "20111222331",
                TipoComprobanteCodigo = "FACTURA",
                Serie = serie,
                Numero = numero,
                FechaEmision = new DateOnly(2026, 11, 20),
                MonedaCodigo = "PEN",
                Subtotal = sub,
                Impuesto = igv,
                ImporteTotal = sub + igv,
                OrdenCompraId = ocId,
                RecepcionIds = recIds,
                Lineas =
                [
                    new SimularFacturaDualLineaDto
                    {
                        CodigoProducto = "SKU-001",
                        Descripcion = "Prod 1",
                        Cantidad = cantidad,
                        PrecioUnitario = precio,
                        Subtotal = sub,
                        PorcentajeImpuesto = 18m,
                        ImporteImpuesto = igv,
                        ImporteTotal = sub + igv
                    }
                ]
            };
        }

        public string ConstruirXmlUbl(
            string ruc,
            string serieNumero,
            string fechaEmision,
            string moneda,
            string ocNumero,
            IEnumerable<string> recNumeros,
            decimal subtotal,
            decimal igv,
            decimal total,
            string sku,
            decimal cantidad,
            decimal precio,
            bool conFirma = false)
        {
            var despatchXml = string.Join("", recNumeros.Select(r => $"<cac:DespatchDocumentReference><cbc:ID>{r}</cbc:ID></cac:DespatchDocumentReference>"));
            var firmaXml = conFirma
                ? "<ext:UBLExtensions xmlns:ext=\"urn:oasis:names:specification:ubl:schema:xsd:CommonExtensionComponents-2\"><ext:UBLExtension><ext:ExtensionContent><ds:Signature xmlns:ds=\"http://www.w3.org/2000/09/xmldsig#\"><ds:SignatureValue>DUMMYBASE64SIG==</ds:SignatureValue></ds:Signature></ext:ExtensionContent></ext:UBLExtension></ext:UBLExtensions>"
                : string.Empty;

            return FormattableString.Invariant($"<?xml version=\"1.0\" encoding=\"utf-8\"?><Invoice xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:Invoice-2\" xmlns:cac=\"urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2\" xmlns:cbc=\"urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2\">{firmaXml}<cbc:ID>{serieNumero}</cbc:ID><cbc:IssueDate>{fechaEmision}</cbc:IssueDate><cbc:InvoiceTypeCode>01</cbc:InvoiceTypeCode><cbc:DocumentCurrencyCode>{moneda}</cbc:DocumentCurrencyCode><cac:OrderReference><cbc:ID>{ocNumero}</cbc:ID></cac:OrderReference>{despatchXml}<cac:AccountingSupplierParty><cac:Party><cac:PartyIdentification><cbc:ID>{ruc}</cbc:ID></cac:PartyIdentification><cac:PartyLegalEntity><cbc:RegistrationName>Prov 1</cbc:RegistrationName></cac:PartyLegalEntity></cac:Party></cac:AccountingSupplierParty><cac:TaxTotal><cbc:TaxAmount currencyID=\"{moneda}\">{igv:0.00}</cbc:TaxAmount></cac:TaxTotal><cac:LegalMonetaryTotal><cbc:LineExtensionAmount currencyID=\"{moneda}\">{subtotal:0.00}</cbc:LineExtensionAmount><cbc:PayableAmount currencyID=\"{moneda}\">{total:0.00}</cbc:PayableAmount></cac:LegalMonetaryTotal><cac:InvoiceLine><cbc:ID>1</cbc:ID><cbc:InvoicedQuantity>{cantidad:0.###}</cbc:InvoicedQuantity><cbc:LineExtensionAmount currencyID=\"{moneda}\">{subtotal:0.00}</cbc:LineExtensionAmount><cac:Item><cbc:Description>Producto 1</cbc:Description><cac:SellersItemIdentification><cbc:ID>{sku}</cbc:ID></cac:SellersItemIdentification></cac:Item><cac:Price><cbc:PriceAmount currencyID=\"{moneda}\">{precio:0.00}</cbc:PriceAmount></cac:Price></cac:InvoiceLine></Invoice>");
        }

        public string ConstruirCdrXml(string docRefId, string responseCode, string description) =>
            $"<?xml version=\"1.0\" encoding=\"utf-8\"?><ApplicationResponse xmlns=\"urn:oasis:names:specification:ubl:schema:xsd:ApplicationResponse-2\" xmlns:cac=\"urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2\" xmlns:cbc=\"urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2\"><cac:DocumentResponse><cac:Response><cbc:ResponseCode>{responseCode}</cbc:ResponseCode><cbc:Description>{description}</cbc:Description></cac:Response><cac:DocumentReference><cbc:ID>{docRefId}</cbc:ID></cac:DocumentReference></cac:DocumentResponse></ApplicationResponse>";

        public async Task<(long recId, long ocId)> CrearRecepcionEnProcesoListaParaCierreAsync(string numOc, string numRec, decimal cant)
        {
            var ahora = DateTime.UtcNow;
            var oc = new OrdenCompra
            {
                Numero = numOc, ProveedorId = 1, CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m,
                FechaEmision = new DateOnly(2026, 11, 20), SucursalId = 1, Estado = EstadoOC.Emitida,
                Subtotal = cant * 10m, ImpuestoTotal = cant * 1.8m, ImporteTotal = cant * 11.8m, Habilitado = true, CreadoPorUsuarioId = UserGlobalPruebas
            };
            var ocd = new OrdenCompraDetalle
            {
                OrdenCompra = oc, NumeroLinea = 1, ProductoId = 1, CantidadOrdenada = cant, CantidadRecibida = 0m,
                PrecioUnitario = 10m, PorcentajeImpuesto = 18m, Subtotal = cant * 10m, ImporteImpuesto = cant * 1.8m, ImporteTotal = cant * 11.8m, Estado = "PENDIENTE"
            };
            oc.Detalles.Add(ocd);

            var rec = new Recepcion
            {
                Numero = numRec, OrdenCompra = oc, ProveedorId = 1, SucursalId = 1, FechaLlegada = ahora,
                SerieGuia = "T001", NumeroGuia = numRec, EstadoGuia = EstadoGuia.Valida, Estado = EstadoRecepcion.EnProceso, Habilitado = true, CreadoPorUsuarioId = UserGlobalPruebas
            };
            var rd = new RecepcionDetalle
            {
                Recepcion = rec, OrdenCompraDetalle = ocd, NumeroLinea = 1, ProductoId = 1,
                CantidadOC = cant, CantidadGuia = cant, CantidadContada = cant, EstadoConteo = EstadoConteo.Conforme,
                CantidadAceptada = cant, CantidadRechazada = 0m, PrecioUnitarioOC = 10m, Habilitado = true
            };
            rd.Inspecciones.Add(new InspeccionLote
            {
                RecepcionDetalle = rd, CodigoLote = "LOT-" + numRec, FechaVencimiento = new DateOnly(2027, 11, 20),
                CantidadLote = cant, CantidadDanada = 0m, Resultado = ResultadoLote.Aprobado, Habilitado = true
            });
            rec.Detalles.Add(rd);
            rec.Bitacora.Add(new BitacoraRecepcion
            {
                Recepcion = rec, ActividadCodigo = "PO.02.05.01", FechaRegistro = ahora, Resultado = ResultadoActividad.Completada, Detalle = "OK"
            });

            Db.OrdenCompra.Add(oc);
            Db.Recepcion.Add(rec);
            await Db.SaveChangesAsync();
            return (rec.Id, oc.Id);
        }

        public static async Task<DualCanalFixture> CrearAsync(long tamanoMaximoXmlBytes = 5 * 1024 * 1024)
        {
            var conn = new SqliteConnection("Data Source=:memory:");
            await conn.OpenAsync();
            await using (var fkCmd = conn.CreateCommand())
            {
                fkCmd.CommandText = "PRAGMA foreign_keys = OFF;";
                await fkCmd.ExecuteNonQueryAsync();
            }

            var db = new SqliteDualDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conn).Options);
            var bloques = db.Database.GenerateCreateScript().Replace("\r\n", "\n").Split(";\n\n", StringSplitOptions.RemoveEmptyEntries);
            foreach (var bloque in bloques)
            {
                var trimmed = bloque.TrimStart();
                if (trimmed.StartsWith("CREATE TABLE ", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("CREATE UNIQUE INDEX ", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("CREATE INDEX ", StringComparison.OrdinalIgnoreCase))
                {
                    var ddl = Regex.Replace(bloque, @",\s*CONSTRAINT ""CK_[^""]+"" CHECK \([^\n]*(?:CONVERT|ISNULL|DATEDIFF|GETDATE|LEN\(|YEAR\(|MONTH\(|TRY_CONVERT)[^\n]*", string.Empty, RegexOptions.IgnoreCase)
                        .Replace("nvarchar(max)", "TEXT", StringComparison.OrdinalIgnoreCase)
                        .Replace("varbinary(max)", "BLOB", StringComparison.OrdinalIgnoreCase)
                        .Replace("\"RowVersion\" BLOB NOT NULL", "\"RowVersion\" BLOB NOT NULL DEFAULT (X'0100000000000001')", StringComparison.OrdinalIgnoreCase);
                    await using var cmd = conn.CreateCommand();
                    cmd.CommandText = ddl + ";";
                    await cmd.ExecuteNonQueryAsync();
                }
            }

            var fx = new DualCanalFixture(db, conn, tamanoMaximoXmlBytes);
            await fx.SembrarAsync();
            return fx;
        }

        private async Task SembrarAsync()
        {
            var ahora = DateTime.UtcNow;
            byte[] rv = [1, 0, 0, 0, 0, 0, 0, 1];

            Db.Usuario.AddRange(
                new Usuario { UsuarioId = UserCxpSuc1, Nombre = "Analista", Apellidos = "S1", Correo = "cxp@test.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
                new Usuario { UsuarioId = UserOtroSuc1, Nombre = "Otro", Apellidos = "S1", Correo = "otro@test.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora },
                new Usuario { UsuarioId = UserGlobalPruebas, Nombre = "Pruebas", Apellidos = "Global", Correo = "pr@test.pe", PasswordHash = "H", EstadoCodigo = "ACTIVO", Habilitado = true, FechaCreacion = ahora });

            Db.Sucursal.AddRange(
                new Sucursal { Id = 1, Codigo = "SUC-1", Nombre = "Sucursal 1", TipoSucursal = "TIENDA", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
                new Sucursal { Id = 2, Codigo = "SUC-2", Nombre = "Sucursal 2", TipoSucursal = "CEDI", Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

            Db.UsuarioSucursal.AddRange(
                new UsuarioSucursal { UsuarioId = UserCxpSuc1, SucursalId = 1, EsPrincipal = true, PuedeConsultar = true, PuedeOperar = true, FechaInicio = ahora.AddDays(-5), Habilitado = true },
                new UsuarioSucursal { UsuarioId = UserOtroSuc1, SucursalId = 1, EsPrincipal = true, PuedeConsultar = true, PuedeOperar = true, FechaInicio = ahora.AddDays(-5), Habilitado = true });

            Db.Almacen.AddRange(
                new Almacen { Id = 101, Codigo = "ALM-1", Nombre = "Almacen 1", TipoAlmacen = "TIENDA", Direccion = "Dir 1", Ubigeo = "150101", SucursalId = 1, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv },
                new Almacen { Id = 102, Codigo = "ALM-2", Nombre = "Almacen 2", TipoAlmacen = "CEDI", Direccion = "Dir 2", Ubigeo = "150101", SucursalId = 2, Activo = true, Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

            Db.ActividadRecepcion.Add(new ActividadRecepcion
            {
                Codigo = "PO.02.05.01", Nombre = "Discrepancias", SubprocesoCodigo = "PO.02.05", SubprocesoNombre = "Cierre", Modalidad = ModalidadActividad.Manual, Orden = 1
            });

            Db.Moneda.AddRange(
                new Moneda { MonedaCodigo = "PEN", Nombre = "Sol", Simbolo = "S/", EsMonedaBase = true, Habilitada = true },
                new Moneda { MonedaCodigo = "USD", Nombre = "Dólar", Simbolo = "$", EsMonedaBase = false, Habilitada = true });
            Db.TipoCambio.Add(new TipoCambio { Fecha = new DateOnly(2026, 11, 20), MonedaOrigenCodigo = "USD", MonedaDestinoCodigo = "PEN", TasaCompra = 3.70m, TasaVenta = 3.75m, Fuente = "SBS" });

            Db.UnidadMedida.Add(new UnidadMedida { Id = 1, CodigoSunat = "NIU", Nombre = "Unidad", Abreviatura = "UND", Activo = true, Habilitado = true });
            Db.CategoriaProducto.Add(new CategoriaProducto { Id = 1, Codigo = "CAT1", Nombre = "Cat 1", CondicionAlmacenamientoDefault = "SECO", Activo = true, Habilitado = true });
            Db.Producto.Add(new Producto { Id = 1, SKU = "SKU-001", Nombre = "Producto 1", CategoriaProductoId = 1, UnidadMedidaId = 1, TipoCatalogo = "MATERIAL", Activo = true, Habilitado = true });
            Db.CondicionPago.Add(new CondicionPago { CondicionPagoId = 1, Codigo = "CONT", Nombre = "Contado", DiasCredito = 0, EsContado = true, CantidadCuotas = 1, Habilitado = true });
            Db.TipoComprobante.Add(new TipoComprobante { TipoComprobanteCodigo = "FACTURA", Nombre = "Factura", CodigoSunat = "01", IncrementaDeuda = true, Habilitado = true });
            Db.Proveedor.Add(new Proveedor { ProveedorId = 1, Ruc = "20111222331", RazonSocial = "Prov 1", MonedaCodigo = "PEN", Habilitado = true, FechaCreacion = ahora, RowVersion = rv });

            // Caso Sucursal 1 PEN (OC1 + REC1 = 10u * 10)
            var (oc1, rec1) = CrearCasoOcRecepcion("OC-2026-1001", "REC-2026-1001", 1, "PEN", 1m, 10m, 10m, 10m);
            // Caso Sucursal 2 PEN
            var (oc2, rec2) = CrearCasoOcRecepcion("OC-2026-2001", "REC-2026-2001", 2, "PEN", 1m, 10m, 10m, 10m);
            // Caso Sucursal 1 USD
            var (ocUsd, recUsd) = CrearCasoOcRecepcion("OC-2026-USD1", "REC-2026-USD1", 1, "USD", 3.75m, 10m, 10m, 10m);

            // Caso 1 factura vinculada a 2 recepciones parciales de la misma OC (6u + 4u)
            var ocMulti = new OrdenCompra
            {
                Numero = "OC-2026-MULTI", ProveedorId = 1, CondicionPagoId = 1, MonedaCodigo = "PEN", TipoCambio = 1m,
                FechaEmision = new DateOnly(2026, 11, 20), SucursalId = 1, Estado = EstadoOC.Recibida,
                Subtotal = 100m, ImpuestoTotal = 18m, ImporteTotal = 118m, Habilitado = true
            };
            var ocdMulti = new OrdenCompraDetalle
            {
                OrdenCompra = ocMulti, NumeroLinea = 1, ProductoId = 1, CantidadOrdenada = 10m, CantidadRecibida = 10m,
                PrecioUnitario = 10m, PorcentajeImpuesto = 18m, Subtotal = 100m, ImporteImpuesto = 18m, ImporteTotal = 118m, Estado = "RECIBIDA"
            };
            ocMulti.Detalles.Add(ocdMulti);

            var recM1 = new Recepcion { Numero = "REC-2026-M1", OrdenCompra = ocMulti, ProveedorId = 1, SucursalId = 1, Estado = EstadoRecepcion.Conforme, EstadoGuia = EstadoGuia.Valida, SerieGuia = "T001", NumeroGuia = "M1", FechaLlegada = ahora, FechaCierre = ahora, Habilitado = true };
            recM1.Detalles.Add(new RecepcionDetalle { Recepcion = recM1, OrdenCompraDetalle = ocdMulti, NumeroLinea = 1, ProductoId = 1, CantidadOC = 10m, CantidadGuia = 6m, CantidadContada = 6m, CantidadAceptada = 6m, CantidadRechazada = 0m, PrecioUnitarioOC = 10m, EstadoConteo = EstadoConteo.Conforme, Habilitado = true });

            var recM2 = new Recepcion { Numero = "REC-2026-M2", OrdenCompra = ocMulti, ProveedorId = 1, SucursalId = 1, Estado = EstadoRecepcion.Conforme, EstadoGuia = EstadoGuia.Valida, SerieGuia = "T001", NumeroGuia = "M2", FechaLlegada = ahora, FechaCierre = ahora, Habilitado = true };
            recM2.Detalles.Add(new RecepcionDetalle { Recepcion = recM2, OrdenCompraDetalle = ocdMulti, NumeroLinea = 1, ProductoId = 1, CantidadOC = 4m, CantidadGuia = 4m, CantidadContada = 4m, CantidadAceptada = 4m, CantidadRechazada = 0m, PrecioUnitarioOC = 10m, EstadoConteo = EstadoConteo.Conforme, Habilitado = true });

            Db.OrdenCompra.AddRange(oc1, oc2, ocUsd, ocMulti);
            Db.Recepcion.AddRange(rec1, rec2, recUsd, recM1, recM2);
            await Db.SaveChangesAsync();

            Oc1Id = oc1.Id; Rec1Id = rec1.Id;
            Oc2Id = oc2.Id; Rec2Id = rec2.Id;
            OcUsdId = ocUsd.Id; RecUsdId = recUsd.Id;
            OcMultiId = ocMulti.Id; RecMulti1Id = recM1.Id; RecMulti2Id = recM2.Id;
        }

        private static (OrdenCompra, Recepcion) CrearCasoOcRecepcion(string numOc, string numRec, int sucursalId, string moneda, decimal tc, decimal cantOc, decimal cantRec, decimal precio)
        {
            var ahora = DateTime.UtcNow;
            var sub = cantOc * precio;
            var imp = Math.Round(sub * 0.18m, 2);
            var oc = new OrdenCompra
            {
                Numero = numOc, ProveedorId = 1, CondicionPagoId = 1, MonedaCodigo = moneda, TipoCambio = tc,
                FechaEmision = new DateOnly(2026, 11, 20), SucursalId = sucursalId, Estado = EstadoOC.Recibida,
                Subtotal = sub, ImpuestoTotal = imp, ImporteTotal = sub + imp, Habilitado = true
            };
            var ocd = new OrdenCompraDetalle
            {
                OrdenCompra = oc, NumeroLinea = 1, ProductoId = 1, CantidadOrdenada = cantOc, CantidadRecibida = cantRec,
                PrecioUnitario = precio, PorcentajeImpuesto = 18m, Subtotal = sub, ImporteImpuesto = imp, ImporteTotal = sub + imp, Estado = "RECIBIDA"
            };
            oc.Detalles.Add(ocd);

            var rec = new Recepcion
            {
                Numero = numRec, OrdenCompra = oc, ProveedorId = 1, SucursalId = sucursalId, Estado = EstadoRecepcion.Conforme,
                EstadoGuia = EstadoGuia.Valida, SerieGuia = "T001", NumeroGuia = numRec, FechaLlegada = ahora, FechaCierre = ahora, Habilitado = true
            };
            rec.Detalles.Add(new RecepcionDetalle
            {
                Recepcion = rec, OrdenCompraDetalle = ocd, NumeroLinea = 1, ProductoId = 1,
                CantidadOC = cantOc, CantidadGuia = cantRec, CantidadContada = cantRec, CantidadAceptada = cantRec,
                CantidadRechazada = 0m, PrecioUnitarioOC = precio, EstadoConteo = EstadoConteo.Conforme, Habilitado = true
            });
            return (oc, rec);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await _conn.DisposeAsync();
        }
    }

    file sealed class SqliteDualDbContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var prop in entityType.ClrType.GetProperties().Where(p => p.PropertyType == typeof(DateTimeOffset) || p.PropertyType == typeof(DateTimeOffset?)))
                    modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion(new DateTimeOffsetToBinaryConverter());

                foreach (var prop in entityType.ClrType.GetProperties().Where(p => p.PropertyType == typeof(decimal) || p.PropertyType == typeof(decimal?)))
                    modelBuilder.Entity(entityType.Name).Property(prop.Name).HasConversion<double>();
            }
        }
    }

    file sealed class DualHostEnv : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "ERP_ONEMASS_BACKEND";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = default!;
    }
