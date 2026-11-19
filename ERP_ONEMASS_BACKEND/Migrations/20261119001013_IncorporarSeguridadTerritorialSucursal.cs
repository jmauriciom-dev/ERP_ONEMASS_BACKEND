using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class IncorporarSeguridadTerritorialSucursal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UsuarioSucursal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    EsPrincipal = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    PuedeConsultar = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    PuedeOperar = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    FechaInicio = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioSucursal", x => x.Id);
                    table.CheckConstraint("CK_UsuarioSucursal_Permisos", "[PuedeOperar] = 0 OR [PuedeConsultar] = 1");
                    table.CheckConstraint("CK_UsuarioSucursal_Principal", "[EsPrincipal] = 0 OR [PuedeConsultar] = 1");
                    table.CheckConstraint("CK_UsuarioSucursal_Vigencia", "[FechaFin] IS NULL OR [FechaFin] >= [FechaInicio]");
                    table.ForeignKey(
                        name: "FK_UsuarioSucursal_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioSucursal_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioSucursal_SucursalId_Habilitado",
                table: "UsuarioSucursal",
                columns: new[] { "SucursalId", "Habilitado" });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioSucursal_UsuarioId_PrincipalUnica",
                table: "UsuarioSucursal",
                column: "UsuarioId",
                unique: true,
                filter: "[EsPrincipal] = 1 AND [Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioSucursal_UsuarioId_SucursalId",
                table: "UsuarioSucursal",
                columns: new[] { "UsuarioId", "SucursalId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UsuarioSucursal");
        }
    }
}
