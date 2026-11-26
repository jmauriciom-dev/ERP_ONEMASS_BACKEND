using ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

namespace ERP_ONEMASS_BACKEND.Servicios.Contabilidad;

public enum CategoriaSituacionFinanciera
{
    OrdenExcluida = 0,
    ActivoCorriente = 1,
    ActivoNoCorriente = 2,
    PasivoCorriente = 3,
    PasivoNoCorriente = 4,
    Patrimonio = 5,
    ResultadoEjercicio = 6
}

public enum CategoriaEstadoResultados
{
    NoAplica = 0,
    IngresosOperacionales = 1,
    CostoVentas = 2,
    GastosVentas = 3,
    GastosAdministrativos = 4,
    OtrosIngresosOperativos = 5,
    OtrosGastosOperativos = 6,
    IngresosFinancieros = 7,
    GastosFinancieros = 8,
    ImpuestoRenta = 9
}

public enum CategoriaFlujoEfectivo
{
    Operacion = 1,
    Inversion = 2,
    Financiamiento = 3
}

/// <summary>
/// Clasificador contable explícito basado en la estructura real del PCGE
/// (TipoCuenta, código específico de subcuenta y naturaleza del saldo).
/// </summary>
public static class ClasificadorPcgeEstadosFinancieros
{
    public static (CategoriaSituacionFinanciera Categoria, string Subgrupo) ClasificarSituacionFinanciera(
        CuentaContable cuenta,
        decimal debeAcumulado,
        decimal haberAcumulado)
    {
        var codigo = (cuenta.Codigo ?? string.Empty).Trim();
        var tipo = (cuenta.TipoCuenta ?? string.Empty).Trim().ToUpperInvariant();
        var netoDeudor = debeAcumulado - haberAcumulado;

        if (tipo == "ORDEN" || codigo.StartsWith("0", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.OrdenExcluida, "Orden");

        // Cuentas de resultados (clases 6, 7, 8 y 9 de gestión/resultados) -> Resultado del Ejercicio
        if (tipo is "INGRESO" or "GASTO" or "COSTO" or "SALDO_INTERMEDIARIO" ||
            codigo.StartsWith("6", StringComparison.Ordinal) ||
            codigo.StartsWith("7", StringComparison.Ordinal) ||
            codigo.StartsWith("8", StringComparison.Ordinal) ||
            codigo.StartsWith("9", StringComparison.Ordinal))
        {
            return (CategoriaSituacionFinanciera.ResultadoEjercicio, "Resultado del ejercicio");
        }

        // Patrimonio (clase 5)
        if (tipo == "PATRIMONIO" || codigo.StartsWith("5", StringComparison.Ordinal))
        {
            if (codigo.StartsWith("50", StringComparison.Ordinal))
                return (CategoriaSituacionFinanciera.Patrimonio, "Capital");
            if (codigo.StartsWith("58", StringComparison.Ordinal))
                return (CategoriaSituacionFinanciera.Patrimonio, "Reservas");
            return (CategoriaSituacionFinanciera.Patrimonio, "Resultados acumulados");
        }

        // Excepción explícita PCGE: 422 Anticipos a proveedores tiene naturaleza DEUDORA y TipoCuenta ACTIVO
        if (codigo.StartsWith("422", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoCorriente, "Otras cuentas por cobrar y anticipos");

        // Tributos por pagar (4011/40111 IGV): si tiene saldo neto deudor representa crédito fiscal -> Activo Corriente; si acreedor -> Pasivo Corriente
        if (codigo.StartsWith("4011", StringComparison.Ordinal))
        {
            return netoDeudor > 0m
                ? (CategoriaSituacionFinanciera.ActivoCorriente, "Crédito fiscal por tributos")
                : (CategoriaSituacionFinanciera.PasivoCorriente, "Tributos por pagar");
        }

        // Activo corriente (10..29, incluyendo contra-cuenta 29 Desvalorización de inventarios)
        if (codigo.StartsWith("10", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoCorriente, "Efectivo y equivalentes de efectivo");
        if (codigo.StartsWith("12", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoCorriente, "Cuentas por cobrar comerciales");
        if (codigo.StartsWith("14", StringComparison.Ordinal) || codigo.StartsWith("16", StringComparison.Ordinal) || codigo.StartsWith("17", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoCorriente, "Otras cuentas por cobrar");
        if (codigo.StartsWith("18", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoCorriente, "Servicios contratados por anticipado");
        if (codigo.StartsWith("2", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoCorriente, "Inventarios");

        // Activo no corriente (30..39, incluyendo contra-cuenta 39 Depreciación acumulada)
        if (codigo.StartsWith("33", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoNoCorriente, "Propiedad, planta y equipo");
        if (codigo.StartsWith("34", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoNoCorriente, "Activos intangibles");
        if (codigo.StartsWith("39", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoNoCorriente, "Depreciación y amortización acumuladas");
        if (codigo.StartsWith("3", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.ActivoNoCorriente, "Otros activos no corrientes");

        // Pasivo no corriente (45 Obligaciones financieras, 49 Pasivo diferido)
        if (codigo.StartsWith("45", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.PasivoNoCorriente, "Obligaciones financieras");
        if (codigo.StartsWith("49", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.PasivoNoCorriente, "Pasivo diferido");

        // Pasivo corriente (40..48 restantes)
        if (codigo.StartsWith("40", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.PasivoCorriente, "Tributos por pagar");
        if (codigo.StartsWith("41", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.PasivoCorriente, "Remuneraciones por pagar");
        if (codigo.StartsWith("42", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.PasivoCorriente, "Cuentas por pagar comerciales");
        if (codigo.StartsWith("4", StringComparison.Ordinal))
            return (CategoriaSituacionFinanciera.PasivoCorriente, "Otras cuentas por pagar");

        // Respaldo por TipoCuenta si existieran códigos personalizados
        return tipo switch
        {
            "ACTIVO" => (CategoriaSituacionFinanciera.ActivoCorriente, "Otros activos"),
            "PASIVO" => (CategoriaSituacionFinanciera.PasivoCorriente, "Otros pasivos"),
            _ => (CategoriaSituacionFinanciera.OrdenExcluida, "No clasificado")
        };
    }

    public static (CategoriaEstadoResultados Categoria, string Subgrupo) ClasificarEstadoResultados(CuentaContable cuenta)
    {
        var codigo = (cuenta.Codigo ?? string.Empty).Trim();

        // Ingresos operacionales (70 Ventas, 74 Descuentos concedidos)
        if (codigo.StartsWith("70", StringComparison.Ordinal) || codigo.StartsWith("74", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.IngresosOperacionales, "Ingresos operacionales");

        // Costo de ventas (69 y neto de compras/variación 60-61 en método de inventarios permanentes)
        if (codigo.StartsWith("69", StringComparison.Ordinal) ||
            codigo.StartsWith("60", StringComparison.Ordinal) ||
            codigo.StartsWith("61", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.CostoVentas, "Costo de ventas");

        // Gastos de ventas (631 Transporte/distribución y 95)
        if (codigo.StartsWith("631", StringComparison.Ordinal) || codigo.StartsWith("95", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.GastosVentas, "Gastos de ventas");

        // Gastos financieros (6391 Gastos bancarios y 67)
        if (codigo.StartsWith("6391", StringComparison.Ordinal) || codigo.StartsWith("67", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.GastosFinancieros, "Gastos financieros");

        // Gastos administrativos (62, 63 restantes, 64, 68 y 94)
        if (codigo.StartsWith("62", StringComparison.Ordinal) ||
            codigo.StartsWith("63", StringComparison.Ordinal) ||
            codigo.StartsWith("64", StringComparison.Ordinal) ||
            codigo.StartsWith("68", StringComparison.Ordinal) ||
            codigo.StartsWith("94", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.GastosAdministrativos, "Gastos administrativos");

        // Otros ingresos operativos (73, 75, 76)
        if (codigo.StartsWith("73", StringComparison.Ordinal) ||
            codigo.StartsWith("75", StringComparison.Ordinal) ||
            codigo.StartsWith("76", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.OtrosIngresosOperativos, "Otros ingresos operativos");

        // Ingresos financieros (77)
        if (codigo.StartsWith("77", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.IngresosFinancieros, "Ingresos financieros");

        // Otros gastos operativos (65, 66)
        if (codigo.StartsWith("65", StringComparison.Ordinal) || codigo.StartsWith("66", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.OtrosGastosOperativos, "Otros gastos operativos");

        // Impuesto a la renta (88)
        if (codigo.StartsWith("88", StringComparison.Ordinal))
            return (CategoriaEstadoResultados.ImpuestoRenta, "Impuesto a la renta");

        return (CategoriaEstadoResultados.NoAplica, "Fuera de resultados");
    }

    public static bool EsCuentaEfectivo(CuentaContable cuenta)
    {
        var codigo = (cuenta.Codigo ?? string.Empty).Trim();
        return cuenta.Habilitado
            && string.Equals(cuenta.Estado, "ACTIVA", StringComparison.OrdinalIgnoreCase)
            && cuenta.PermiteMovimiento
            && codigo.StartsWith("10", StringComparison.Ordinal);
    }

    public static CategoriaFlujoEfectivo ClasificarActividadFlujoEfectivo(
        string tipoOperacionCodigo,
        IEnumerable<string> codigosContrapartida)
    {
        var contrapartidas = codigosContrapartida
            .Select(c => (c ?? string.Empty).Trim())
            .Where(c => !string.IsNullOrEmpty(c))
            .ToList();

        if (contrapartidas.Any(c => c.StartsWith("3", StringComparison.Ordinal)))
            return CategoriaFlujoEfectivo.Inversion;

        if (contrapartidas.Any(c =>
            c.StartsWith("45", StringComparison.Ordinal) ||
            c.StartsWith("44", StringComparison.Ordinal) ||
            c.StartsWith("5", StringComparison.Ordinal)))
        {
            return CategoriaFlujoEfectivo.Financiamiento;
        }

        if (string.Equals(tipoOperacionCodigo, "COMPRA_ACTIVO_FIJO", StringComparison.OrdinalIgnoreCase))
            return CategoriaFlujoEfectivo.Inversion;

        return CategoriaFlujoEfectivo.Operacion;
    }
}
