using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase5ELibrosElectronicosPleSire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionLibroElectronico",
                columns: table => new
                {
                    ConfiguracionLibroElectronicoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RucEmpresa = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    RazonSocialEmpresa = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Sistema = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CodigoLibro = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    NombreLibro = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    VersionEstructura = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CatalogosSunatUtilizados = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CodigoOportunidad = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    IndicadorOperaciones = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    IndicadorMoneda = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    CodigoPlanContable = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    RutaOficialReferencia = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_ConfiguracionLibroElectronico", x => x.ConfiguracionLibroElectronicoId);
                    table.CheckConstraint("CK_ConfigLibro_Ruc", "LEN([RucEmpresa]) = 11");
                    table.CheckConstraint("CK_ConfigLibro_Sistema", "[Sistema] IN ('PLE', 'SIRE')");
                });

            migrationBuilder.CreateTable(
                name: "GeneracionLibroElectronico",
                columns: table => new
                {
                    GeneracionLibroElectronicoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ConfiguracionLibroElectronicoId = table.Column<int>(type: "int", nullable: false),
                    Sistema = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CodigoLibro = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Periodo = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    NumeroVersion = table.Column<int>(type: "int", nullable: false),
                    NombreArchivoOficial = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Codificacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Delimitador = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    ContenidoTxt = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    NumeroRegistros = table.Column<int>(type: "int", nullable: false),
                    TotalBaseODebe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalIgvOHaber = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalImporte = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CantidadErroresBloqueantes = table.Column<int>(type: "int", nullable: false),
                    CantidadAdvertencias = table.Column<int>(type: "int", nullable: false),
                    Conciliado = table.Column<bool>(type: "bit", nullable: false),
                    ResumenConciliacionJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ValidadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaValidacionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneracionLibroElectronico", x => x.GeneracionLibroElectronicoId);
                    table.CheckConstraint("CK_GenLibro_Mes", "[Mes] >= 1 AND [Mes] <= 12");
                    table.CheckConstraint("CK_GenLibro_Registros", "[NumeroRegistros] >= 0");
                    table.CheckConstraint("CK_GenLibro_Version", "[NumeroVersion] >= 1");
                    table.ForeignKey(
                        name: "FK_GeneracionLibroElectronico_ConfiguracionLibroElectronico_ConfiguracionLibroElectronicoId",
                        column: x => x.ConfiguracionLibroElectronicoId,
                        principalTable: "ConfiguracionLibroElectronico",
                        principalColumn: "ConfiguracionLibroElectronicoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "GeneracionLibroElectronicoObservacion",
                columns: table => new
                {
                    GeneracionLibroElectronicoObservacionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GeneracionLibroElectronicoId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroFila = table.Column<int>(type: "int", nullable: false),
                    Campo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    ValorActual = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CodigoRegla = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Severidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GeneracionLibroElectronicoObservacion", x => x.GeneracionLibroElectronicoObservacionId);
                    table.ForeignKey(
                        name: "FK_GeneracionLibroElectronicoObservacion_GeneracionLibroElectronico_GeneracionLibroElectronicoId",
                        column: x => x.GeneracionLibroElectronicoId,
                        principalTable: "GeneracionLibroElectronico",
                        principalColumn: "GeneracionLibroElectronicoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "UX_ConfigLibro_Ruc_Sistema_Codigo_Activa",
                table: "ConfiguracionLibroElectronico",
                columns: new[] { "RucEmpresa", "Sistema", "CodigoLibro" },
                unique: true,
                filter: "[Habilitado] = 1 AND [Activo] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_GeneracionLibro_Periodo_Sistema",
                table: "GeneracionLibroElectronico",
                columns: new[] { "Anio", "Mes", "Sistema" });

            migrationBuilder.CreateIndex(
                name: "IX_GeneracionLibroElectronico_ConfiguracionLibroElectronicoId",
                table: "GeneracionLibroElectronico",
                column: "ConfiguracionLibroElectronicoId");

            migrationBuilder.CreateIndex(
                name: "UX_GeneracionLibro_Codigo",
                table: "GeneracionLibroElectronico",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_GeneracionLibro_Libro_Periodo_Version",
                table: "GeneracionLibroElectronico",
                columns: new[] { "CodigoLibro", "Anio", "Mes", "NumeroVersion" },
                unique: true,
                filter: "[Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_GenLibroObs_Gen_Severidad",
                table: "GeneracionLibroElectronicoObservacion",
                columns: new[] { "GeneracionLibroElectronicoId", "Severidad" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GeneracionLibroElectronicoObservacion");

            migrationBuilder.DropTable(
                name: "GeneracionLibroElectronico");

            migrationBuilder.DropTable(
                name: "ConfiguracionLibroElectronico");
        }
    }
}
