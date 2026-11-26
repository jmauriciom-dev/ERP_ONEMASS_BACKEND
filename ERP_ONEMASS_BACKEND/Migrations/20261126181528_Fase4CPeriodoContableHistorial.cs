using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase4CPeriodoContableHistorial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PeriodoContableHistorial",
                columns: table => new
                {
                    PeriodoContableHistorialId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PeriodoContableId = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<short>(type: "smallint", nullable: false),
                    EstadoNuevo = table.Column<short>(type: "smallint", nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaEvento = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PeriodoContableHistorial", x => x.PeriodoContableHistorialId);
                    table.ForeignKey(
                        name: "FK_PeriodoContableHistorial_PeriodoContable_PeriodoContableId",
                        column: x => x.PeriodoContableId,
                        principalTable: "PeriodoContable",
                        principalColumn: "PeriodoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PeriodoContableHistorial_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContableHistorial_Periodo_Fecha",
                table: "PeriodoContableHistorial",
                columns: new[] { "PeriodoContableId", "FechaEvento" });

            migrationBuilder.CreateIndex(
                name: "IX_PeriodoContableHistorial_UsuarioId",
                table: "PeriodoContableHistorial",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PeriodoContableHistorial");
        }
    }
}
