using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase2VentasCxcCobranzas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cliente",
                columns: table => new
                {
                    ClienteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NumeroDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NombreComercial = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Correo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MonedaCodigo = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    CondicionPagoId = table.Column<int>(type: "int", nullable: true),
                    LimiteCredito = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cliente", x => x.ClienteId);
                    table.CheckConstraint("CK_Cliente_LimiteCredito", "[LimiteCredito] >= 0");
                    table.ForeignKey(
                        name: "FK_Cliente_CondicionPago_CondicionPagoId",
                        column: x => x.CondicionPagoId,
                        principalTable: "CondicionPago",
                        principalColumn: "CondicionPagoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cliente_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CobranzaCliente",
                columns: table => new
                {
                    CobranzaClienteId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    SucursalContableId = table.Column<int>(type: "int", nullable: true),
                    MonedaCodigo = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    FechaCobranza = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteRecibido = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteAplicado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MedioPagoCodigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: true),
                    CajaId = table.Column<int>(type: "int", nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: true),
                    ConfirmadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaConfirmacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AplicadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAplicacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CobranzaCliente", x => x.CobranzaClienteId);
                    table.CheckConstraint("CK_CobranzaCliente_Importes", "[ImporteRecibido] > 0 AND [ImporteAplicado] >= 0 AND [ImporteAplicado] <= [ImporteRecibido]");
                    table.CheckConstraint("CK_CobranzaCliente_TipoCambio", "[TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_CobranzaCliente_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CobranzaCliente_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "ClienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CobranzaCliente_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CobranzaCliente_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CobranzaCliente_Sucursal_SucursalContableId",
                        column: x => x.SucursalContableId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CobranzaCliente_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Venta",
                columns: table => new
                {
                    VentaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    CondicionPagoId = table.Column<int>(type: "int", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    FechaVenta = table.Column<DateOnly>(type: "date", nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Impuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EsAnticipo = table.Column<bool>(type: "bit", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AsientoCostoVentaId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Venta", x => x.VentaId);
                    table.CheckConstraint("CK_Venta_Importes", "[Subtotal] >= 0 AND [Descuento] >= 0 AND [Impuesto] >= 0 AND [ImporteTotal] > 0");
                    table.CheckConstraint("CK_Venta_TipoCambio", "[TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_Venta_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Venta_AsientoContable_AsientoCostoVentaId",
                        column: x => x.AsientoCostoVentaId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Venta_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "ClienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Venta_CondicionPago_CondicionPagoId",
                        column: x => x.CondicionPagoId,
                        principalTable: "CondicionPago",
                        principalColumn: "CondicionPagoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Venta_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Venta_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComprobanteVenta",
                columns: table => new
                {
                    ComprobanteVentaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VentaId = table.Column<long>(type: "bigint", nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    CondicionPagoId = table.Column<int>(type: "int", nullable: false),
                    TipoComprobanteCodigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Serie = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaEmision = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Impuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    ComprobanteReferenciaId = table.Column<long>(type: "bigint", nullable: true),
                    AsientoReconocimientoId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprobanteVenta", x => x.ComprobanteVentaId);
                    table.CheckConstraint("CK_ComprobanteVenta_Importes", "[Subtotal] >= 0 AND [Descuento] >= 0 AND [Impuesto] >= 0 AND [ImporteTotal] > 0");
                    table.CheckConstraint("CK_ComprobanteVenta_TipoCambio", "[TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_AsientoContable_AsientoReconocimientoId",
                        column: x => x.AsientoReconocimientoId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "ClienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_ComprobanteVenta_ComprobanteReferenciaId",
                        column: x => x.ComprobanteReferenciaId,
                        principalTable: "ComprobanteVenta",
                        principalColumn: "ComprobanteVentaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_CondicionPago_CondicionPagoId",
                        column: x => x.CondicionPagoId,
                        principalTable: "CondicionPago",
                        principalColumn: "CondicionPagoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_TipoComprobante_TipoComprobanteCodigo",
                        column: x => x.TipoComprobanteCodigo,
                        principalTable: "TipoComprobante",
                        principalColumn: "TipoComprobanteCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobanteVenta_Venta_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Venta",
                        principalColumn: "VentaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VentaDetalle",
                columns: table => new
                {
                    VentaDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VentaId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: false),
                    AlmacenId = table.Column<int>(type: "int", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Descuento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Impuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MovimientoInventarioId = table.Column<int>(type: "int", nullable: true),
                    KardexId = table.Column<int>(type: "int", nullable: true),
                    KardexValorizadoId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VentaDetalle", x => x.VentaDetalleId);
                    table.CheckConstraint("CK_VentaDetalle_Cantidades", "[Cantidad] > 0 AND [PrecioUnitario] >= 0 AND [Descuento] >= 0 AND [Subtotal] >= 0 AND [Impuesto] >= 0 AND [ImporteTotal] >= 0");
                    table.ForeignKey(
                        name: "FK_VentaDetalle_Almacen_AlmacenId",
                        column: x => x.AlmacenId,
                        principalTable: "Almacen",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaDetalle_KardexValorizado_KardexValorizadoId",
                        column: x => x.KardexValorizadoId,
                        principalTable: "KardexValorizado",
                        principalColumn: "KardexValorizadoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaDetalle_Kardex_KardexId",
                        column: x => x.KardexId,
                        principalTable: "Kardex",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaDetalle_MovimientoInventario_MovimientoInventarioId",
                        column: x => x.MovimientoInventarioId,
                        principalTable: "MovimientoInventario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_VentaDetalle_Venta_VentaId",
                        column: x => x.VentaId,
                        principalTable: "Venta",
                        principalColumn: "VentaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuentaPorCobrar",
                columns: table => new
                {
                    CuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    ComprobanteVentaId = table.Column<long>(type: "bigint", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    FechaRegistro = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteOriginal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteMonedaBase = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    Bloqueada = table.Column<bool>(type: "bit", nullable: false),
                    MotivoBloqueo = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    AsientoReconocimientoId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaPorCobrar", x => x.CuentaPorCobrarId);
                    table.CheckConstraint("CK_CuentaPorCobrar_Fechas", "[FechaVencimiento] >= [FechaRegistro]");
                    table.CheckConstraint("CK_CuentaPorCobrar_Importes", "[ImporteOriginal] > 0 AND [ImporteMonedaBase] > 0 AND [SaldoPendiente] >= 0 AND [SaldoPendiente] <= [ImporteOriginal]");
                    table.CheckConstraint("CK_CuentaPorCobrar_TipoCambio", "[TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_CuentaPorCobrar_AsientoContable_AsientoReconocimientoId",
                        column: x => x.AsientoReconocimientoId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaPorCobrar_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "ClienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaPorCobrar_ComprobanteVenta_ComprobanteVentaId",
                        column: x => x.ComprobanteVentaId,
                        principalTable: "ComprobanteVenta",
                        principalColumn: "ComprobanteVentaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaPorCobrar_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaPorCobrar_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuotaCuentaPorCobrar",
                columns: table => new
                {
                    CuotaCuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroCuota = table.Column<short>(type: "smallint", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteCuota = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoCuota = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuotaCuentaPorCobrar", x => x.CuotaCuentaPorCobrarId);
                    table.CheckConstraint("CK_CuotaCuentaPorCobrar_Importes", "[NumeroCuota] >= 1 AND [ImporteCuota] > 0 AND [SaldoCuota] >= 0 AND [SaldoCuota] <= [ImporteCuota]");
                    table.ForeignKey(
                        name: "FK_CuotaCuentaPorCobrar_CuentaPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentaPorCobrar",
                        principalColumn: "CuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AplicacionCobranza",
                columns: table => new
                {
                    AplicacionCobranzaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CobranzaClienteId = table.Column<long>(type: "bigint", nullable: false),
                    CuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: false),
                    CuotaCuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: true),
                    ImporteAplicado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPosterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicacionCobranza", x => x.AplicacionCobranzaId);
                    table.CheckConstraint("CK_AplicacionCobranza_Importes", "[ImporteAplicado] > 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0 AND [SaldoPosterior] <= [SaldoAnterior]");
                    table.ForeignKey(
                        name: "FK_AplicacionCobranza_CobranzaCliente_CobranzaClienteId",
                        column: x => x.CobranzaClienteId,
                        principalTable: "CobranzaCliente",
                        principalColumn: "CobranzaClienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionCobranza_CuentaPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentaPorCobrar",
                        principalColumn: "CuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionCobranza_CuotaCuentaPorCobrar_CuotaCuentaPorCobrarId",
                        column: x => x.CuotaCuentaPorCobrarId,
                        principalTable: "CuotaCuentaPorCobrar",
                        principalColumn: "CuotaCuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientoCuentaPorCobrar",
                columns: table => new
                {
                    MovimientoCuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: false),
                    CuotaCuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: true),
                    TipoMovimiento = table.Column<byte>(type: "tinyint", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPosterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    DocumentoOrigen = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoCuentaPorCobrar", x => x.MovimientoCuentaPorCobrarId);
                    table.CheckConstraint("CK_MovimientoCuentaPorCobrar_Importes", "[Importe] >= 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
                    table.ForeignKey(
                        name: "FK_MovimientoCuentaPorCobrar_CuentaPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentaPorCobrar",
                        principalColumn: "CuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoCuentaPorCobrar_CuotaCuentaPorCobrar_CuotaCuentaPorCobrarId",
                        column: x => x.CuotaCuentaPorCobrarId,
                        principalTable: "CuotaCuentaPorCobrar",
                        principalColumn: "CuotaCuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Rol",
                columns: new[] { "RolId", "Activo", "Codigo", "Nombre" },
                values: new object[] { 26, true, "ANALISTA_CXC", "Analista de Cuentas por Cobrar" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionCobranza_CuentaPorCobrarId",
                table: "AplicacionCobranza",
                column: "CuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionCobranza_CuotaCuentaPorCobrarId",
                table: "AplicacionCobranza",
                column: "CuotaCuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "UX_AplicacionCobranza_Cobranza_CxC_Cuota",
                table: "AplicacionCobranza",
                columns: new[] { "CobranzaClienteId", "CuentaPorCobrarId", "CuotaCuentaPorCobrarId" },
                unique: true,
                filter: "[Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_CondicionPagoId",
                table: "Cliente",
                column: "CondicionPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_Cliente_MonedaCodigo",
                table: "Cliente",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "UX_Cliente_Documento_Activo",
                table: "Cliente",
                columns: new[] { "TipoDocumento", "NumeroDocumento" },
                unique: true,
                filter: "[Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CobranzaCliente_AsientoContableId",
                table: "CobranzaCliente",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_CobranzaCliente_ClienteId",
                table: "CobranzaCliente",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_CobranzaCliente_MonedaCodigo",
                table: "CobranzaCliente",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_CobranzaCliente_Sucursal_Estado",
                table: "CobranzaCliente",
                columns: new[] { "SucursalId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CobranzaCliente_SucursalContableId",
                table: "CobranzaCliente",
                column: "SucursalContableId");

            migrationBuilder.CreateIndex(
                name: "UX_CobranzaCliente_Codigo",
                table: "CobranzaCliente",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CobranzaCliente_Cuenta_Referencia",
                table: "CobranzaCliente",
                columns: new[] { "CuentaBancariaId", "Referencia" },
                unique: true,
                filter: "[Habilitado] = 1 AND [CuentaBancariaId] IS NOT NULL AND [Estado] <> 4 AND [Estado] <> 5");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteVenta_AsientoReconocimientoId",
                table: "ComprobanteVenta",
                column: "AsientoReconocimientoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteVenta_ClienteId",
                table: "ComprobanteVenta",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteVenta_ComprobanteReferenciaId",
                table: "ComprobanteVenta",
                column: "ComprobanteReferenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteVenta_CondicionPagoId",
                table: "ComprobanteVenta",
                column: "CondicionPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteVenta_MonedaCodigo",
                table: "ComprobanteVenta",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteVenta_Sucursal_Fecha",
                table: "ComprobanteVenta",
                columns: new[] { "SucursalId", "FechaEmision" });

            migrationBuilder.CreateIndex(
                name: "UX_ComprobanteVenta_SerieNumero",
                table: "ComprobanteVenta",
                columns: new[] { "TipoComprobanteCodigo", "Serie", "Numero" },
                unique: true,
                filter: "[Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_ComprobanteVenta_Venta_Emitido",
                table: "ComprobanteVenta",
                column: "VentaId",
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorCobrar_AsientoReconocimientoId",
                table: "CuentaPorCobrar",
                column: "AsientoReconocimientoId");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorCobrar_Cliente_Estado",
                table: "CuentaPorCobrar",
                columns: new[] { "ClienteId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorCobrar_MonedaCodigo",
                table: "CuentaPorCobrar",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorCobrar_Sucursal_Estado",
                table: "CuentaPorCobrar",
                columns: new[] { "SucursalId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "UX_CuentaPorCobrar_Codigo",
                table: "CuentaPorCobrar",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CuentaPorCobrar_ComprobanteVenta_Activa",
                table: "CuentaPorCobrar",
                column: "ComprobanteVentaId",
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 5");

            migrationBuilder.CreateIndex(
                name: "UX_CuotaCuentaPorCobrar_CxC_Numero",
                table: "CuotaCuentaPorCobrar",
                columns: new[] { "CuentaPorCobrarId", "NumeroCuota" },
                unique: true,
                filter: "[Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCuentaPorCobrar_CuotaCuentaPorCobrarId",
                table: "MovimientoCuentaPorCobrar",
                column: "CuotaCuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCuentaPorCobrar_CxC_Fecha",
                table: "MovimientoCuentaPorCobrar",
                columns: new[] { "CuentaPorCobrarId", "FechaCreacion" });

            migrationBuilder.CreateIndex(
                name: "IX_Venta_AlmacenId",
                table: "Venta",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_AsientoCostoVentaId",
                table: "Venta",
                column: "AsientoCostoVentaId");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_ClienteId",
                table: "Venta",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_CondicionPagoId",
                table: "Venta",
                column: "CondicionPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_MonedaCodigo",
                table: "Venta",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_Venta_Sucursal_Fecha",
                table: "Venta",
                columns: new[] { "SucursalId", "FechaVenta" });

            migrationBuilder.CreateIndex(
                name: "UX_Venta_Codigo",
                table: "Venta",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VentaDetalle_AlmacenId",
                table: "VentaDetalle",
                column: "AlmacenId");

            migrationBuilder.CreateIndex(
                name: "IX_VentaDetalle_KardexId",
                table: "VentaDetalle",
                column: "KardexId");

            migrationBuilder.CreateIndex(
                name: "IX_VentaDetalle_KardexValorizadoId",
                table: "VentaDetalle",
                column: "KardexValorizadoId");

            migrationBuilder.CreateIndex(
                name: "IX_VentaDetalle_MovimientoInventarioId",
                table: "VentaDetalle",
                column: "MovimientoInventarioId");

            migrationBuilder.CreateIndex(
                name: "IX_VentaDetalle_ProductoId",
                table: "VentaDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "UX_VentaDetalle_Venta_Linea",
                table: "VentaDetalle",
                columns: new[] { "VentaId", "NumeroLinea" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacionCobranza");

            migrationBuilder.DropTable(
                name: "MovimientoCuentaPorCobrar");

            migrationBuilder.DropTable(
                name: "VentaDetalle");

            migrationBuilder.DropTable(
                name: "CobranzaCliente");

            migrationBuilder.DropTable(
                name: "CuotaCuentaPorCobrar");

            migrationBuilder.DropTable(
                name: "CuentaPorCobrar");

            migrationBuilder.DropTable(
                name: "ComprobanteVenta");

            migrationBuilder.DropTable(
                name: "Venta");

            migrationBuilder.DropTable(
                name: "Cliente");

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 26);
        }
    }
}
