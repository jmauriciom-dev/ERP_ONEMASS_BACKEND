using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class SeguridadRolesSesiones_Dylan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Rol",
                columns: table => new
                {
                    RolId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rol", x => x.RolId);
                });

            migrationBuilder.CreateTable(
                name: "SesionUsuario",
                columns: table => new
                {
                    SesionUsuarioId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    CreadaUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiraUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RevocadaUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SesionUsuario", x => x.SesionUsuarioId);
                    table.ForeignKey(
                        name: "FK_SesionUsuario_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioRol",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    RolId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioRol", x => new { x.UsuarioId, x.RolId });
                    table.ForeignKey(
                        name: "FK_UsuarioRol_Rol_RolId",
                        column: x => x.RolId,
                        principalTable: "Rol",
                        principalColumn: "RolId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UsuarioRol_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Rol",
                columns: new[] { "RolId", "Activo", "Codigo", "Nombre" },
                values: new object[,]
                {
                    { 1, true, "SOLICITANTE_AREA", "Solicitante de área" },
                    { 2, true, "JEFATURA_AREA", "Jefatura de área" },
                    { 3, true, "ANALISTA_COMPRAS", "Analista de Compras" },
                    { 4, true, "COMITE_COMPRAS", "Comité de Compras" },
                    { 5, true, "GESTOR_MAESTROS", "Gestor de datos maestros" },
                    { 6, true, "OPERADOR_RECEPCION", "Operador de recepción" },
                    { 7, true, "INSPECTOR_CALIDAD", "Inspector de calidad" },
                    { 8, true, "CONTROL_INVENTARIO", "Control de inventario" },
                    { 9, true, "CONTROL_PATRIMONIAL", "Control patrimonial" },
                    { 10, true, "OPERADOR_TIENDA", "Operador de tienda" },
                    { 11, true, "COORDINADOR_DISTRIBUCION", "Coordinador de distribución" },
                    { 12, true, "OPERARIO_CEDI", "Operario de CEDI" },
                    { 13, true, "CONDUCTOR", "Conductor / transporte" },
                    { 14, true, "ANALISTA_PLANEAMIENTO", "Analista de planeamiento" },
                    { 15, true, "ANALISTA_CXP", "Analista de Cuentas por Pagar" },
                    { 16, true, "PROGRAMADOR_PAGOS", "Programador de pagos" },
                    { 17, true, "AUTORIZADOR_PAGOS", "Autorizador de pagos" },
                    { 18, true, "EJECUTOR_TESORERIA", "Ejecutor de Tesorería" },
                    { 19, true, "CONTADOR", "Contador" },
                    { 20, true, "VENDEDOR_CAJERO", "Vendedor / cajero" },
                    { 21, true, "ATENCION_CLIENTE", "Atención al cliente" },
                    { 22, true, "ADMIN_ERP", "Administrador ERP" },
                    { 23, true, "AUDITOR", "Auditor" },
                    { 24, true, "GERENCIA", "Gerencia" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rol_Codigo",
                table: "Rol",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SesionUsuario_TokenHash",
                table: "SesionUsuario",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SesionUsuario_UsuarioId_ExpiraUtc",
                table: "SesionUsuario",
                columns: new[] { "UsuarioId", "ExpiraUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRol_RolId",
                table: "UsuarioRol",
                column: "RolId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SesionUsuario");

            migrationBuilder.DropTable(
                name: "UsuarioRol");

            migrationBuilder.DropTable(
                name: "Rol");
        }
    }
}
