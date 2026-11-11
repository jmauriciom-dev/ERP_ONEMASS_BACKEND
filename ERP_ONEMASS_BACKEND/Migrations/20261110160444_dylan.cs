using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Dylan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SolicitudCotizacion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FechaSolicitud = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaLimiteRespuesta = table.Column<DateOnly>(type: "date", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    JustificacionSeleccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaSeleccion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaAprobacionComite = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRechazoComite = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OrdenCompraId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudCotizacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudCotizacion_OrdenCompra_OrdenCompraId",
                        column: x => x.OrdenCompraId,
                        principalTable: "OrdenCompra",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudPedido",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numero = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AreaSolicitante = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FechaSolicitud = table.Column<DateOnly>(type: "date", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FechaDecision = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudPedido", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudPedido_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Cotizacion",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudCotizacionId = table.Column<long>(type: "bigint", nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    FechaCotizacion = table.Column<DateOnly>(type: "date", nullable: false),
                    PlazoEntregaDias = table.Column<int>(type: "int", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cotizacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cotizacion_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cotizacion_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Cotizacion_SolicitudCotizacion_SolicitudCotizacionId",
                        column: x => x.SolicitudCotizacionId,
                        principalTable: "SolicitudCotizacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudCotizacionItem",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudCotizacionId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Unidad = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CantidadTotal = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudCotizacionItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudCotizacionItem_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudCotizacionItem_SolicitudCotizacion_SolicitudCotizacionId",
                        column: x => x.SolicitudCotizacionId,
                        principalTable: "SolicitudCotizacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudCotizacionProveedor",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudCotizacionId = table.Column<long>(type: "bigint", nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudCotizacionProveedor", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudCotizacionProveedor_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudCotizacionProveedor_SolicitudCotizacion_SolicitudCotizacionId",
                        column: x => x.SolicitudCotizacionId,
                        principalTable: "SolicitudCotizacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudCotizacionSolicitud",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudCotizacionId = table.Column<long>(type: "bigint", nullable: false),
                    SolicitudPedidoId = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudCotizacionSolicitud", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudCotizacionSolicitud_SolicitudCotizacion_SolicitudCotizacionId",
                        column: x => x.SolicitudCotizacionId,
                        principalTable: "SolicitudCotizacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudCotizacionSolicitud_SolicitudPedido_SolicitudPedidoId",
                        column: x => x.SolicitudPedidoId,
                        principalTable: "SolicitudPedido",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudPedidoDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudPedidoId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    ProductoId = table.Column<int>(type: "int", nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Unidad = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudPedidoDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudPedidoDetalle_Producto_ProductoId",
                        column: x => x.ProductoId,
                        principalTable: "Producto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudPedidoDetalle_SolicitudPedido_SolicitudPedidoId",
                        column: x => x.SolicitudPedidoId,
                        principalTable: "SolicitudPedido",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CotizacionDetalle",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CotizacionId = table.Column<long>(type: "bigint", nullable: false),
                    SolicitudCotizacionItemId = table.Column<long>(type: "bigint", nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CotizacionDetalle", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CotizacionDetalle_Cotizacion_CotizacionId",
                        column: x => x.CotizacionId,
                        principalTable: "Cotizacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CotizacionDetalle_SolicitudCotizacionItem_SolicitudCotizacionItemId",
                        column: x => x.SolicitudCotizacionItemId,
                        principalTable: "SolicitudCotizacionItem",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Cotizacion_MonedaCodigo",
                table: "Cotizacion",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_Cotizacion_ProveedorId",
                table: "Cotizacion",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_Cotizacion_SolicitudCotizacionId_ProveedorId",
                table: "Cotizacion",
                columns: new[] { "SolicitudCotizacionId", "ProveedorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CotizacionDetalle_CotizacionId_SolicitudCotizacionItemId",
                table: "CotizacionDetalle",
                columns: new[] { "CotizacionId", "SolicitudCotizacionItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CotizacionDetalle_SolicitudCotizacionItemId",
                table: "CotizacionDetalle",
                column: "SolicitudCotizacionItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacion_Numero",
                table: "SolicitudCotizacion",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacion_OrdenCompraId",
                table: "SolicitudCotizacion",
                column: "OrdenCompraId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacionItem_ProductoId",
                table: "SolicitudCotizacionItem",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacionItem_SolicitudCotizacionId_NumeroLinea",
                table: "SolicitudCotizacionItem",
                columns: new[] { "SolicitudCotizacionId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacionProveedor_ProveedorId",
                table: "SolicitudCotizacionProveedor",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacionProveedor_SolicitudCotizacionId_ProveedorId",
                table: "SolicitudCotizacionProveedor",
                columns: new[] { "SolicitudCotizacionId", "ProveedorId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacionSolicitud_SolicitudCotizacionId_SolicitudPedidoId",
                table: "SolicitudCotizacionSolicitud",
                columns: new[] { "SolicitudCotizacionId", "SolicitudPedidoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudCotizacionSolicitud_SolicitudPedidoId",
                table: "SolicitudCotizacionSolicitud",
                column: "SolicitudPedidoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudPedido_CentroCostoId",
                table: "SolicitudPedido",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudPedido_Numero",
                table: "SolicitudPedido",
                column: "Numero",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudPedidoDetalle_ProductoId",
                table: "SolicitudPedidoDetalle",
                column: "ProductoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudPedidoDetalle_SolicitudPedidoId_NumeroLinea",
                table: "SolicitudPedidoDetalle",
                columns: new[] { "SolicitudPedidoId", "NumeroLinea" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CotizacionDetalle");

            migrationBuilder.DropTable(
                name: "SolicitudCotizacionProveedor");

            migrationBuilder.DropTable(
                name: "SolicitudCotizacionSolicitud");

            migrationBuilder.DropTable(
                name: "SolicitudPedidoDetalle");

            migrationBuilder.DropTable(
                name: "Cotizacion");

            migrationBuilder.DropTable(
                name: "SolicitudCotizacionItem");

            migrationBuilder.DropTable(
                name: "SolicitudPedido");

            migrationBuilder.DropTable(
                name: "SolicitudCotizacion");
        }
    }
}
