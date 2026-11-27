using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Inventario
{
    // ---------- PO.03.02 Clasificación y ubicación de mercadería ----------

    /// <summary>Línea (producto) de una orden de ingreso pendiente de ubicar.</summary>
    public record OrdenIngresoLineaDto(
        long OrdenIngresoDetalleId,
        int NumeroLinea,
        int ProductoId,
        string Sku,
        string Producto,
        string Categoria,
        string CondicionAlmacenamiento,
        bool EsPerecedero,
        int? LoteId,
        string CodigoLote,
        DateOnly FechaVencimiento,
        int? PrioridadFefo,
        decimal CantidadAceptada,
        decimal CostoUnitario);

    /// <summary>Orden de ingreso (de una OC) con TODAS sus líneas.</summary>
    public record OrdenIngresoPendienteDto(
        long OrdenIngresoId,
        string NumeroOrdenIngreso,
        long OrdenCompraId,
        string NumeroOrdenCompra,
        string TipoCompra,
        string Proveedor,
        int AlmacenId,
        string Almacen,
        DateTime Fecha,
        decimal TotalAceptado,
        List<OrdenIngresoLineaDto> Lineas);

    public class UbicarLineaDto
    {
        public long OrdenIngresoDetalleId { get; set; }
        public int UbicacionAnaquelId { get; set; }
    }

    /// <summary>Ubica todas las líneas de una orden de ingreso o registra ingreso directo al Kardex.</summary>
    public class UbicarOrdenIngresoDto
    {
        public long OrdenIngresoId { get; set; }
        [MaxLength(200)] public string? Observacion { get; set; }
        public List<UbicarLineaDto> Lineas { get; set; } = new List<UbicarLineaDto>();

        // Propiedades adicionales para registro directo desde el formulario de Angular
        public string? OrdenCompra { get; set; }
        public string? Sku { get; set; }
        public int Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public string? Lote { get; set; }
        public DateTime? FechaVencimiento { get; set; }
        public string? Zona { get; set; }
    }

    public record UbicacionRegistradaDto(
        string NumeroOrdenIngreso,
        string NumeroOrdenCompra,
        int LineasProcesadas,
        List<KardexMovimientoDto> Movimientos);

    // ---------- PO.03.03 Control de existencias / Kardex ----------

    public record KardexMovimientoDto(
        int Id,
        DateTime Fecha,
        string Documento,
        string Observacion,
        int ProductoId,
        string Sku,
        string Producto,
        int AlmacenId,
        string Almacen,
        string TipoMovimiento,
        string TipoOperacionSunat,
        string? Lote,
        int Entrada,
        int Salida,
        int SaldoFisico,
        decimal CostoUnitario,
        decimal ValorSaldo);

    public record ExistenciaDto(
        int ProductoId,
        string Sku,
        string Producto,
        string Categoria,
        int AlmacenId,
        string Almacen,
        int CantidadFisica,
        int CantidadReservada,
        int CantidadCuarentena,
        int CantidadDisponible,
        int StockMinimo,
        int StockMaximo,
        int PuntoReorden,
        string Estado);

    public record StockUbicacionDto(
        int Id,
        int ProductoId,
        string Sku,
        string Producto,
        int AlmacenId,
        int UbicacionAnaquelId,
        string CodigoUbicacion,
        string Zona,
        int? LoteId,
        string? CodigoLote,
        DateTime? FechaVencimiento,
        int CantidadFisica,
        int CantidadReservada,
        int CantidadCuarentena,
        int CantidadDisponible,
        int? DiasParaVencer = null);

    // ---------- PO.03.05 / PO.03.06 Inventario físico y mermas ----------

    public class ItemDiferenciaDto
    {
        public int StockUbicacionId { get; set; }
        public string? Sku { get; set; }
        public string? Lote { get; set; }

        /// <summary>Cantidad contada físicamente en esa ubicación y lote.</summary>
        [Range(0, int.MaxValue)] public int CantidadContada { get; set; }
    }

    public class RegularizarDiferenciaDto
    {
        public int? SucursalId { get; set; }

        public int? AlmacenId { get; set; }

        [Required, MaxLength(40)] public string Motivo { get; set; } = "AUDITORIA";

        [MaxLength(200)] public string? Observaciones { get; set; }

        [Required] public List<ItemDiferenciaDto> Items { get; set; } = new List<ItemDiferenciaDto>();
    }

    public record RegularizacionDto(
        int ItemsProcesados,
        int ItemsSinDiferencia,
        List<KardexMovimientoDto> Movimientos);
}