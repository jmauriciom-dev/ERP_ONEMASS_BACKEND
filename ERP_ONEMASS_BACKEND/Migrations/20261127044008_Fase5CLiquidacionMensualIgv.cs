using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase5CLiquidacionMensualIgv : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParametrizacionTributariaIgv",
                columns: table => new
                {
                    ParametrizacionTributariaIgvId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TasaIgvPorcentaje = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CuentaIgvDebitoFiscalId = table.Column<int>(type: "int", nullable: false),
                    CuentaIgvCreditoFiscalId = table.Column<int>(type: "int", nullable: false),
                    CuentaIgvPorPagarId = table.Column<int>(type: "int", nullable: false),
                    CuentaSaldoFavorIgvId = table.Column<int>(type: "int", nullable: false),
                    FechaInicioVigencia = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFinVigencia = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_ParametrizacionTributariaIgv", x => x.ParametrizacionTributariaIgvId);
                    table.CheckConstraint("CK_ParamIgv_Tasa", "[TasaIgvPorcentaje] >= 0 AND [TasaIgvPorcentaje] <= 100");
                    table.CheckConstraint("CK_ParamIgv_Vigencia", "[FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]");
                    table.ForeignKey(
                        name: "FK_ParametrizacionTributariaIgv_CuentaContable_CuentaIgvCreditoFiscalId",
                        column: x => x.CuentaIgvCreditoFiscalId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionTributariaIgv_CuentaContable_CuentaIgvDebitoFiscalId",
                        column: x => x.CuentaIgvDebitoFiscalId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionTributariaIgv_CuentaContable_CuentaIgvPorPagarId",
                        column: x => x.CuentaIgvPorPagarId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionTributariaIgv_CuentaContable_CuentaSaldoFavorIgvId",
                        column: x => x.CuentaSaldoFavorIgvId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LiquidacionMensualIgv",
                columns: table => new
                {
                    LiquidacionMensualIgvId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    Mes = table.Column<int>(type: "int", nullable: false),
                    Periodo = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: true),
                    ParametrizacionTributariaIgvId = table.Column<int>(type: "int", nullable: false),
                    TasaIgvAplicada = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    BaseImponibleVentas = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IgvDebitoFiscalVentas = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AjusteIgvNotasCreditoVentas = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AjusteIgvNotasDebitoVentas = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalIgvDebitoFiscalNeto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    BaseImponibleCompras = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IgvCreditoFiscalCompras = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AjusteIgvNotasCreditoCompras = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AjusteIgvNotasDebitoCompras = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalIgvCreditoFiscalNeto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoFavorPeriodoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreditoFiscalUtilizado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IgvPorPagarResultante = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoFavorResultante = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IgvContableNeto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiferenciaContabilidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CantidadDocumentosIncluidos = table.Column<int>(type: "int", nullable: false),
                    CantidadDocumentosObservados = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: true),
                    AsientoReversionId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCierreUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CerradoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaReaperturaUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReabiertoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    MotivoReapertura = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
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
                    table.PrimaryKey("PK_LiquidacionMensualIgv", x => x.LiquidacionMensualIgvId);
                    table.CheckConstraint("CK_LiquidacionIgv_Mes", "[Mes] >= 1 AND [Mes] <= 12");
                    table.CheckConstraint("CK_LiquidacionIgv_Saldos", "[SaldoFavorPeriodoAnterior] >= 0 AND [CreditoFiscalUtilizado] >= 0 AND [IgvPorPagarResultante] >= 0 AND [SaldoFavorResultante] >= 0");
                    table.ForeignKey(
                        name: "FK_LiquidacionMensualIgv_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiquidacionMensualIgv_AsientoContable_AsientoReversionId",
                        column: x => x.AsientoReversionId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiquidacionMensualIgv_ParametrizacionTributariaIgv_ParametrizacionTributariaIgvId",
                        column: x => x.ParametrizacionTributariaIgvId,
                        principalTable: "ParametrizacionTributariaIgv",
                        principalColumn: "ParametrizacionTributariaIgvId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LiquidacionMensualIgv_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LiquidacionMensualIgvDocumento",
                columns: table => new
                {
                    LiquidacionMensualIgvDocumentoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LiquidacionMensualIgvId = table.Column<long>(type: "bigint", nullable: false),
                    TipoOrigen = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DocumentoId = table.Column<long>(type: "bigint", nullable: false),
                    SerieNumero = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    FechaEmision = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    BaseImponiblePen = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IgvPen = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotalPen = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SignoTributario = table.Column<int>(type: "int", nullable: false),
                    Incluido = table.Column<bool>(type: "bit", nullable: false),
                    CodigoObservacion = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    DetalleObservacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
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
                    table.PrimaryKey("PK_LiquidacionMensualIgvDocumento", x => x.LiquidacionMensualIgvDocumentoId);
                    table.ForeignKey(
                        name: "FK_LiquidacionMensualIgvDocumento_LiquidacionMensualIgv_LiquidacionMensualIgvId",
                        column: x => x.LiquidacionMensualIgvId,
                        principalTable: "LiquidacionMensualIgv",
                        principalColumn: "LiquidacionMensualIgvId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionMensualIgv_AsientoContableId",
                table: "LiquidacionMensualIgv",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionMensualIgv_AsientoReversionId",
                table: "LiquidacionMensualIgv",
                column: "AsientoReversionId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionMensualIgv_ParametrizacionTributariaIgvId",
                table: "LiquidacionMensualIgv",
                column: "ParametrizacionTributariaIgvId");

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionMensualIgv_SucursalId",
                table: "LiquidacionMensualIgv",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_LiquidacionIgv_Periodo_Global_Activa",
                table: "LiquidacionMensualIgv",
                columns: new[] { "Anio", "Mes" },
                unique: true,
                filter: "[Habilitado] = 1 AND [SucursalId] IS NULL AND [Estado] <> 'REVERTIDA'");

            migrationBuilder.CreateIndex(
                name: "UX_LiquidacionIgv_Periodo_Sucursal_Activa",
                table: "LiquidacionMensualIgv",
                columns: new[] { "Anio", "Mes", "SucursalId" },
                unique: true,
                filter: "[Habilitado] = 1 AND [SucursalId] IS NOT NULL AND [Estado] <> 'REVERTIDA'");

            migrationBuilder.CreateIndex(
                name: "UX_LiquidacionMensualIgv_Codigo",
                table: "LiquidacionMensualIgv",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LiquidacionIgvDoc_Liq_Incluido",
                table: "LiquidacionMensualIgvDocumento",
                columns: new[] { "LiquidacionMensualIgvId", "Incluido" });

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionTributariaIgv_CuentaIgvCreditoFiscalId",
                table: "ParametrizacionTributariaIgv",
                column: "CuentaIgvCreditoFiscalId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionTributariaIgv_CuentaIgvDebitoFiscalId",
                table: "ParametrizacionTributariaIgv",
                column: "CuentaIgvDebitoFiscalId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionTributariaIgv_CuentaIgvPorPagarId",
                table: "ParametrizacionTributariaIgv",
                column: "CuentaIgvPorPagarId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionTributariaIgv_CuentaSaldoFavorIgvId",
                table: "ParametrizacionTributariaIgv",
                column: "CuentaSaldoFavorIgvId");

            migrationBuilder.CreateIndex(
                name: "IX_ParamIgv_Vigencia",
                table: "ParametrizacionTributariaIgv",
                columns: new[] { "Activo", "Habilitado", "FechaInicioVigencia" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LiquidacionMensualIgvDocumento");

            migrationBuilder.DropTable(
                name: "LiquidacionMensualIgv");

            migrationBuilder.DropTable(
                name: "ParametrizacionTributariaIgv");
        }
    }
}
