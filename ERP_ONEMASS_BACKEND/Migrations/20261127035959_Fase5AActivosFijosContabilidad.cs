using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase5AActivosFijosContabilidad : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MovimientoActivoFijo_ActivoFijoId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropIndex(
                name: "IX_DepreciacionActivo_ActivoFijoId",
                table: "DepreciacionActivo");

            migrationBuilder.AddColumn<long>(
                name: "AsientoContableId",
                table: "MovimientoActivoFijo",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CentroCostoDestinoId",
                table: "MovimientoActivoFijo",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CentroCostoOrigenId",
                table: "MovimientoActivoFijo",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Importe",
                table: "MovimientoActivoFijo",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "AsientoContableId",
                table: "DepreciacionActivo",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AsientoReversionId",
                table: "DepreciacionActivo",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BaseDepreciableAplicada",
                table: "DepreciacionActivo",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "CentroCostoId",
                table: "DepreciacionActivo",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DiasDepreciados",
                table: "DepreciacionActivo",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "DepreciacionActivo",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "GENERADA");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaReversionUtc",
                table: "DepreciacionActivo",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetodoDepreciacion",
                table: "DepreciacionActivo",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "LINEA_RECTA");

            migrationBuilder.AddColumn<string>(
                name: "MotivoReversion",
                table: "DepreciacionActivo",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AsientoCapitalizacionId",
                table: "ActivoFijo",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CuentaOrigenCapitalizacionId",
                table: "ActivoFijo",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DepreciacionSuspendida",
                table: "ActivoFijo",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaInicioDepreciacion",
                table: "ActivoFijo",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "FechaSuspensionDepreciacion",
                table: "ActivoFijo",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetodoDepreciacion",
                table: "ActivoFijo",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotivoSuspensionDepreciacion",
                table: "ActivoFijo",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PoliticaInicioDepreciacion",
                table: "ActivoFijo",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalMejorasCapitalizadas",
                table: "ActivoFijo",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "VidaUtilMesesPersonalizada",
                table: "ActivoFijo",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ParametrizacionContableActivoFijo",
                columns: table => new
                {
                    ParametrizacionContableActivoFijoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClaseActivoId = table.Column<int>(type: "int", nullable: false),
                    CuentaActivoId = table.Column<int>(type: "int", nullable: false),
                    CuentaDepreciacionAcumuladaId = table.Column<int>(type: "int", nullable: false),
                    CuentaGastoDepreciacionId = table.Column<int>(type: "int", nullable: false),
                    CuentaOrigenCapitalizacionPorDefectoId = table.Column<int>(type: "int", nullable: true),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    VidaUtilMeses = table.Column<int>(type: "int", nullable: false),
                    MetodoDepreciacion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PoliticaInicioDepreciacion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ValorResidualPorDefecto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PorcentajeValorResidual = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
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
                    table.PrimaryKey("PK_ParametrizacionContableActivoFijo", x => x.ParametrizacionContableActivoFijoId);
                    table.CheckConstraint("CK_ParamActivoFijo_PorcentajeResidual", "[PorcentajeValorResidual] IS NULL OR ([PorcentajeValorResidual] >= 0 AND [PorcentajeValorResidual] < 100)");
                    table.CheckConstraint("CK_ParamActivoFijo_ValorResidual", "[ValorResidualPorDefecto] >= 0");
                    table.CheckConstraint("CK_ParamActivoFijo_VidaUtil", "[VidaUtilMeses] > 0");
                    table.CheckConstraint("CK_ParamActivoFijo_Vigencia", "[FechaFinVigencia] IS NULL OR [FechaFinVigencia] >= [FechaInicioVigencia]");
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableActivoFijo_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableActivoFijo_ClaseActivo_ClaseActivoId",
                        column: x => x.ClaseActivoId,
                        principalTable: "ClaseActivo",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableActivoFijo_CuentaContable_CuentaActivoId",
                        column: x => x.CuentaActivoId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableActivoFijo_CuentaContable_CuentaDepreciacionAcumuladaId",
                        column: x => x.CuentaDepreciacionAcumuladaId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableActivoFijo_CuentaContable_CuentaGastoDepreciacionId",
                        column: x => x.CuentaGastoDepreciacionId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ParametrizacionContableActivoFijo_CuentaContable_CuentaOrigenCapitalizacionPorDefectoId",
                        column: x => x.CuentaOrigenCapitalizacionPorDefectoId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoActivoFijo_Activo_Fecha",
                table: "MovimientoActivoFijo",
                columns: new[] { "ActivoFijoId", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoActivoFijo_AsientoContableId",
                table: "MovimientoActivoFijo",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoActivoFijo_CentroCostoDestinoId",
                table: "MovimientoActivoFijo",
                column: "CentroCostoDestinoId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoActivoFijo_CentroCostoOrigenId",
                table: "MovimientoActivoFijo",
                column: "CentroCostoOrigenId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciacionActivo_AsientoContableId",
                table: "DepreciacionActivo",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciacionActivo_AsientoReversionId",
                table: "DepreciacionActivo",
                column: "AsientoReversionId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciacionActivo_CentroCostoId",
                table: "DepreciacionActivo",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "UX_DepreciacionActivo_Activo_Periodo_Activa",
                table: "DepreciacionActivo",
                columns: new[] { "ActivoFijoId", "Anio", "Mes" },
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 'REVERTIDA'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DepreciacionActivo_Cuota",
                table: "DepreciacionActivo",
                sql: "[CuotaDepreciacionMes] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_DepreciacionActivo_Mes",
                table: "DepreciacionActivo",
                sql: "[Mes] >= 1 AND [Mes] <= 12");

            migrationBuilder.CreateIndex(
                name: "IX_ActivoFijo_CuentaOrigenCapitalizacionId",
                table: "ActivoFijo",
                column: "CuentaOrigenCapitalizacionId");

            migrationBuilder.CreateIndex(
                name: "UX_ActivoFijo_AsientoCapitalizacion",
                table: "ActivoFijo",
                column: "AsientoCapitalizacionId",
                unique: true,
                filter: "[AsientoCapitalizacionId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ActivoFijo_Mejoras",
                table: "ActivoFijo",
                sql: "[TotalMejorasCapitalizadas] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionActivoFijo_Clase_Vigencia",
                table: "ParametrizacionContableActivoFijo",
                columns: new[] { "ClaseActivoId", "Activo", "Habilitado", "FechaInicioVigencia" });

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContableActivoFijo_CentroCostoId",
                table: "ParametrizacionContableActivoFijo",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContableActivoFijo_CuentaActivoId",
                table: "ParametrizacionContableActivoFijo",
                column: "CuentaActivoId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContableActivoFijo_CuentaDepreciacionAcumuladaId",
                table: "ParametrizacionContableActivoFijo",
                column: "CuentaDepreciacionAcumuladaId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContableActivoFijo_CuentaGastoDepreciacionId",
                table: "ParametrizacionContableActivoFijo",
                column: "CuentaGastoDepreciacionId");

            migrationBuilder.CreateIndex(
                name: "IX_ParametrizacionContableActivoFijo_CuentaOrigenCapitalizacionPorDefectoId",
                table: "ParametrizacionContableActivoFijo",
                column: "CuentaOrigenCapitalizacionPorDefectoId");

            migrationBuilder.AddForeignKey(
                name: "FK_ActivoFijo_AsientoContable_AsientoCapitalizacionId",
                table: "ActivoFijo",
                column: "AsientoCapitalizacionId",
                principalTable: "AsientoContable",
                principalColumn: "AsientoContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ActivoFijo_CuentaContable_CuentaOrigenCapitalizacionId",
                table: "ActivoFijo",
                column: "CuentaOrigenCapitalizacionId",
                principalTable: "CuentaContable",
                principalColumn: "CuentaContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DepreciacionActivo_AsientoContable_AsientoContableId",
                table: "DepreciacionActivo",
                column: "AsientoContableId",
                principalTable: "AsientoContable",
                principalColumn: "AsientoContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DepreciacionActivo_AsientoContable_AsientoReversionId",
                table: "DepreciacionActivo",
                column: "AsientoReversionId",
                principalTable: "AsientoContable",
                principalColumn: "AsientoContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DepreciacionActivo_CentroCosto_CentroCostoId",
                table: "DepreciacionActivo",
                column: "CentroCostoId",
                principalTable: "CentroCosto",
                principalColumn: "CentroCostoId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientoActivoFijo_AsientoContable_AsientoContableId",
                table: "MovimientoActivoFijo",
                column: "AsientoContableId",
                principalTable: "AsientoContable",
                principalColumn: "AsientoContableId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientoActivoFijo_CentroCosto_CentroCostoDestinoId",
                table: "MovimientoActivoFijo",
                column: "CentroCostoDestinoId",
                principalTable: "CentroCosto",
                principalColumn: "CentroCostoId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_MovimientoActivoFijo_CentroCosto_CentroCostoOrigenId",
                table: "MovimientoActivoFijo",
                column: "CentroCostoOrigenId",
                principalTable: "CentroCosto",
                principalColumn: "CentroCostoId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActivoFijo_AsientoContable_AsientoCapitalizacionId",
                table: "ActivoFijo");

            migrationBuilder.DropForeignKey(
                name: "FK_ActivoFijo_CuentaContable_CuentaOrigenCapitalizacionId",
                table: "ActivoFijo");

            migrationBuilder.DropForeignKey(
                name: "FK_DepreciacionActivo_AsientoContable_AsientoContableId",
                table: "DepreciacionActivo");

            migrationBuilder.DropForeignKey(
                name: "FK_DepreciacionActivo_AsientoContable_AsientoReversionId",
                table: "DepreciacionActivo");

            migrationBuilder.DropForeignKey(
                name: "FK_DepreciacionActivo_CentroCosto_CentroCostoId",
                table: "DepreciacionActivo");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientoActivoFijo_AsientoContable_AsientoContableId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientoActivoFijo_CentroCosto_CentroCostoDestinoId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropForeignKey(
                name: "FK_MovimientoActivoFijo_CentroCosto_CentroCostoOrigenId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropTable(
                name: "ParametrizacionContableActivoFijo");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoActivoFijo_Activo_Fecha",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoActivoFijo_AsientoContableId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoActivoFijo_CentroCostoDestinoId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropIndex(
                name: "IX_MovimientoActivoFijo_CentroCostoOrigenId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropIndex(
                name: "IX_DepreciacionActivo_AsientoContableId",
                table: "DepreciacionActivo");

            migrationBuilder.DropIndex(
                name: "IX_DepreciacionActivo_AsientoReversionId",
                table: "DepreciacionActivo");

            migrationBuilder.DropIndex(
                name: "IX_DepreciacionActivo_CentroCostoId",
                table: "DepreciacionActivo");

            migrationBuilder.DropIndex(
                name: "UX_DepreciacionActivo_Activo_Periodo_Activa",
                table: "DepreciacionActivo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DepreciacionActivo_Cuota",
                table: "DepreciacionActivo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DepreciacionActivo_Mes",
                table: "DepreciacionActivo");

            migrationBuilder.DropIndex(
                name: "IX_ActivoFijo_CuentaOrigenCapitalizacionId",
                table: "ActivoFijo");

            migrationBuilder.DropIndex(
                name: "UX_ActivoFijo_AsientoCapitalizacion",
                table: "ActivoFijo");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ActivoFijo_Mejoras",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "AsientoContableId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropColumn(
                name: "CentroCostoDestinoId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropColumn(
                name: "CentroCostoOrigenId",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropColumn(
                name: "Importe",
                table: "MovimientoActivoFijo");

            migrationBuilder.DropColumn(
                name: "AsientoReversionId",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "BaseDepreciableAplicada",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "CentroCostoId",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "DiasDepreciados",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "Estado",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "FechaReversionUtc",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "MetodoDepreciacion",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "MotivoReversion",
                table: "DepreciacionActivo");

            migrationBuilder.DropColumn(
                name: "AsientoCapitalizacionId",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "CuentaOrigenCapitalizacionId",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "DepreciacionSuspendida",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "FechaInicioDepreciacion",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "FechaSuspensionDepreciacion",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "MetodoDepreciacion",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "MotivoSuspensionDepreciacion",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "PoliticaInicioDepreciacion",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "TotalMejorasCapitalizadas",
                table: "ActivoFijo");

            migrationBuilder.DropColumn(
                name: "VidaUtilMesesPersonalizada",
                table: "ActivoFijo");

            migrationBuilder.AlterColumn<int>(
                name: "AsientoContableId",
                table: "DepreciacionActivo",
                type: "int",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoActivoFijo_ActivoFijoId",
                table: "MovimientoActivoFijo",
                column: "ActivoFijoId");

            migrationBuilder.CreateIndex(
                name: "IX_DepreciacionActivo_ActivoFijoId",
                table: "DepreciacionActivo",
                column: "ActivoFijoId");
        }
    }
}
