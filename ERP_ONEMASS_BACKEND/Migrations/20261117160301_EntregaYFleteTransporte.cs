using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class EntregaYFleteTransporte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EvidenciaEntregaTransporte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecepcionTiendaId = table.Column<long>(type: "bigint", nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    TipoContenido = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Contenido = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    TamanoBytes = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvidenciaEntregaTransporte", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvidenciaEntregaTransporte_RecepcionTienda_RecepcionTiendaId",
                        column: x => x.RecepcionTiendaId,
                        principalTable: "RecepcionTienda",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FleteTransporte",
                columns: table => new
                {
                    IdProgramacionTransporte = table.Column<int>(type: "int", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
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
                    table.PrimaryKey("PK_FleteTransporte", x => x.IdProgramacionTransporte);
                    table.ForeignKey(
                        name: "FK_FleteTransporte_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FleteTransporte_ProgramacionTransporte_IdProgramacionTransporte",
                        column: x => x.IdProgramacionTransporte,
                        principalTable: "ProgramacionTransporte",
                        principalColumn: "IdProgramacionTransporte",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvidenciaEntregaTransporte_RecepcionTiendaId",
                table: "EvidenciaEntregaTransporte",
                column: "RecepcionTiendaId");

            migrationBuilder.CreateIndex(
                name: "IX_FleteTransporte_MonedaCodigo",
                table: "FleteTransporte",
                column: "MonedaCodigo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvidenciaEntregaTransporte");

            migrationBuilder.DropTable(
                name: "FleteTransporte");
        }
    }
}
