using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class RenombrarTablasSingular : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lotes_Productos_ProductoId",
                table: "Lotes");

            migrationBuilder.DropForeignKey(
                name: "FK_Productos_CategoriaProductos_CategoriaProductoId",
                table: "Productos");

            migrationBuilder.DropForeignKey(
                name: "FK_Productos_UnidadesMedida_UnidadMedidaId",
                table: "Productos");

            migrationBuilder.DropForeignKey(
                name: "FK_UbicacionesAnaquel_ZonasAlmacen_ZonaAlmacenId",
                table: "UbicacionesAnaquel");

            migrationBuilder.DropForeignKey(
                name: "FK_ZonasAlmacen_Almacenes_AlmacenId",
                table: "ZonasAlmacen");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ZonasAlmacen",
                table: "ZonasAlmacen");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UnidadesMedida",
                table: "UnidadesMedida");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UbicacionesAnaquel",
                table: "UbicacionesAnaquel");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Productos",
                table: "Productos");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Lotes",
                table: "Lotes");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CategoriaProductos",
                table: "CategoriaProductos");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Almacenes",
                table: "Almacenes");

            migrationBuilder.RenameTable(
                name: "ZonasAlmacen",
                newName: "ZonaAlmacen");

            migrationBuilder.RenameTable(
                name: "UnidadesMedida",
                newName: "UnidadMedida");

            migrationBuilder.RenameTable(
                name: "UbicacionesAnaquel",
                newName: "UbicacionAnaquel");

            migrationBuilder.RenameTable(
                name: "Productos",
                newName: "Producto");

            migrationBuilder.RenameTable(
                name: "Lotes",
                newName: "Lote");

            migrationBuilder.RenameTable(
                name: "CategoriaProductos",
                newName: "CategoriaProducto");

            migrationBuilder.RenameTable(
                name: "Almacenes",
                newName: "Almacen");

            migrationBuilder.RenameIndex(
                name: "IX_ZonasAlmacen_AlmacenId",
                table: "ZonaAlmacen",
                newName: "IX_ZonaAlmacen_AlmacenId");

            migrationBuilder.RenameIndex(
                name: "IX_UbicacionesAnaquel_ZonaAlmacenId",
                table: "UbicacionAnaquel",
                newName: "IX_UbicacionAnaquel_ZonaAlmacenId");

            migrationBuilder.RenameIndex(
                name: "IX_Productos_UnidadMedidaId",
                table: "Producto",
                newName: "IX_Producto_UnidadMedidaId");

            migrationBuilder.RenameIndex(
                name: "IX_Productos_CategoriaProductoId",
                table: "Producto",
                newName: "IX_Producto_CategoriaProductoId");

            migrationBuilder.RenameIndex(
                name: "IX_Lotes_ProductoId",
                table: "Lote",
                newName: "IX_Lote_ProductoId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ZonaAlmacen",
                table: "ZonaAlmacen",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UnidadMedida",
                table: "UnidadMedida",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UbicacionAnaquel",
                table: "UbicacionAnaquel",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Producto",
                table: "Producto",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Lote",
                table: "Lote",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CategoriaProducto",
                table: "CategoriaProducto",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Almacen",
                table: "Almacen",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Lote_Producto_ProductoId",
                table: "Lote",
                column: "ProductoId",
                principalTable: "Producto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Producto_CategoriaProducto_CategoriaProductoId",
                table: "Producto",
                column: "CategoriaProductoId",
                principalTable: "CategoriaProducto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Producto_UnidadMedida_UnidadMedidaId",
                table: "Producto",
                column: "UnidadMedidaId",
                principalTable: "UnidadMedida",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UbicacionAnaquel_ZonaAlmacen_ZonaAlmacenId",
                table: "UbicacionAnaquel",
                column: "ZonaAlmacenId",
                principalTable: "ZonaAlmacen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ZonaAlmacen_Almacen_AlmacenId",
                table: "ZonaAlmacen",
                column: "AlmacenId",
                principalTable: "Almacen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Lote_Producto_ProductoId",
                table: "Lote");

            migrationBuilder.DropForeignKey(
                name: "FK_Producto_CategoriaProducto_CategoriaProductoId",
                table: "Producto");

            migrationBuilder.DropForeignKey(
                name: "FK_Producto_UnidadMedida_UnidadMedidaId",
                table: "Producto");

            migrationBuilder.DropForeignKey(
                name: "FK_UbicacionAnaquel_ZonaAlmacen_ZonaAlmacenId",
                table: "UbicacionAnaquel");

            migrationBuilder.DropForeignKey(
                name: "FK_ZonaAlmacen_Almacen_AlmacenId",
                table: "ZonaAlmacen");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ZonaAlmacen",
                table: "ZonaAlmacen");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UnidadMedida",
                table: "UnidadMedida");

            migrationBuilder.DropPrimaryKey(
                name: "PK_UbicacionAnaquel",
                table: "UbicacionAnaquel");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Producto",
                table: "Producto");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Lote",
                table: "Lote");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CategoriaProducto",
                table: "CategoriaProducto");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Almacen",
                table: "Almacen");

            migrationBuilder.RenameTable(
                name: "ZonaAlmacen",
                newName: "ZonasAlmacen");

            migrationBuilder.RenameTable(
                name: "UnidadMedida",
                newName: "UnidadesMedida");

            migrationBuilder.RenameTable(
                name: "UbicacionAnaquel",
                newName: "UbicacionesAnaquel");

            migrationBuilder.RenameTable(
                name: "Producto",
                newName: "Productos");

            migrationBuilder.RenameTable(
                name: "Lote",
                newName: "Lotes");

            migrationBuilder.RenameTable(
                name: "CategoriaProducto",
                newName: "CategoriaProductos");

            migrationBuilder.RenameTable(
                name: "Almacen",
                newName: "Almacenes");

            migrationBuilder.RenameIndex(
                name: "IX_ZonaAlmacen_AlmacenId",
                table: "ZonasAlmacen",
                newName: "IX_ZonasAlmacen_AlmacenId");

            migrationBuilder.RenameIndex(
                name: "IX_UbicacionAnaquel_ZonaAlmacenId",
                table: "UbicacionesAnaquel",
                newName: "IX_UbicacionesAnaquel_ZonaAlmacenId");

            migrationBuilder.RenameIndex(
                name: "IX_Producto_UnidadMedidaId",
                table: "Productos",
                newName: "IX_Productos_UnidadMedidaId");

            migrationBuilder.RenameIndex(
                name: "IX_Producto_CategoriaProductoId",
                table: "Productos",
                newName: "IX_Productos_CategoriaProductoId");

            migrationBuilder.RenameIndex(
                name: "IX_Lote_ProductoId",
                table: "Lotes",
                newName: "IX_Lotes_ProductoId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ZonasAlmacen",
                table: "ZonasAlmacen",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UnidadesMedida",
                table: "UnidadesMedida",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_UbicacionesAnaquel",
                table: "UbicacionesAnaquel",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Productos",
                table: "Productos",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Lotes",
                table: "Lotes",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CategoriaProductos",
                table: "CategoriaProductos",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Almacenes",
                table: "Almacenes",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Lotes_Productos_ProductoId",
                table: "Lotes",
                column: "ProductoId",
                principalTable: "Productos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Productos_CategoriaProductos_CategoriaProductoId",
                table: "Productos",
                column: "CategoriaProductoId",
                principalTable: "CategoriaProductos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Productos_UnidadesMedida_UnidadMedidaId",
                table: "Productos",
                column: "UnidadMedidaId",
                principalTable: "UnidadesMedida",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UbicacionesAnaquel_ZonasAlmacen_ZonaAlmacenId",
                table: "UbicacionesAnaquel",
                column: "ZonaAlmacenId",
                principalTable: "ZonasAlmacen",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ZonasAlmacen_Almacenes_AlmacenId",
                table: "ZonasAlmacen",
                column: "AlmacenId",
                principalTable: "Almacenes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
