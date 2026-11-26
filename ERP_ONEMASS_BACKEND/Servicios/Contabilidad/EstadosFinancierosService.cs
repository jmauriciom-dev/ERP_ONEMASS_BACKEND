using System.Globalization;
using System.Text;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Data.AccesoDatos.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.DTOs.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;
using ERP_ONEMASS_BACKEND.Models.Enums;
using ERP_ONEMASS_BACKEND.Servicios.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public sealed class EstadosFinancierosService
{
    private static readonly UTF8Encoding Utf8ConBom = new(encoderShouldEmitUTF8Identifier: true);

    private readonly ApplicationDbContext _context;
    private readonly ISucursalScopeService _sucursalScope;
    private readonly DALibrosContables _daLibros;

    public EstadosFinancierosService(
        ApplicationDbContext context,
        ISucursalScopeService sucursalScope,
        DALibrosContables daLibros)
    {
        _context = context;
        _sucursalScope = sucursalScope;
        _daLibros = daLibros;
    }

    // =========================================================
    // 1. ESTADO DE SITUACIÓN FINANCIERA (SOLO CONTABILIZADOS)
    // =========================================================

    public async Task<EstadoSituacionFinancieraDto> ConsultarEstadoSituacionFinancieraAsync(
        EstadoSituacionFinancieraFiltroDto filtro,
        CancellationToken cancellationToken = default)
    {
        if (filtro.Ejercicio.HasValue && filtro.Ejercicio.Value is < 2000 or > 2100)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El ejercicio debe estar entre 2000 y 2100.");

        DateOnly? fechaLimite = filtro.FechaCorte;
        if (!fechaLimite.HasValue && filtro.Ejercicio.HasValue)
            fechaLimite = new DateOnly(filtro.Ejercicio.Value, 12, 31);

        var query = await ConstruirConsultaBaseDetallesAsync(
            fechaDesde: null,
            fechaHasta: fechaLimite,
            sucursalId: filtro.SucursalId,
            centroCostoId: null,
            monedaCodigo: filtro.MonedaCodigo,
            excluirCierreEjercicio: false,
            cancellationToken: cancellationToken);

        var totalesPorCuenta = await query
            .GroupBy(d => d.CuentaContableId)
            .Select(g => new
            {
                CuentaContableId = g.Key,
                Debe = g.Sum(x => x.Debe),
                Haber = g.Sum(x => x.Haber)
            })
            .ToListAsync(cancellationToken);

        var fechaCorteEfectiva = fechaLimite ?? (await query
            .Select(d => (DateOnly?)d.AsientoContable.FechaContable)
            .MaxAsync(cancellationToken)) ?? DateOnly.FromDateTime(DateTime.UtcNow);

        var cuentaIds = totalesPorCuenta.Select(x => x.CuentaContableId).Distinct().ToList();
        var cuentas = cuentaIds.Count == 0
            ? new Dictionary<int, CuentaContable>()
            : await _context.CuentaContable.AsNoTracking()
                .Where(c => cuentaIds.Contains(c.CuentaContableId))
                .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

        var activoCorriente = new List<LineaEstadoFinancieroDto>();
        var activoNoCorriente = new List<LineaEstadoFinancieroDto>();
        var pasivoCorriente = new List<LineaEstadoFinancieroDto>();
        var pasivoNoCorriente = new List<LineaEstadoFinancieroDto>();
        var patrimonio = new List<LineaEstadoFinancieroDto>();
        decimal resultadoEjercicio = 0m;

        foreach (var item in totalesPorCuenta)
        {
            if (!cuentas.TryGetValue(item.CuentaContableId, out var cta))
                continue;

            var (categoria, subgrupo) = ClasificadorPcgeEstadosFinancieros.ClasificarSituacionFinanciera(cta, item.Debe, item.Haber);
            if (categoria == CategoriaSituacionFinanciera.OrdenExcluida)
                continue;

            decimal saldoDeudor = decimal.Round(item.Debe - item.Haber, 2);
            decimal saldoAcreedor = decimal.Round(item.Haber - item.Debe, 2);

            switch (categoria)
            {
                case CategoriaSituacionFinanciera.ActivoCorriente when saldoDeudor != 0m:
                    activoCorriente.Add(new LineaEstadoFinancieroDto(cta.CuentaContableId, cta.Codigo, cta.Nombre, subgrupo, saldoDeudor));
                    break;
                case CategoriaSituacionFinanciera.ActivoNoCorriente when saldoDeudor != 0m:
                    activoNoCorriente.Add(new LineaEstadoFinancieroDto(cta.CuentaContableId, cta.Codigo, cta.Nombre, subgrupo, saldoDeudor));
                    break;
                case CategoriaSituacionFinanciera.PasivoCorriente when saldoAcreedor != 0m:
                    pasivoCorriente.Add(new LineaEstadoFinancieroDto(cta.CuentaContableId, cta.Codigo, cta.Nombre, subgrupo, saldoAcreedor));
                    break;
                case CategoriaSituacionFinanciera.PasivoNoCorriente when saldoAcreedor != 0m:
                    pasivoNoCorriente.Add(new LineaEstadoFinancieroDto(cta.CuentaContableId, cta.Codigo, cta.Nombre, subgrupo, saldoAcreedor));
                    break;
                case CategoriaSituacionFinanciera.Patrimonio when saldoAcreedor != 0m:
                    patrimonio.Add(new LineaEstadoFinancieroDto(cta.CuentaContableId, cta.Codigo, cta.Nombre, subgrupo, saldoAcreedor));
                    break;
                case CategoriaSituacionFinanciera.ResultadoEjercicio:
                    resultadoEjercicio += saldoAcreedor;
                    break;
            }
        }

        resultadoEjercicio = decimal.Round(resultadoEjercicio, 2);
        var secActCorr = CrearSeccion("ACTIVO_CORRIENTE", "Activo Corriente", activoCorriente);
        var secActNoCorr = CrearSeccion("ACTIVO_NO_CORRIENTE", "Activo No Corriente", activoNoCorriente);
        var secPasCorr = CrearSeccion("PASIVO_CORRIENTE", "Pasivo Corriente", pasivoCorriente);
        var secPasNoCorr = CrearSeccion("PASIVO_NO_CORRIENTE", "Pasivo No Corriente", pasivoNoCorriente);
        var secPatrimonio = CrearSeccion("PATRIMONIO", "Patrimonio", patrimonio);

        var totalActivo = decimal.Round(secActCorr.Subtotal + secActNoCorr.Subtotal, 2);
        var totalPasivo = decimal.Round(secPasCorr.Subtotal + secPasNoCorr.Subtotal, 2);
        var totalPatrimonio = decimal.Round(secPatrimonio.Subtotal + resultadoEjercicio, 2);
        var totalPasivoYPatrimonio = decimal.Round(totalPasivo + totalPatrimonio, 2);
        var diferencia = decimal.Round(totalActivo - totalPasivoYPatrimonio, 2);

        return new EstadoSituacionFinancieraDto(
            FechaCorte: fechaCorteEfectiva,
            Ejercicio: filtro.Ejercicio,
            SucursalId: filtro.SucursalId,
            MonedaCodigo: NormalizarMoneda(filtro.MonedaCodigo),
            ActivoCorriente: secActCorr,
            ActivoNoCorriente: secActNoCorr,
            PasivoCorriente: secPasCorr,
            PasivoNoCorriente: secPasNoCorr,
            Patrimonio: secPatrimonio,
            ResultadoEjercicio: resultadoEjercicio,
            TotalActivo: totalActivo,
            TotalPasivo: totalPasivo,
            TotalPatrimonio: totalPatrimonio,
            TotalPasivoYPatrimonio: totalPasivoYPatrimonio,
            Diferencia: diferencia,
            Cuadra: diferencia == 0m);
    }

    public async Task<byte[]> ExportarEstadoSituacionFinancieraCsvAsync(
        EstadoSituacionFinancieraFiltroDto filtro,
        string usuarioExportador,
        CancellationToken cancellationToken = default)
    {
        var esf = await ConsultarEstadoSituacionFinancieraAsync(filtro, cancellationToken);
        var sb = new StringBuilder();

        EscribirEncabezadoCsv(
            sb,
            "ESTADO DE SITUACIÓN FINANCIERA",
            $"FechaCorte={esf.FechaCorte:yyyy-MM-dd}; Ejercicio={(esf.Ejercicio?.ToString(CultureInfo.InvariantCulture) ?? "TODOS")}; SucursalId={(esf.SucursalId?.ToString(CultureInfo.InvariantCulture) ?? "TODAS")}",
            esf.MonedaCodigo,
            usuarioExportador);

        sb.AppendLine("Seccion;Subgrupo;Codigo;Nombre;Importe");
        foreach (var seccion in new[] { esf.ActivoCorriente, esf.ActivoNoCorriente, esf.PasivoCorriente, esf.PasivoNoCorriente, esf.Patrimonio })
        {
            foreach (var l in seccion.Lineas)
            {
                sb.AppendLine(string.Join(";",
                    FormatearCsv(seccion.Nombre),
                    FormatearCsv(l.Subgrupo),
                    FormatearCsv(l.Codigo),
                    FormatearCsv(l.Nombre),
                    FormatearDecimal(l.Importe)));
            }
            sb.AppendLine(string.Join(";",
                FormatearCsv($"SUBTOTAL {seccion.Nombre.ToUpperInvariant()}"),
                "", "", "",
                FormatearDecimal(seccion.Subtotal)));
        }

        sb.AppendLine(string.Join(";", FormatearCsv("Patrimonio"), FormatearCsv("Resultado"), "RES", FormatearCsv("Resultado del ejercicio"), FormatearDecimal(esf.ResultadoEjercicio)));
        sb.AppendLine(string.Join(";", "TOTAL ACTIVO", "", "", "", FormatearDecimal(esf.TotalActivo)));
        sb.AppendLine(string.Join(";", "TOTAL PASIVO", "", "", "", FormatearDecimal(esf.TotalPasivo)));
        sb.AppendLine(string.Join(";", "TOTAL PATRIMONIO", "", "", "", FormatearDecimal(esf.TotalPatrimonio)));
        sb.AppendLine(string.Join(";", "TOTAL PASIVO Y PATRIMONIO", "", "", "", FormatearDecimal(esf.TotalPasivoYPatrimonio)));
        sb.AppendLine(string.Join(";", "DIFERENCIA", "", "", FormatearCsv(esf.Cuadra ? "CUADRA" : "DESCUADRE"), FormatearDecimal(esf.Diferencia)));

        return GenerarBytesUtf8ConBom(sb.ToString());
    }

    // =========================================================
    // 2. ESTADO DE RESULTADOS (SOLO CONTABILIZADOS)
    // =========================================================

    public async Task<EstadoResultadosDto> ConsultarEstadoResultadosAsync(
        EstadoResultadosFiltroDto filtro,
        CancellationToken cancellationToken = default)
    {
        var (desde, hasta, _) = ResolverRangoFechas(filtro.Ejercicio, filtro.Periodo, filtro.FechaDesde, filtro.FechaHasta);

        var query = await ConstruirConsultaBaseDetallesAsync(
            fechaDesde: desde,
            fechaHasta: hasta,
            sucursalId: filtro.SucursalId,
            centroCostoId: filtro.CentroCostoId,
            monedaCodigo: filtro.MonedaCodigo,
            excluirCierreEjercicio: true,
            cancellationToken: cancellationToken);

        var totalesPorCuenta = await query
            .GroupBy(d => d.CuentaContableId)
            .Select(g => new
            {
                CuentaContableId = g.Key,
                Debe = g.Sum(x => x.Debe),
                Haber = g.Sum(x => x.Haber)
            })
            .ToListAsync(cancellationToken);

        var cuentaIds = totalesPorCuenta.Select(x => x.CuentaContableId).Distinct().ToList();
        var cuentas = cuentaIds.Count == 0
            ? new Dictionary<int, CuentaContable>()
            : await _context.CuentaContable.AsNoTracking()
                .Where(c => cuentaIds.Contains(c.CuentaContableId))
                .ToDictionaryAsync(c => c.CuentaContableId, cancellationToken);

        var buckets = Enum.GetValues<CategoriaEstadoResultados>()
            .Where(c => c != CategoriaEstadoResultados.NoAplica)
            .ToDictionary(c => c, _ => new List<LineaEstadoFinancieroDto>());

        foreach (var item in totalesPorCuenta)
        {
            if (!cuentas.TryGetValue(item.CuentaContableId, out var cta))
                continue;

            var (categoria, subgrupo) = ClasificadorPcgeEstadosFinancieros.ClasificarEstadoResultados(cta);
            if (categoria == CategoriaEstadoResultados.NoAplica)
                continue;

            bool esIngreso = categoria is CategoriaEstadoResultados.IngresosOperacionales
                or CategoriaEstadoResultados.OtrosIngresosOperativos
                or CategoriaEstadoResultados.IngresosFinancieros;

            decimal importe = esIngreso
                ? decimal.Round(item.Haber - item.Debe, 2)
                : decimal.Round(item.Debe - item.Haber, 2);

            if (importe != 0m)
            {
                buckets[categoria].Add(new LineaEstadoFinancieroDto(cta.CuentaContableId, cta.Codigo, cta.Nombre, subgrupo, importe));
            }
        }

        var secIngresosOp = CrearSeccion("INGRESOS_OPERACIONALES", "Ingresos Operacionales", buckets[CategoriaEstadoResultados.IngresosOperacionales]);
        var secCostoVentas = CrearSeccion("COSTO_VENTAS", "Costo de Ventas", buckets[CategoriaEstadoResultados.CostoVentas]);
        var secGastosVentas = CrearSeccion("GASTOS_VENTAS", "Gastos de Ventas", buckets[CategoriaEstadoResultados.GastosVentas]);
        var secGastosAdmin = CrearSeccion("GASTOS_ADMINISTRATIVOS", "Gastos Administrativos", buckets[CategoriaEstadoResultados.GastosAdministrativos]);
        var secOtrosIngOp = CrearSeccion("OTROS_INGRESOS_OPERATIVOS", "Otros Ingresos Operativos", buckets[CategoriaEstadoResultados.OtrosIngresosOperativos]);
        var secOtrosGasOp = CrearSeccion("OTROS_GASTOS_OPERATIVOS", "Otros Gastos Operativos", buckets[CategoriaEstadoResultados.OtrosGastosOperativos]);
        var secIngFin = CrearSeccion("INGRESOS_FINANCIEROS", "Ingresos Financieros", buckets[CategoriaEstadoResultados.IngresosFinancieros]);
        var secGasFin = CrearSeccion("GASTOS_FINANCIEROS", "Gastos Financieros", buckets[CategoriaEstadoResultados.GastosFinancieros]);
        var secImpuesto = CrearSeccion("IMPUESTO_RENTA", "Impuesto a la Renta", buckets[CategoriaEstadoResultados.ImpuestoRenta]);

        var ingresosOperacionales = secIngresosOp.Subtotal;
        var costoVentas = secCostoVentas.Subtotal;
        var utilidadBruta = decimal.Round(ingresosOperacionales - costoVentas, 2);
        var gastosVentas = secGastosVentas.Subtotal;
        var gastosAdmin = secGastosAdmin.Subtotal;
        var otrosIngOp = secOtrosIngOp.Subtotal;
        var otrosGasOp = secOtrosGasOp.Subtotal;
        var ingFin = secIngFin.Subtotal;
        var gasFin = secGasFin.Subtotal;
        var otrosIngresos = decimal.Round(otrosIngOp + ingFin, 2);
        var otrosGastos = decimal.Round(otrosGasOp + gasFin, 2);
        var resultadoOperativo = decimal.Round(utilidadBruta - gastosVentas - gastosAdmin + otrosIngOp - otrosGasOp, 2);
        var resultadoAntesImpuestos = decimal.Round(resultadoOperativo + ingFin - gasFin, 2);
        var impuestoRenta = secImpuesto.Subtotal;
        var resultadoNeto = decimal.Round(resultadoAntesImpuestos - impuestoRenta, 2);

        return new EstadoResultadosDto(
            Ejercicio: filtro.Ejercicio,
            Periodo: filtro.Periodo?.Trim(),
            FechaDesde: desde,
            FechaHasta: hasta,
            SucursalId: filtro.SucursalId,
            CentroCostoId: filtro.CentroCostoId,
            MonedaCodigo: NormalizarMoneda(filtro.MonedaCodigo),
            IngresosOperacionales: ingresosOperacionales,
            CostoVentas: costoVentas,
            UtilidadBruta: utilidadBruta,
            GastosVentas: gastosVentas,
            GastosAdministrativos: gastosAdmin,
            OtrosIngresosOperativos: otrosIngOp,
            OtrosGastosOperativos: otrosGasOp,
            OtrosIngresos: otrosIngresos,
            OtrosGastos: otrosGastos,
            IngresosFinancieros: ingFin,
            GastosFinancieros: gasFin,
            ResultadoOperativo: resultadoOperativo,
            ResultadoAntesImpuestos: resultadoAntesImpuestos,
            ImpuestoRenta: impuestoRenta,
            ResultadoNeto: resultadoNeto,
            Secciones:
            [
                secIngresosOp, secCostoVentas, secGastosVentas, secGastosAdmin,
                secOtrosIngOp, secOtrosGasOp, secIngFin, secGasFin, secImpuesto
            ]);
    }

    public async Task<byte[]> ExportarEstadoResultadosCsvAsync(
        EstadoResultadosFiltroDto filtro,
        string usuarioExportador,
        CancellationToken cancellationToken = default)
    {
        var er = await ConsultarEstadoResultadosAsync(filtro, cancellationToken);
        var sb = new StringBuilder();

        EscribirEncabezadoCsv(
            sb,
            "ESTADO DE RESULTADOS",
            $"Ejercicio={(er.Ejercicio?.ToString(CultureInfo.InvariantCulture) ?? "TODOS")}; Periodo={(er.Periodo ?? "TODOS")}; FechaDesde={(er.FechaDesde?.ToString("yyyy-MM-dd") ?? "-")}; FechaHasta={(er.FechaHasta?.ToString("yyyy-MM-dd") ?? "-")}; SucursalId={(er.SucursalId?.ToString(CultureInfo.InvariantCulture) ?? "TODAS")}; CentroCostoId={(er.CentroCostoId?.ToString(CultureInfo.InvariantCulture) ?? "TODOS")}",
            er.MonedaCodigo,
            usuarioExportador);

        sb.AppendLine("Seccion;Codigo;Nombre;Importe");
        foreach (var seccion in er.Secciones)
        {
            foreach (var l in seccion.Lineas)
            {
                sb.AppendLine(string.Join(";",
                    FormatearCsv(seccion.Nombre),
                    FormatearCsv(l.Codigo),
                    FormatearCsv(l.Nombre),
                    FormatearDecimal(l.Importe)));
            }
            sb.AppendLine(string.Join(";", FormatearCsv($"SUBTOTAL {seccion.Nombre.ToUpperInvariant()}"), "", "", FormatearDecimal(seccion.Subtotal)));
        }

        sb.AppendLine(string.Join(";", "INGRESOS OPERACIONALES", "", "", FormatearDecimal(er.IngresosOperacionales)));
        sb.AppendLine(string.Join(";", "COSTO DE VENTAS", "", "", FormatearDecimal(er.CostoVentas)));
        sb.AppendLine(string.Join(";", "UTILIDAD BRUTA", "", "", FormatearDecimal(er.UtilidadBruta)));
        sb.AppendLine(string.Join(";", "GASTOS DE VENTAS", "", "", FormatearDecimal(er.GastosVentas)));
        sb.AppendLine(string.Join(";", "GASTOS ADMINISTRATIVOS", "", "", FormatearDecimal(er.GastosAdministrativos)));
        sb.AppendLine(string.Join(";", "OTROS INGRESOS", "", "", FormatearDecimal(er.OtrosIngresos)));
        sb.AppendLine(string.Join(";", "OTROS GASTOS", "", "", FormatearDecimal(er.OtrosGastos)));
        sb.AppendLine(string.Join(";", "RESULTADO OPERATIVO", "", "", FormatearDecimal(er.ResultadoOperativo)));
        sb.AppendLine(string.Join(";", "RESULTADO ANTES DE IMPUESTOS", "", "", FormatearDecimal(er.ResultadoAntesImpuestos)));
        sb.AppendLine(string.Join(";", "IMPUESTO A LA RENTA", "", "", FormatearDecimal(er.ImpuestoRenta)));
        sb.AppendLine(string.Join(";", "RESULTADO NETO", "", "", FormatearDecimal(er.ResultadoNeto)));

        return GenerarBytesUtf8ConBom(sb.ToString());
    }

    // =========================================================
    // 3. FLUJO DE EFECTIVO — MÉTODO DIRECTO (ANTI-DUPLICADOS + CONCILIADO CON MAYOR)
    // =========================================================

    public async Task<FlujoEfectivoDto> ConsultarFlujoEfectivoAsync(
        FlujoEfectivoFiltroDto filtro,
        CancellationToken cancellationToken = default)
    {
        var (desde, hasta, mesNum) = ResolverRangoFechas(filtro.Ejercicio, filtro.Periodo, filtro.FechaDesde, filtro.FechaHasta);

        var cuentasEfectivo = await _context.CuentaContable.AsNoTracking()
            .Where(c => c.Habilitado && c.PermiteMovimiento && c.Codigo.StartsWith("10"))
            .OrderBy(c => c.Codigo)
            .ToListAsync(cancellationToken);

        cuentasEfectivo = cuentasEfectivo
            .Where(ClasificadorPcgeEstadosFinancieros.EsCuentaEfectivo)
            .ToList();

        var idsEfectivo = cuentasEfectivo.Select(c => c.CuentaContableId).ToHashSet();
        var codigosEfectivo = cuentasEfectivo.Select(c => c.Codigo).ToList();

        // Saldo inicial de efectivo (asientos contabilizados estrictamente anteriores a fechaDesde)
        decimal saldoInicial = 0m;
        if (desde.HasValue && idsEfectivo.Count > 0)
        {
            var queryIni = await ConstruirConsultaBaseDetallesAsync(
                fechaDesde: null,
                fechaHasta: desde.Value.AddDays(-1),
                sucursalId: filtro.SucursalId,
                centroCostoId: null,
                monedaCodigo: filtro.MonedaCodigo,
                excluirCierreEjercicio: false,
                cancellationToken: cancellationToken);

            var movIni = await queryIni
                .Where(d => idsEfectivo.Contains(d.CuentaContableId))
                .Select(d => new { d.Debe, d.Haber })
                .ToListAsync(cancellationToken);

            saldoInicial = decimal.Round(movIni.Sum(x => x.Debe - x.Haber), 2);
        }

        // Fuente única: AsientoContableDetalle contabilizado en el rango (nunca se mezcla con MovimientoCaja/Bancario para evitar duplicados)
        var queryPeriodo = await ConstruirConsultaBaseDetallesAsync(
            fechaDesde: desde,
            fechaHasta: hasta,
            sucursalId: filtro.SucursalId,
            centroCostoId: null,
            monedaCodigo: filtro.MonedaCodigo,
            excluirCierreEjercicio: false,
            cancellationToken: cancellationToken);

        var detallesPeriodo = await queryPeriodo
            .Include(d => d.AsientoContable)
            .Include(d => d.CuentaContable)
            .OrderBy(d => d.AsientoContable.FechaContable)
            .ThenBy(d => d.AsientoContableId)
            .ThenBy(d => d.AsientoContableDetalleId)
            .ToListAsync(cancellationToken);

        var operItems = new List<FlujoEfectivoItemDto>();
        var invItems = new List<FlujoEfectivoItemDto>();
        var finItems = new List<FlujoEfectivoItemDto>();
        int movimientosInternosExcluidos = 0;

        foreach (var grupoAsiento in detallesPeriodo.GroupBy(d => d.AsientoContableId))
        {
            var lineasEfectivo = grupoAsiento.Where(d => idsEfectivo.Contains(d.CuentaContableId)).ToList();
            if (lineasEfectivo.Count == 0)
                continue;

            var cabecera = lineasEfectivo[0].AsientoContable;
            var netoEfectivo = decimal.Round(lineasEfectivo.Sum(d => d.Debe - d.Haber), 2);

            // Movimientos internos entre cuentas 10* (neto de efectivo == 0) se excluyen de entradas/salidas
            if (netoEfectivo == 0m)
            {
                movimientosInternosExcluidos++;
                continue;
            }

            // Si un asiento no trae todas sus contrapartidas en el grupo (p.ej. filtro de sucursal parcial), cargar contrapartidas del asiento completo
            var contrapartidas = grupoAsiento
                .Where(d => !idsEfectivo.Contains(d.CuentaContableId))
                .Select(d => d.CuentaContable.Codigo)
                .Distinct()
                .ToList();

            if (contrapartidas.Count == 0)
            {
                contrapartidas = await _context.AsientoContableDetalle.AsNoTracking()
                    .Where(d => d.AsientoContableId == cabecera.AsientoContableId && !idsEfectivo.Contains(d.CuentaContableId))
                    .Select(d => d.CuentaContable.Codigo)
                    .Distinct()
                    .ToListAsync(cancellationToken);
            }

            var categoria = ClasificadorPcgeEstadosFinancieros.ClasificarActividadFlujoEfectivo(
                cabecera.TipoOperacionCodigo,
                contrapartidas);

            var entrada = netoEfectivo > 0m ? netoEfectivo : 0m;
            var salida = netoEfectivo < 0m ? Math.Abs(netoEfectivo) : 0m;
            var item = new FlujoEfectivoItemDto(
                AsientoContableId: cabecera.AsientoContableId,
                NumeroAsiento: cabecera.NumeroAsiento,
                FechaContable: cabecera.FechaContable,
                TipoOperacionCodigo: cabecera.TipoOperacionCodigo,
                Glosa: cabecera.Glosa,
                CuentaContrapartida: contrapartidas.Count == 0 ? "-" : string.Join(", ", contrapartidas),
                Entrada: entrada,
                Salida: salida,
                Neto: netoEfectivo);

            switch (categoria)
            {
                case CategoriaFlujoEfectivo.Inversion:
                    invItems.Add(item);
                    break;
                case CategoriaFlujoEfectivo.Financiamiento:
                    finItems.Add(item);
                    break;
                default:
                    operItems.Add(item);
                    break;
            }
        }

        var secOper = CrearActividad("OPERACION", "Actividades de Operación", operItems);
        var secInv = CrearActividad("INVERSION", "Actividades de Inversión", invItems);
        var secFin = CrearActividad("FINANCIAMIENTO", "Actividades de Financiamiento", finItems);

        var totalEntradas = decimal.Round(secOper.TotalEntradas + secInv.TotalEntradas + secFin.TotalEntradas, 2);
        var totalSalidas = decimal.Round(secOper.TotalSalidas + secInv.TotalSalidas + secFin.TotalSalidas, 2);
        var flujoNeto = decimal.Round(totalEntradas - totalSalidas, 2);
        var saldoFinal = decimal.Round(saldoInicial + flujoNeto, 2);

        // Conciliación directa con Libro Mayor de efectivo (cuentas 10* habilitadas)
        var mayorEfectivo = await _daLibros.ConsultarLibroMayorAsync(new LibroMayorFiltroDto
        {
            CuentaCodigo = "10",
            Ejercicio = filtro.Ejercicio,
            Periodo = mesNum,
            FechaDesde = desde,
            FechaHasta = hasta,
            SucursalId = filtro.SucursalId,
            MonedaCodigo = filtro.MonedaCodigo
        }, cancellationToken);

        var cuentasMayorFiltradas = mayorEfectivo.Cuentas
            .Where(c => idsEfectivo.Contains(c.CuentaContableId))
            .Select(c => new FlujoEfectivoCuentaMayorDto(
                c.CuentaContableId,
                c.CodigoCuenta,
                c.NombreCuenta,
                c.SaldoInicial,
                c.MovimientoDebe,
                c.MovimientoHaber,
                c.SaldoFinal))
            .ToList();

        var saldoFinalMayor = decimal.Round(cuentasMayorFiltradas.Sum(c => c.SaldoFinal), 2);
        var diferenciaConciliacion = decimal.Round(saldoFinal - saldoFinalMayor, 2);

        return new FlujoEfectivoDto(
            Ejercicio: filtro.Ejercicio,
            Periodo: filtro.Periodo?.Trim(),
            FechaDesde: desde,
            FechaHasta: hasta,
            SucursalId: filtro.SucursalId,
            MonedaCodigo: NormalizarMoneda(filtro.MonedaCodigo),
            CuentasEfectivoIncluidas: codigosEfectivo,
            SaldoInicial: saldoInicial,
            TotalEntradas: totalEntradas,
            TotalSalidas: totalSalidas,
            FlujoNeto: flujoNeto,
            SaldoFinal: saldoFinal,
            SaldoFinalLibroMayor: saldoFinalMayor,
            DiferenciaConciliacion: diferenciaConciliacion,
            Conciliado: diferenciaConciliacion == 0m,
            MovimientosInternosExcluidos: movimientosInternosExcluidos,
            Operacion: secOper,
            Inversion: secInv,
            Financiamiento: secFin,
            DetalleLibroMayorEfectivo: cuentasMayorFiltradas);
    }

    public async Task<byte[]> ExportarFlujoEfectivoCsvAsync(
        FlujoEfectivoFiltroDto filtro,
        string usuarioExportador,
        CancellationToken cancellationToken = default)
    {
        var fe = await ConsultarFlujoEfectivoAsync(filtro, cancellationToken);
        var sb = new StringBuilder();

        EscribirEncabezadoCsv(
            sb,
            "ESTADO DE FLUJO DE EFECTIVO - MÉTODO DIRECTO",
            $"Ejercicio={(fe.Ejercicio?.ToString(CultureInfo.InvariantCulture) ?? "TODOS")}; Periodo={(fe.Periodo ?? "TODOS")}; FechaDesde={(fe.FechaDesde?.ToString("yyyy-MM-dd") ?? "-")}; FechaHasta={(fe.FechaHasta?.ToString("yyyy-MM-dd") ?? "-")}; SucursalId={(fe.SucursalId?.ToString(CultureInfo.InvariantCulture) ?? "TODAS")}; CuentasEfectivo={string.Join(",", fe.CuentasEfectivoIncluidas)}",
            fe.MonedaCodigo,
            usuarioExportador);

        sb.AppendLine("Actividad;Fecha;NumeroAsiento;TipoOperacion;Contrapartida;Glosa;Entrada;Salida;Neto");
        foreach (var act in new[] { fe.Operacion, fe.Inversion, fe.Financiamiento })
        {
            foreach (var m in act.Movimientos)
            {
                sb.AppendLine(string.Join(";",
                    FormatearCsv(act.Nombre),
                    m.FechaContable.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    FormatearCsv(m.NumeroAsiento),
                    FormatearCsv(m.TipoOperacionCodigo),
                    FormatearCsv(m.CuentaContrapartida),
                    FormatearCsv(m.Glosa),
                    FormatearDecimal(m.Entrada),
                    FormatearDecimal(m.Salida),
                    FormatearDecimal(m.Neto)));
            }
            sb.AppendLine(FilaResumenFlujo9(
                FormatearCsv($"SUBTOTAL {act.Nombre.ToUpperInvariant()}"),
                c6: FormatearDecimal(act.TotalEntradas),
                c7: FormatearDecimal(act.TotalSalidas),
                c8: FormatearDecimal(act.FlujoNeto)));
        }

        sb.AppendLine(FilaResumenFlujo9("SALDO INICIAL DE EFECTIVO", c8: FormatearDecimal(fe.SaldoInicial)));
        sb.AppendLine(FilaResumenFlujo9("TOTAL ENTRADAS DE EFECTIVO", c6: FormatearDecimal(fe.TotalEntradas)));
        sb.AppendLine(FilaResumenFlujo9("TOTAL SALIDAS DE EFECTIVO", c7: FormatearDecimal(fe.TotalSalidas)));
        sb.AppendLine(FilaResumenFlujo9("FLUJO NETO DE EFECTIVO", c8: FormatearDecimal(fe.FlujoNeto)));
        sb.AppendLine(FilaResumenFlujo9("SALDO FINAL DE EFECTIVO", c8: FormatearDecimal(fe.SaldoFinal)));
        sb.AppendLine(FilaResumenFlujo9("SALDO FINAL LIBRO MAYOR EFECTIVO", c8: FormatearDecimal(fe.SaldoFinalLibroMayor)));
        sb.AppendLine(FilaResumenFlujo9(
            "DIFERENCIA CONCILIACION",
            c5: FormatearCsv(fe.Conciliado ? "CONCILIADO" : "DIFERENCIA"),
            c8: FormatearDecimal(fe.DiferenciaConciliacion)));

        return GenerarBytesUtf8ConBom(sb.ToString());

        static string FilaResumenFlujo9(string c0, string c5 = "", string c6 = "", string c7 = "", string c8 = "") =>
            string.Join(";", c0, "", "", "", "", c5, c6, c7, c8);
    }

    // =========================================================
    // HELPERS COMUNES Y CSV SEGURO
    // =========================================================

    private async Task<IQueryable<AsientoContableDetalle>> ConstruirConsultaBaseDetallesAsync(
        DateOnly? fechaDesde,
        DateOnly? fechaHasta,
        int? sucursalId,
        int? centroCostoId,
        string? monedaCodigo,
        bool excluirCierreEjercicio,
        CancellationToken cancellationToken)
    {
        var alcance = await _sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
        if (sucursalId.HasValue)
            await _sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);

        var query = _context.AsientoContableDetalle
            .AsNoTracking()
            .Where(d => d.AsientoContable.Habilitado && d.AsientoContable.Estado == EstadoAsientoContable.Contabilizado);

        if (excluirCierreEjercicio)
            query = query.Where(d => d.AsientoContable.TipoOperacionCodigo != CierrePeriodoContableService.TipoOperacionCierreEjercicio);

        if (fechaDesde.HasValue)
            query = query.Where(d => d.AsientoContable.FechaContable >= fechaDesde.Value);

        if (fechaHasta.HasValue)
            query = query.Where(d => d.AsientoContable.FechaContable <= fechaHasta.Value);

        if (sucursalId.HasValue)
        {
            query = query.Where(d => (d.SucursalId ?? d.AsientoContable.SucursalId) == sucursalId.Value);
        }
        else if (!alcance.AlcanceGlobalConsulta)
        {
            var permitidas = alcance.SucursalesConsultaIds;
            query = query.Where(d =>
                (d.SucursalId.HasValue && permitidas.Contains(d.SucursalId.Value)) ||
                (d.AsientoContable.SucursalId.HasValue && permitidas.Contains(d.AsientoContable.SucursalId.Value)));
        }

        if (centroCostoId.HasValue)
            query = query.Where(d => d.CentroCostoId == centroCostoId.Value);

        var mon = NormalizarMoneda(monedaCodigo);
        if (mon is not null)
            query = query.Where(d => d.AsientoContable.MonedaCodigo == mon);

        return query;
    }

    private static (DateOnly? Desde, DateOnly? Hasta, int? MesNumero) ResolverRangoFechas(
        int? ejercicio,
        string? periodo,
        DateOnly? fechaDesde,
        DateOnly? fechaHasta)
    {
        if (ejercicio.HasValue && ejercicio.Value is < 2000 or > 2100)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El ejercicio debe estar entre 2000 y 2100.");

        DateOnly? desde = fechaDesde;
        DateOnly? hasta = fechaHasta;
        int? mesNumero = null;

        if (!string.IsNullOrWhiteSpace(periodo))
        {
            var p = periodo.Trim();
            if (p.Contains('-'))
            {
                var partes = p.Split('-', StringSplitOptions.RemoveEmptyEntries);
                if (partes.Length != 2 || !int.TryParse(partes[0], out var anioP) || !int.TryParse(partes[1], out var mesP) ||
                    anioP is < 2000 or > 2100 || mesP is < 1 or > 12)
                {
                    throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El período debe tener formato YYYY-MM o MM (con ejercicio).");
                }
                if (ejercicio.HasValue && anioP != ejercicio.Value)
                {
                    throw new AsientoContableException(
                        TipoErrorAsientoContable.DatosInvalidos,
                        $"El ejercicio ({ejercicio.Value}) no coincide con el año del período ({anioP}).");
                }
                mesNumero = mesP;
                var iniP = new DateOnly(anioP, mesP, 1);
                var finP = iniP.AddMonths(1).AddDays(-1);
                desde ??= iniP;
                hasta ??= finP;
            }
            else if (int.TryParse(p, out var mesSolo) && mesSolo is >= 1 and <= 12)
            {
                mesNumero = mesSolo;
                if (!ejercicio.HasValue)
                    throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "Debe especificar ejercicio cuando indica solo el número de mes en periodo.");
                var iniP = new DateOnly(ejercicio.Value, mesSolo, 1);
                var finP = iniP.AddMonths(1).AddDays(-1);
                desde ??= iniP;
                hasta ??= finP;
            }
            else
            {
                throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "El parámetro periodo es inválido.");
            }
        }
        else if (ejercicio.HasValue)
        {
            desde ??= new DateOnly(ejercicio.Value, 1, 1);
            hasta ??= new DateOnly(ejercicio.Value, 12, 31);
        }

        if (desde.HasValue && hasta.HasValue && hasta.Value < desde.Value)
            throw new AsientoContableException(TipoErrorAsientoContable.DatosInvalidos, "FechaDesde no puede ser mayor que FechaHasta.");

        return (desde, hasta, mesNumero);
    }

    private static SeccionEstadoFinancieroDto CrearSeccion(string codigo, string nombre, List<LineaEstadoFinancieroDto> lineas)
    {
        var ordenadas = lineas.OrderBy(l => l.Codigo, StringComparer.Ordinal).ToList();
        var subtotal = decimal.Round(ordenadas.Sum(l => l.Importe), 2);
        return new SeccionEstadoFinancieroDto(codigo, nombre, subtotal, ordenadas);
    }

    private static ActividadFlujoEfectivoDto CrearActividad(string codigo, string nombre, List<FlujoEfectivoItemDto> items)
    {
        var entradas = decimal.Round(items.Sum(i => i.Entrada), 2);
        var salidas = decimal.Round(items.Sum(i => i.Salida), 2);
        var neto = decimal.Round(entradas - salidas, 2);
        return new ActividadFlujoEfectivoDto(codigo, nombre, entradas, salidas, neto, items);
    }

    private static string? NormalizarMoneda(string? moneda) =>
        string.IsNullOrWhiteSpace(moneda) ? null : moneda.Trim().ToUpperInvariant();

    private static void EscribirEncabezadoCsv(
        StringBuilder sb,
        string titulo,
        string filtros,
        string? moneda,
        string usuario)
    {
        sb.AppendLine($"Reporte;{FormatearCsv(titulo)}");
        sb.AppendLine($"GeneradoUTC;{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z");
        sb.AppendLine($"Usuario;{FormatearCsv(usuario)}");
        sb.AppendLine($"Moneda;{FormatearCsv(moneda ?? "TODAS")}");
        sb.AppendLine($"Filtros;{FormatearCsv(filtros)}");
        sb.AppendLine();
    }

    public static string NeutralizarCsvInjection(string? valor)
    {
        if (string.IsNullOrEmpty(valor))
            return string.Empty;

        var trimmed = valor.TrimStart();
        if (trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            return "'" + valor;

        return valor;
    }

    private static string FormatearCsv(string? valor)
    {
        var seguro = NeutralizarCsvInjection(valor);
        if (seguro.Contains(';') || seguro.Contains('"') || seguro.Contains('\n') || seguro.Contains('\r'))
            return $"\"{seguro.Replace("\"", "\"\"")}\"";
        return seguro;
    }

    private static string FormatearDecimal(decimal monto) =>
        monto.ToString("0.00", CultureInfo.InvariantCulture);

    private static byte[] GenerarBytesUtf8ConBom(string contenido)
    {
        var preamble = Utf8ConBom.GetPreamble();
        var body = Utf8ConBom.GetBytes(contenido);
        var result = new byte[preamble.Length + body.Length];
        Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
        Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
        return result;
    }
}
