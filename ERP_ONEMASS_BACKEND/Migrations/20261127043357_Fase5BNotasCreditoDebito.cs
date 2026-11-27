using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase5BNotasCreditoDebito : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NotaCreditoDebito",
                columns: table => new
                {
                    NotaCreditoDebitoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ambito = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    TipoNota = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TipoComprobanteCodigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    CodigoSunatTipoDocumento = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    CodigoMotivoSunat = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    DescripcionMotivoSunat = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Serie = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaEmision = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaContable = table.Column<DateOnly>(type: "date", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ClienteId = table.Column<int>(type: "int", nullable: true),
                    ProveedorId = table.Column<int>(type: "int", nullable: true),
                    ComprobanteVentaOrigenId = table.Column<long>(type: "bigint", nullable: true),
                    ComprobanteProveedorOrigenId = table.Column<long>(type: "bigint", nullable: true),
                    CuentaPorCobrarOrigenId = table.Column<long>(type: "bigint", nullable: true),
                    CuentaPorPagarOrigenId = table.Column<long>(type: "bigint", nullable: true),
                    MotivoSustento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PorcentajeIgv = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    BaseImponible = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Igv = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteAplicado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoDisponible = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: true),
                    AsientoReversionId = table.Column<long>(type: "bigint", nullable: true),
                    FechaReversionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoReversion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotaCreditoDebito", x => x.NotaCreditoDebitoId);
                    table.CheckConstraint("CK_NotaCD_Ambito", "[Ambito] IN ('VENTA', 'COMPRA')");
                    table.CheckConstraint("CK_NotaCD_Importes", "[BaseImponible] >= 0 AND [Igv] >= 0 AND [ImporteTotal] > 0 AND [ImporteAplicado] >= 0 AND [SaldoDisponible] >= 0");
                    table.CheckConstraint("CK_NotaCD_PorcentajeIgv", "[PorcentajeIgv] >= 0 AND [PorcentajeIgv] <= 100");
                    table.CheckConstraint("CK_NotaCD_TipoCambio", "[TipoCambio] > 0");
                    table.CheckConstraint("CK_NotaCD_TipoNota", "[TipoNota] IN ('NOTA_CREDITO', 'NOTA_DEBITO')");
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_AsientoContable_AsientoReversionId",
                        column: x => x.AsientoReversionId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "ClienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_ComprobanteVenta_ComprobanteVentaOrigenId",
                        column: x => x.ComprobanteVentaOrigenId,
                        principalTable: "ComprobanteVenta",
                        principalColumn: "ComprobanteVentaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_ComprobantesProveedor_ComprobanteProveedorOrigenId",
                        column: x => x.ComprobanteProveedorOrigenId,
                        principalTable: "ComprobantesProveedor",
                        principalColumn: "ComprobanteProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_CuentaPorCobrar_CuentaPorCobrarOrigenId",
                        column: x => x.CuentaPorCobrarOrigenId,
                        principalTable: "CuentaPorCobrar",
                        principalColumn: "CuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_CuentaPorPagar_CuentaPorPagarOrigenId",
                        column: x => x.CuentaPorPagarOrigenId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebito_TipoComprobante_TipoComprobanteCodigo",
                        column: x => x.TipoComprobanteCodigo,
                        principalTable: "TipoComprobante",
                        principalColumn: "TipoComprobanteCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AplicacionNotaCreditoDebito",
                columns: table => new
                {
                    AplicacionNotaCreditoDebitoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotaCreditoDebitoId = table.Column<long>(type: "bigint", nullable: false),
                    CuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: true),
                    CuotaCuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: true),
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: true),
                    CuotaCuentaPorPagarId = table.Column<long>(type: "bigint", nullable: true),
                    FechaAplicacion = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteAplicado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPosterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_AplicacionNotaCreditoDebito", x => x.AplicacionNotaCreditoDebitoId);
                    table.CheckConstraint("CK_AplicacionNotaCD_Importes", "[ImporteAplicado] > 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
                    table.ForeignKey(
                        name: "FK_AplicacionNotaCreditoDebito_CuentaPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentaPorCobrar",
                        principalColumn: "CuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionNotaCreditoDebito_CuentaPorPagar_CuentaPorPagarId",
                        column: x => x.CuentaPorPagarId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionNotaCreditoDebito_CuotaCuentaPorCobrar_CuotaCuentaPorCobrarId",
                        column: x => x.CuotaCuentaPorCobrarId,
                        principalTable: "CuotaCuentaPorCobrar",
                        principalColumn: "CuotaCuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionNotaCreditoDebito_CuotaCuentaPorPagar_CuotaCuentaPorPagarId",
                        column: x => x.CuotaCuentaPorPagarId,
                        principalTable: "CuotaCuentaPorPagar",
                        principalColumn: "CuotaCuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionNotaCreditoDebito_NotaCreditoDebito_NotaCreditoDebitoId",
                        column: x => x.NotaCreditoDebitoId,
                        principalTable: "NotaCreditoDebito",
                        principalColumn: "NotaCreditoDebitoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotaCreditoDebitoDetalle",
                columns: table => new
                {
                    NotaCreditoDebitoDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotaCreditoDebitoId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: true),
                    CuentaContableId = table.Column<int>(type: "int", nullable: true),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ValorUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    BaseImponible = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AfectoIgv = table.Column<bool>(type: "bit", nullable: false),
                    PorcentajeIgv = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    Igv = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotaCreditoDebitoDetalle", x => x.NotaCreditoDebitoDetalleId);
                    table.CheckConstraint("CK_NotaCDDetalle_Cantidades", "[NumeroLinea] > 0 AND [Cantidad] > 0 AND [ValorUnitario] >= 0 AND [BaseImponible] >= 0 AND [Igv] >= 0 AND [ImporteTotal] > 0");
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebitoDetalle_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebitoDetalle_CuentaContable_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebitoDetalle_NotaCreditoDebito_NotaCreditoDebitoId",
                        column: x => x.NotaCreditoDebitoId,
                        principalTable: "NotaCreditoDebito",
                        principalColumn: "NotaCreditoDebitoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaCreditoDebitoDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionNotaCD_CxC",
                table: "AplicacionNotaCreditoDebito",
                column: "CuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionNotaCD_CxP",
                table: "AplicacionNotaCreditoDebito",
                column: "CuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionNotaCD_Nota_Estado",
                table: "AplicacionNotaCreditoDebito",
                columns: new[] { "NotaCreditoDebitoId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionNotaCreditoDebito_CuotaCuentaPorCobrarId",
                table: "AplicacionNotaCreditoDebito",
                column: "CuotaCuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionNotaCreditoDebito_CuotaCuentaPorPagarId",
                table: "AplicacionNotaCreditoDebito",
                column: "CuotaCuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_AsientoContableId",
                table: "NotaCreditoDebito",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_AsientoReversionId",
                table: "NotaCreditoDebito",
                column: "AsientoReversionId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_ClienteId",
                table: "NotaCreditoDebito",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_ComprobanteProveedorOrigen",
                table: "NotaCreditoDebito",
                column: "ComprobanteProveedorOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_ComprobanteVentaOrigen",
                table: "NotaCreditoDebito",
                column: "ComprobanteVentaOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_CuentaPorCobrarOrigenId",
                table: "NotaCreditoDebito",
                column: "CuentaPorCobrarOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_CuentaPorPagarOrigenId",
                table: "NotaCreditoDebito",
                column: "CuentaPorPagarOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_MonedaCodigo",
                table: "NotaCreditoDebito",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_ProveedorId",
                table: "NotaCreditoDebito",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_Sucursal_Fecha_Estado",
                table: "NotaCreditoDebito",
                columns: new[] { "SucursalId", "FechaEmision", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebito_TipoComprobanteCodigo",
                table: "NotaCreditoDebito",
                column: "TipoComprobanteCodigo");

            migrationBuilder.CreateIndex(
                name: "UX_NotaCreditoDebito_Codigo",
                table: "NotaCreditoDebito",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_NotaCreditoDebito_Compra_ProvTipoSerieNumero",
                table: "NotaCreditoDebito",
                columns: new[] { "Ambito", "ProveedorId", "TipoNota", "Serie", "Numero" },
                unique: true,
                filter: "[Habilitado] = 1 AND [Ambito] = 'COMPRA' AND [ProveedorId] IS NOT NULL AND [Estado] <> 'ANULADA'");

            migrationBuilder.CreateIndex(
                name: "UX_NotaCreditoDebito_Venta_TipoSerieNumero",
                table: "NotaCreditoDebito",
                columns: new[] { "Ambito", "TipoNota", "Serie", "Numero" },
                unique: true,
                filter: "[Habilitado] = 1 AND [Ambito] = 'VENTA' AND [Estado] <> 'ANULADA'");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebitoDetalle_CentroCostoId",
                table: "NotaCreditoDebitoDetalle",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebitoDetalle_CuentaContableId",
                table: "NotaCreditoDebitoDetalle",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaCreditoDebitoDetalle_ProductoId",
                table: "NotaCreditoDebitoDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "UX_NotaCDDetalle_Nota_Linea",
                table: "NotaCreditoDebitoDetalle",
                columns: new[] { "NotaCreditoDebitoId", "NumeroLinea" },
                unique: true,
                filter: "[Habilitado] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacionNotaCreditoDebito");

            migrationBuilder.DropTable(
                name: "NotaCreditoDebitoDetalle");

            migrationBuilder.DropTable(
                name: "NotaCreditoDebito");
        }
    }
}
