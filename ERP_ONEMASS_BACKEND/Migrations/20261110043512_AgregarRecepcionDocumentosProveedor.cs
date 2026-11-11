using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class AgregarRecepcionDocumentosProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentoProveedorRecibido",
                columns: table => new
                {
                    DocumentoProveedorRecibidoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProveedorId = table.Column<int>(type: "int", nullable: true),
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: true),
                    FechaRecepcionUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CanalRecepcion = table.Column<short>(type: "smallint", nullable: false),
                    NombreArchivoOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    NombreArchivoAlmacenado = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    RutaAlmacenamientoXml = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RutaAlmacenamientoPdf = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RutaAlmacenamientoCdr = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TipoContenido = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    HashSha256 = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    EstadoProcesamiento = table.Column<short>(type: "smallint", nullable: false),
                    MensajeError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IdentificadorExterno = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaInicioProcesamientoUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaFinProcesamientoUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NumeroIntentosProcesamiento = table.Column<int>(type: "int", nullable: false),
                    RecibidoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentoProveedorRecibido", x => x.DocumentoProveedorRecibidoId);
                    table.CheckConstraint("CK_DocumentoProveedor_Intentos", "[NumeroIntentosProcesamiento] >= 0");
                    table.CheckConstraint("CK_DocumentoProveedor_Tamano", "[TamanoBytes] > 0");
                    table.ForeignKey(
                        name: "FK_DocumentoProveedorRecibido_ComprobantesProveedor_ComprobanteProveedorId",
                        column: x => x.ComprobanteProveedorId,
                        principalTable: "ComprobantesProveedor",
                        principalColumn: "ComprobanteProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentoProveedorRecibido_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoProveedorRecibido_ComprobanteProveedorId",
                table: "DocumentoProveedorRecibido",
                column: "ComprobanteProveedorId",
                unique: true,
                filter: "[ComprobanteProveedorId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoProveedorRecibido_EstadoProcesamiento_FechaRecepcionUtc",
                table: "DocumentoProveedorRecibido",
                columns: new[] { "EstadoProcesamiento", "FechaRecepcionUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoProveedorRecibido_HashSha256",
                table: "DocumentoProveedorRecibido",
                column: "HashSha256",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoProveedorRecibido_IdempotencyKey",
                table: "DocumentoProveedorRecibido",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoProveedorRecibido_ProveedorId",
                table: "DocumentoProveedorRecibido",
                column: "ProveedorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentoProveedorRecibido");
        }
    }
}
