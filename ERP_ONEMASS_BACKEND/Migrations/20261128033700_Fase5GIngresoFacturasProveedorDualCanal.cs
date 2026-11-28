using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase5GIngresoFacturasProveedorDualCanal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AdjuntadoCdrPorUsuarioId",
                table: "DocumentoProveedorRecibido",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoRespuestaCdr",
                table: "DocumentoProveedorRecibido",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContenidoCdr",
                table: "DocumentoProveedorRecibido",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ContieneFirmaDigital",
                table: "DocumentoProveedorRecibido",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "DescripcionRespuestaCdr",
                table: "DocumentoProveedorRecibido",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EstadoFirmaDigital",
                table: "DocumentoProveedorRecibido",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "NO_EVALUADA");

            migrationBuilder.AddColumn<string>(
                name: "EstadoSunatCdr",
                table: "DocumentoProveedorRecibido",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: false,
                defaultValue: "SIN_EVIDENCIA_CDR");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaAdjuntoCdrUtc",
                table: "DocumentoProveedorRecibido",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HashSha256Cdr",
                table: "DocumentoProveedorRecibido",
                type: "varchar(64)",
                unicode: false,
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NombreArchivoCdr",
                table: "DocumentoProveedorRecibido",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "OrdenCompraPropuestaId",
                table: "DocumentoProveedorRecibido",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "RecepcionPropuestaId",
                table: "DocumentoProveedorRecibido",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SucursalPropuestaId",
                table: "DocumentoProveedorRecibido",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "TamanoBytesCdr",
                table: "DocumentoProveedorRecibido",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CanalOrigen",
                table: "ComprobantesProveedor",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "XML");

            migrationBuilder.AddColumn<decimal>(
                name: "DescuentoTotal",
                table: "ComprobantesProveedor",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "EsDocumentoSimulado",
                table: "ComprobantesProveedor",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SucursalId",
                table: "ComprobantesProveedor",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TipoCambio",
                table: "ComprobantesProveedor",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.CreateTable(
                name: "SimulacionesIngresoFacturaProveedor",
                columns: table => new
                {
                    SimulacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CanalOrigen = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EsDocumentoSimulado = table.Column<bool>(type: "bit", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: true),
                    ProveedorId = table.Column<int>(type: "int", nullable: true),
                    RucEmisor = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    TipoComprobanteCodigo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Serie = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MonedaCodigo = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DescuentoTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Impuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OrdenCompraId = table.Column<long>(type: "bigint", nullable: true),
                    RecepcionIdsCsv = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PayloadNormalizadoJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ResultadoSimulacionJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HashIntegridad = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    PuedeConfirmar = table.Column<bool>(type: "bit", nullable: false),
                    DuplicadoPorHash = table.Column<bool>(type: "bit", nullable: false),
                    DuplicadoPorSerieNumero = table.Column<bool>(type: "bit", nullable: false),
                    NombreArchivoXml = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    ContenidoXmlOriginal = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TamanoBytesXml = table.Column<long>(type: "bigint", nullable: true),
                    HashSha256Xml = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    ContieneFirmaDigital = table.Column<bool>(type: "bit", nullable: false),
                    EstadoFirmaDigital = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NombreArchivoCdr = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    ContenidoCdrOriginal = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TamanoBytesCdr = table.Column<long>(type: "bigint", nullable: true),
                    HashSha256Cdr = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: true),
                    CodigoRespuestaCdr = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    DescripcionRespuestaCdr = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EstadoSunatCdr = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IdempotencyKeyConfirmacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: true),
                    DocumentoProveedorRecibidoId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacionUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiraEnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaConfirmacionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SimulacionesIngresoFacturaProveedor", x => x.SimulacionId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ComprobantesProveedor_SucursalId",
                table: "ComprobantesProveedor",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "IX_SimulacionesIngresoFacturaProveedor_UsuarioId_Estado_ExpiraEnUtc",
                table: "SimulacionesIngresoFacturaProveedor",
                columns: new[] { "UsuarioId", "Estado", "ExpiraEnUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SimulacionesIngresoFacturaProveedor_UsuarioId_IdempotencyKeyConfirmacion",
                table: "SimulacionesIngresoFacturaProveedor",
                columns: new[] { "UsuarioId", "IdempotencyKeyConfirmacion" },
                unique: true,
                filter: "[IdempotencyKeyConfirmacion] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_ComprobantesProveedor_Sucursal_SucursalId",
                table: "ComprobantesProveedor",
                column: "SucursalId",
                principalTable: "Sucursal",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ComprobantesProveedor_Sucursal_SucursalId",
                table: "ComprobantesProveedor");

            migrationBuilder.DropTable(
                name: "SimulacionesIngresoFacturaProveedor");

            migrationBuilder.DropIndex(
                name: "IX_ComprobantesProveedor_SucursalId",
                table: "ComprobantesProveedor");

            migrationBuilder.DropColumn(
                name: "AdjuntadoCdrPorUsuarioId",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "CodigoRespuestaCdr",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "ContenidoCdr",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "ContieneFirmaDigital",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "DescripcionRespuestaCdr",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "EstadoFirmaDigital",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "EstadoSunatCdr",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "FechaAdjuntoCdrUtc",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "HashSha256Cdr",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "NombreArchivoCdr",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "OrdenCompraPropuestaId",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "RecepcionPropuestaId",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "SucursalPropuestaId",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "TamanoBytesCdr",
                table: "DocumentoProveedorRecibido");

            migrationBuilder.DropColumn(
                name: "CanalOrigen",
                table: "ComprobantesProveedor");

            migrationBuilder.DropColumn(
                name: "DescuentoTotal",
                table: "ComprobantesProveedor");

            migrationBuilder.DropColumn(
                name: "EsDocumentoSimulado",
                table: "ComprobantesProveedor");

            migrationBuilder.DropColumn(
                name: "SucursalId",
                table: "ComprobantesProveedor");

            migrationBuilder.DropColumn(
                name: "TipoCambio",
                table: "ComprobantesProveedor");
        }
    }
}
