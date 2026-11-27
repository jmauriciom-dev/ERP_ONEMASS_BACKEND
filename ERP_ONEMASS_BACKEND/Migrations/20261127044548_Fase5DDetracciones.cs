using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase5DDetracciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParametrizacionDetraccion",
                columns: table => new
                {
                    ParametrizacionDetraccionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoBienServicioSunat = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Porcentaje = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ImporteMinimoSoles = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BaseCalculo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RedondearAEntero = table.Column<bool>(type: "bit", nullable: false),
                    CuentaDetraccionPorCobrarId = table.Column<int>(type: "int", nullable: false),
                    CuentaDetraccionPorPagarId = table.Column<int>(type: "int", nullable: false),
                    CuentaBancariaDetraccionesId = table.Column<int>(type: "int", nullable: false),
                    FechaInicioVigencia = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFinVigencia = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("PK_ParametrizacionDetraccion", x => x.ParametrizacionDetraccionId);
                    table.CheckConstraint("CK_ParamDetraccion_Base", "[BaseCalculo] IN ('IMPORTE_TOTAL', 'BASE_IMPONIBLE')");
                    table.CheckConstraint("CK_ParamDetraccion_Minimo", "[ImporteMinimoSoles] >= 0");
                    table.CheckConstraint("CK_ParamDetraccion_Pct", "[Porcentaje] > 0 AND [Porcentaje] <= 100");
                    table.CheckConstraint("CK_ParamDetraccion_Vigencia", "[FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]");
                    table.ForeignKey(
                        name: "FK_ParametrizacionDetraccion_CuentaBancaria_CuentaBancariaDetraccionesId",
                        column: x => x.CuentaBancariaDetraccionesId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionDetraccion_CuentaContable_CuentaDetraccionPorCobrarId",
                        column: x => x.CuentaDetraccionPorCobrarId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionDetraccion_CuentaContable_CuentaDetraccionPorPagarId",
                        column: x => x.CuentaDetraccionPorPagarId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OperacionDetraccion",
                columns: table => new
                {
                    OperacionDetraccionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ambito = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ParametrizacionDetraccionId = table.Column<int>(type: "int", nullable: false),
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: true),
                    ComprobanteVentaId = table.Column<long>(type: "bigint", nullable: true),
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: true),
                    CuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: true),
                    ProveedorId = table.Column<int>(type: "int", nullable: true),
                    ClienteId = table.Column<int>(type: "int", nullable: true),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    PeriodoTributario = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    FechaOperacion = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaDocumento = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    BaseCalculoTipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BaseCalculoSoles = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PorcentajeAplicado = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    ImporteDetraccion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteAplicado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendienteAplicar = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    NumeroConstancia = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    NumeroOperacionBancaria = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FechaDeposito = table.Column<DateOnly>(type: "date", nullable: true),
                    EntidadBancariaId = table.Column<int>(type: "int", nullable: true),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: true),
                    AsientoReversionId = table.Column<long>(type: "bigint", nullable: true),
                    FechaReversionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoReversion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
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
                    table.PrimaryKey("PK_OperacionDetraccion", x => x.OperacionDetraccionId);
                    table.CheckConstraint("CK_OpDetraccion_Ambito", "[Ambito] IN ('COMPRA', 'VENTA')");
                    table.CheckConstraint("CK_OpDetraccion_Importes", "[BaseCalculoSoles] > 0 AND [PorcentajeAplicado] > 0 AND [ImporteDetraccion] > 0 AND [ImporteAplicado] >= 0 AND [SaldoPendienteAplicar] >= 0");
                    table.CheckConstraint("CK_OpDetraccion_TipoCambio", "[TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_AsientoContable_AsientoReversionId",
                        column: x => x.AsientoReversionId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_Cliente_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Cliente",
                        principalColumn: "ClienteId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_ComprobanteVenta_ComprobanteVentaId",
                        column: x => x.ComprobanteVentaId,
                        principalTable: "ComprobanteVenta",
                        principalColumn: "ComprobanteVentaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_ComprobantesProveedor_ComprobanteProveedorId",
                        column: x => x.ComprobanteProveedorId,
                        principalTable: "ComprobantesProveedor",
                        principalColumn: "ComprobanteProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_CuentaPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentaPorCobrar",
                        principalColumn: "CuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_CuentaPorPagar_CuentaPorPagarId",
                        column: x => x.CuentaPorPagarId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_EntidadBancaria_EntidadBancariaId",
                        column: x => x.EntidadBancariaId,
                        principalTable: "EntidadBancaria",
                        principalColumn: "EntidadBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_ParametrizacionDetraccion_ParametrizacionDetraccionId",
                        column: x => x.ParametrizacionDetraccionId,
                        principalTable: "ParametrizacionDetraccion",
                        principalColumn: "ParametrizacionDetraccionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OperacionDetraccion_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AplicacionDetraccion",
                columns: table => new
                {
                    AplicacionDetraccionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OperacionDetraccionId = table.Column<long>(type: "bigint", nullable: false),
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: true),
                    CuotaCuentaPorPagarId = table.Column<long>(type: "bigint", nullable: true),
                    CuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: true),
                    CuotaCuentaPorCobrarId = table.Column<long>(type: "bigint", nullable: true),
                    FechaAplicacion = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteAplicadoSoles = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteAplicadoDocumento = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPosterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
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
                    table.PrimaryKey("PK_AplicacionDetraccion", x => x.AplicacionDetraccionId);
                    table.CheckConstraint("CK_AppDetraccion_Importes", "[ImporteAplicadoSoles] > 0 AND [ImporteAplicadoDocumento] > 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
                    table.ForeignKey(
                        name: "FK_AplicacionDetraccion_CuentaPorCobrar_CuentaPorCobrarId",
                        column: x => x.CuentaPorCobrarId,
                        principalTable: "CuentaPorCobrar",
                        principalColumn: "CuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionDetraccion_CuentaPorPagar_CuentaPorPagarId",
                        column: x => x.CuentaPorPagarId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionDetraccion_CuotaCuentaPorCobrar_CuotaCuentaPorCobrarId",
                        column: x => x.CuotaCuentaPorCobrarId,
                        principalTable: "CuotaCuentaPorCobrar",
                        principalColumn: "CuotaCuentaPorCobrarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionDetraccion_CuotaCuentaPorPagar_CuotaCuentaPorPagarId",
                        column: x => x.CuotaCuentaPorPagarId,
                        principalTable: "CuotaCuentaPorPagar",
                        principalColumn: "CuotaCuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionDetraccion_OperacionDetraccion_OperacionDetraccionId",
                        column: x => x.OperacionDetraccionId,
                        principalTable: "OperacionDetraccion",
                        principalColumn: "OperacionDetraccionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionDetraccion_CuentaPorCobrarId",
                table: "AplicacionDetraccion",
                column: "CuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionDetraccion_CuentaPorPagarId",
                table: "AplicacionDetraccion",
                column: "CuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionDetraccion_CuotaCuentaPorCobrarId",
                table: "AplicacionDetraccion",
                column: "CuotaCuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionDetraccion_CuotaCuentaPorPagarId",
                table: "AplicacionDetraccion",
                column: "CuotaCuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_AppDetraccion_Op_Estado",
                table: "AplicacionDetraccion",
                columns: new[] { "OperacionDetraccionId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_OpDetraccion_Periodo_Estado_Sucursal",
                table: "OperacionDetraccion",
                columns: new[] { "PeriodoTributario", "Estado", "SucursalId" });

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_AsientoContableId",
                table: "OperacionDetraccion",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_AsientoReversionId",
                table: "OperacionDetraccion",
                column: "AsientoReversionId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_ClienteId",
                table: "OperacionDetraccion",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_CuentaBancariaId",
                table: "OperacionDetraccion",
                column: "CuentaBancariaId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_CuentaPorCobrarId",
                table: "OperacionDetraccion",
                column: "CuentaPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_CuentaPorPagarId",
                table: "OperacionDetraccion",
                column: "CuentaPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_EntidadBancariaId",
                table: "OperacionDetraccion",
                column: "EntidadBancariaId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_ParametrizacionDetraccionId",
                table: "OperacionDetraccion",
                column: "ParametrizacionDetraccionId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_ProveedorId",
                table: "OperacionDetraccion",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_OperacionDetraccion_SucursalId",
                table: "OperacionDetraccion",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_OperacionDetraccion_Codigo",
                table: "OperacionDetraccion",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_OperacionDetraccion_Compra_Activa",
                table: "OperacionDetraccion",
                column: "ComprobanteProveedorId",
                unique: true,
                filter: "[Habilitado] = 1 AND [ComprobanteProveedorId] IS NOT NULL AND [Estado] <> 'ANULADA'");

            migrationBuilder.CreateIndex(
                name: "UX_OperacionDetraccion_Constancia_Activa",
                table: "OperacionDetraccion",
                column: "NumeroConstancia",
                unique: true,
                filter: "[Habilitado] = 1 AND [NumeroConstancia] IS NOT NULL AND [Estado] <> 'ANULADA'");

            migrationBuilder.CreateIndex(
                name: "UX_OperacionDetraccion_Venta_Activa",
                table: "OperacionDetraccion",
                column: "ComprobanteVentaId",
                unique: true,
                filter: "[Habilitado] = 1 AND [ComprobanteVentaId] IS NOT NULL AND [Estado] <> 'ANULADA'");

            migrationBuilder.CreateIndex(
                name: "IX_ParamDetraccion_Codigo_Vigencia",
                table: "ParametrizacionDetraccion",
                columns: new[] { "CodigoBienServicioSunat", "Activo", "Habilitado", "FechaInicioVigencia" });

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionDetraccion_CuentaBancariaDetraccionesId",
                table: "ParametrizacionDetraccion",
                column: "CuentaBancariaDetraccionesId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionDetraccion_CuentaDetraccionPorCobrarId",
                table: "ParametrizacionDetraccion",
                column: "CuentaDetraccionPorCobrarId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionDetraccion_CuentaDetraccionPorPagarId",
                table: "ParametrizacionDetraccion",
                column: "CuentaDetraccionPorPagarId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AplicacionDetraccion");

            migrationBuilder.DropTable(
                name: "OperacionDetraccion");

            migrationBuilder.DropTable(
                name: "ParametrizacionDetraccion");
        }
    }
}
