using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class IncorporarProgramacionPagos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProgramacionPago",
                columns: table => new
                {
                    ProgramacionPagoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FechaProgramacion = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaPropuestaPago = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<short>(type: "smallint", maxLength: 30, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramacionPago", x => x.ProgramacionPagoId);
                    table.CheckConstraint("CK_ProgramacionPago_ImporteTotal", "[ImporteTotal] > 0");
                    table.ForeignKey(
                        name: "FK_ProgramacionPago_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AutorizacionPago",
                columns: table => new
                {
                    AutorizacionPagoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgramacionPagoId = table.Column<long>(type: "bigint", nullable: false),
                    UsuarioAutorizadorId = table.Column<int>(type: "int", nullable: false),
                    NivelAutorizacion = table.Column<short>(type: "smallint", nullable: false),
                    Decision = table.Column<short>(type: "smallint", nullable: false),
                    FechaDecision = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Comentario = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutorizacionPago", x => x.AutorizacionPagoId);
                    table.ForeignKey(
                        name: "FK_AutorizacionPago_ProgramacionPago_ProgramacionPagoId",
                        column: x => x.ProgramacionPagoId,
                        principalTable: "ProgramacionPago",
                        principalColumn: "ProgramacionPagoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AutorizacionPago_Usuario_UsuarioAutorizadorId",
                        column: x => x.UsuarioAutorizadorId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrdenPago",
                columns: table => new
                {
                    OrdenPagoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgramacionPagoId = table.Column<long>(type: "bigint", nullable: false),
                    CodigoOrden = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CuentaBancariaOrigenId = table.Column<int>(type: "int", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaEnvio = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReferenciaEnvio = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    UsuarioEjecutorId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrdenPago", x => x.OrdenPagoId);
                    table.CheckConstraint("CK_OrdenPago_Importe", "[Importe] > 0");
                    table.ForeignKey(
                        name: "FK_OrdenPago_CuentaBancaria_CuentaBancariaOrigenId",
                        column: x => x.CuentaBancariaOrigenId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenPago_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenPago_ProgramacionPago_ProgramacionPagoId",
                        column: x => x.ProgramacionPagoId,
                        principalTable: "ProgramacionPago",
                        principalColumn: "ProgramacionPagoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrdenPago_Usuario_UsuarioEjecutorId",
                        column: x => x.UsuarioEjecutorId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgramacionPagoDetalle",
                columns: table => new
                {
                    ProgramacionPagoDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgramacionPagoId = table.Column<long>(type: "bigint", nullable: false),
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false),
                    CuotaCuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false),
                    ImporteProgramado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Prioridad = table.Column<short>(type: "smallint", nullable: false),
                    DescuentoProntoPago = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramacionPagoDetalle", x => x.ProgramacionPagoDetalleId);
                    table.CheckConstraint("CK_ProgramacionPagoDetalle_Descuento", "[DescuentoProntoPago] >= 0");
                    table.CheckConstraint("CK_ProgramacionPagoDetalle_Importe", "[ImporteProgramado] > 0");
                    table.ForeignKey(
                        name: "FK_ProgramacionPagoDetalle_CuentaPorPagar_CuentaPorPagarId",
                        column: x => x.CuentaPorPagarId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramacionPagoDetalle_CuotaCuentaPorPagar_CuotaCuentaPorPagarId",
                        column: x => x.CuotaCuentaPorPagarId,
                        principalTable: "CuotaCuentaPorPagar",
                        principalColumn: "CuotaCuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramacionPagoDetalle_ProgramacionPago_ProgramacionPagoId",
                        column: x => x.ProgramacionPagoId,
                        principalTable: "ProgramacionPago",
                        principalColumn: "ProgramacionPagoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PagoProveedor",
                columns: table => new
                {
                    PagoProveedorId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenPagoId = table.Column<long>(type: "bigint", nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    FechaPago = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ImporteConfirmado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReferenciaBancaria = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagoProveedor", x => x.PagoProveedorId);
                    table.CheckConstraint("CK_PagoProveedor_ImporteConfirmado", "[ImporteConfirmado] > 0");
                    table.ForeignKey(
                        name: "FK_PagoProveedor_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagoProveedor_OrdenPago_OrdenPagoId",
                        column: x => x.OrdenPagoId,
                        principalTable: "OrdenPago",
                        principalColumn: "OrdenPagoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PagoProveedor_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RespuestaBancaria",
                columns: table => new
                {
                    RespuestaBancariaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrdenPagoId = table.Column<long>(type: "bigint", nullable: false),
                    ReferenciaBancaria = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FechaRespuesta = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Resultado = table.Column<short>(type: "smallint", nullable: false),
                    CodigoRespuesta = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MensajeRespuesta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImporteConfirmado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RespuestaBancaria", x => x.RespuestaBancariaId);
                    table.CheckConstraint("CK_RespuestaBancaria_Importe", "[ImporteConfirmado] >= 0");
                    table.ForeignKey(
                        name: "FK_RespuestaBancaria_OrdenPago_OrdenPagoId",
                        column: x => x.OrdenPagoId,
                        principalTable: "OrdenPago",
                        principalColumn: "OrdenPagoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AplicacionPago",
                columns: table => new
                {
                    AplicacionPagoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PagoProveedorId = table.Column<long>(type: "bigint", nullable: false),
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false),
                    ImporteAplicado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPosterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TipoAplicacion = table.Column<short>(type: "smallint", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicacionPago", x => x.AplicacionPagoId);
                    table.CheckConstraint("CK_AplicacionPago_Importe", "[ImporteAplicado] > 0");
                    table.CheckConstraint("CK_AplicacionPago_Saldos", "[SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
                    table.ForeignKey(
                        name: "FK_AplicacionPago_CuentaPorPagar_CuentaPorPagarId",
                        column: x => x.CuentaPorPagarId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionPago_PagoProveedor_PagoProveedorId",
                        column: x => x.PagoProveedorId,
                        principalTable: "PagoProveedor",
                        principalColumn: "PagoProveedorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionPago_CuentaPorPagarId",
                table: "AplicacionPago",
                column: "CuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionPago_PagoProveedorId",
                table: "AplicacionPago",
                column: "PagoProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionPago_ProgramacionPagoId_NivelAutorizacion",
                table: "AutorizacionPago",
                columns: new[] { "ProgramacionPagoId", "NivelAutorizacion" });

            migrationBuilder.CreateIndex(
                name: "IX_AutorizacionPago_UsuarioAutorizadorId",
                table: "AutorizacionPago",
                column: "UsuarioAutorizadorId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenPago_CodigoOrden",
                table: "OrdenPago",
                column: "CodigoOrden",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrdenPago_CuentaBancariaOrigenId",
                table: "OrdenPago",
                column: "CuentaBancariaOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenPago_MonedaCodigo",
                table: "OrdenPago",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenPago_ProgramacionPagoId",
                table: "OrdenPago",
                column: "ProgramacionPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_OrdenPago_UsuarioEjecutorId",
                table: "OrdenPago",
                column: "UsuarioEjecutorId");

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_MonedaCodigo",
                table: "PagoProveedor",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_OrdenPagoId",
                table: "PagoProveedor",
                column: "OrdenPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_PagoProveedor_ProveedorId",
                table: "PagoProveedor",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionPago_Codigo",
                table: "ProgramacionPago",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionPago_Estado_FechaPropuestaPago",
                table: "ProgramacionPago",
                columns: new[] { "Estado", "FechaPropuestaPago" });

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionPago_MonedaCodigo",
                table: "ProgramacionPago",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionPagoDetalle_CuentaPorPagarId",
                table: "ProgramacionPagoDetalle",
                column: "CuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionPagoDetalle_CuotaCuentaPorPagarId",
                table: "ProgramacionPagoDetalle",
                column: "CuotaCuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionPagoDetalle_ProgramacionPagoId",
                table: "ProgramacionPagoDetalle",
                column: "ProgramacionPagoId");

            migrationBuilder.CreateIndex(
                name: "IX_RespuestaBancaria_OrdenPagoId_FechaRespuesta",
                table: "RespuestaBancaria",
                columns: new[] { "OrdenPagoId", "FechaRespuesta" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacionPago");

            migrationBuilder.DropTable(
                name: "AutorizacionPago");

            migrationBuilder.DropTable(
                name: "ProgramacionPagoDetalle");

            migrationBuilder.DropTable(
                name: "RespuestaBancaria");

            migrationBuilder.DropTable(
                name: "PagoProveedor");

            migrationBuilder.DropTable(
                name: "OrdenPago");

            migrationBuilder.DropTable(
                name: "ProgramacionPago");
        }
    }
}
