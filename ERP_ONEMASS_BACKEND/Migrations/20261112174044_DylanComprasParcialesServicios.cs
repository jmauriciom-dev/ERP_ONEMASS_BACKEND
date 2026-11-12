using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class DylanComprasParcialesServicios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "ProductoId",
                table: "OrdenCompraDetalle",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Descripcion",
                table: "OrdenCompraDetalle",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SolicitudCotizacionItemId",
                table: "OrdenCompraDetalle",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Unidad",
                table: "OrdenCompraDetalle",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaConformidadServicio",
                table: "OrdenCompra",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObservacionConformidadServicio",
                table: "OrdenCompra",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SolicitudCotizacionId",
                table: "OrdenCompra",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoCompra",
                table: "OrdenCompra",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "MATERIAL");

            migrationBuilder.CreateTable(
                name: "CatalogoServicio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogoServicio", x => x.Id);
                });

            // Conserva la trazabilidad y el tipo de las OC generadas antes de esta migración.
            migrationBuilder.Sql("""
                UPDATE oc SET oc.SolicitudCotizacionId = sc.Id,
                    oc.TipoCompra = COALESCE(sp.Tipo, 'MATERIAL')
                FROM OrdenCompra oc
                JOIN SolicitudCotizacion sc ON sc.OrdenCompraId = oc.Id
                OUTER APPLY (
                    SELECT TOP(1) p.Tipo FROM SolicitudCotizacionSolicitud ss
                    JOIN SolicitudPedido p ON p.Id = ss.SolicitudPedidoId
                    WHERE ss.SolicitudCotizacionId = sc.Id
                ) sp;
                UPDATE d SET d.Descripcion = p.Nombre,
                    d.Unidad = COALESCE(u.Abreviatura, 'UND')
                FROM OrdenCompraDetalle d
                JOIN Producto p ON p.Id = d.ProductoId
                LEFT JOIN UnidadMedida u ON u.Id = p.UnidadMedidaId;
                UPDATE d SET d.SolicitudCotizacionItemId = i.Id
                FROM OrdenCompraDetalle d
                JOIN OrdenCompra oc ON oc.Id = d.OrdenCompraId
                JOIN SolicitudCotizacionItem i ON i.SolicitudCotizacionId = oc.SolicitudCotizacionId
                    AND i.ProductoId = d.ProductoId;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompraDetalle_SolicitudCotizacionItemId",
                table: "OrdenCompraDetalle",
                column: "SolicitudCotizacionItemId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenCompra_SolicitudCotizacionId",
                table: "OrdenCompra",
                column: "SolicitudCotizacionId");

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoServicio_Codigo",
                table: "CatalogoServicio",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompra_SolicitudCotizacion_SolicitudCotizacionId",
                table: "OrdenCompra",
                column: "SolicitudCotizacionId",
                principalTable: "SolicitudCotizacion",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_OrdenCompraDetalle_SolicitudCotizacionItem_SolicitudCotizacionItemId",
                table: "OrdenCompraDetalle",
                column: "SolicitudCotizacionItemId",
                principalTable: "SolicitudCotizacionItem",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM OrdenCompra WHERE TipoCompra <> 'MATERIAL')
                    THROW 50001, 'No se puede revertir: hay OC de servicios o activos.', 1;
                IF EXISTS (SELECT 1 FROM OrdenCompra WHERE SolicitudCotizacionId IS NOT NULL
                    GROUP BY SolicitudCotizacionId HAVING COUNT(*) > 1)
                    THROW 50002, 'No se puede revertir: hay varias OC para una cotización.', 1;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompra_SolicitudCotizacion_SolicitudCotizacionId",
                table: "OrdenCompra");

            migrationBuilder.DropForeignKey(
                name: "FK_OrdenCompraDetalle_SolicitudCotizacionItem_SolicitudCotizacionItemId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropTable(
                name: "CatalogoServicio");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompraDetalle_SolicitudCotizacionItemId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropIndex(
                name: "IX_OrdenCompra_SolicitudCotizacionId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "Descripcion",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "SolicitudCotizacionItemId",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "Unidad",
                table: "OrdenCompraDetalle");

            migrationBuilder.DropColumn(
                name: "FechaConformidadServicio",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "ObservacionConformidadServicio",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "SolicitudCotizacionId",
                table: "OrdenCompra");

            migrationBuilder.DropColumn(
                name: "TipoCompra",
                table: "OrdenCompra");

            migrationBuilder.AlterColumn<int>(
                name: "ProductoId",
                table: "OrdenCompraDetalle",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
