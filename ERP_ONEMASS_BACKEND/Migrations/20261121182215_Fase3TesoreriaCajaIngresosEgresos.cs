using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Fase3TesoreriaCajaIngresosEgresos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Caja",
                columns: table => new
                {
                    CajaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    CuentaContableId = table.Column<int>(type: "int", nullable: false),
                    ResponsableUsuarioId = table.Column<int>(type: "int", nullable: true),
                    ToleranciaDiferencia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Caja", x => x.CajaId);
                    table.CheckConstraint("CK_Caja_Tolerancia", "[ToleranciaDiferencia] >= 0");
                    table.ForeignKey(
                        name: "FK_Caja_CuentaContable_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Caja_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Caja_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CategoriaEgreso",
                columns: table => new
                {
                    CategoriaEgresoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CuentaContableId = table.Column<int>(type: "int", nullable: false),
                    RequiereCentroCosto = table.Column<bool>(type: "bit", nullable: false),
                    EsAnticipo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriaEgreso", x => x.CategoriaEgresoId);
                    table.ForeignKey(
                        name: "FK_CategoriaEgreso_CuentaContable_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CategoriaIngreso",
                columns: table => new
                {
                    CategoriaIngresoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    CuentaContableId = table.Column<int>(type: "int", nullable: false),
                    EsAnticipo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CategoriaIngreso", x => x.CategoriaIngresoId);
                    table.ForeignKey(
                        name: "FK_CategoriaIngreso_CuentaContable_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FondoFijo",
                columns: table => new
                {
                    FondoFijoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ResponsableUsuarioId = table.Column<int>(type: "int", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    ImporteAutorizado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoDisponible = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CuentaContableId = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    FechaVigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaVigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    AprobadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FondoFijo", x => x.FondoFijoId);
                    table.CheckConstraint("CK_FondoFijo_Importes", "[ImporteAutorizado] > 0 AND [SaldoDisponible] >= 0 AND [SaldoDisponible] <= [ImporteAutorizado]");
                    table.ForeignKey(
                        name: "FK_FondoFijo_CuentaContable_CuentaContableId",
                        column: x => x.CuentaContableId,
                        principalTable: "CuentaContable",
                        principalColumn: "CuentaContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FondoFijo_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FondoFijo_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientoBancario",
                columns: table => new
                {
                    MovimientoBancarioId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    FechaOperacion = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaValor = table.Column<DateOnly>(type: "date", nullable: true),
                    TipoMovimiento = table.Column<byte>(type: "tinyint", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Cargo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Abono = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DocumentoOrigenTipo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DocumentoOrigenId = table.Column<long>(type: "bigint", nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    AsientoContableId = table.Column<long>(type: "bigint", nullable: true),
                    Conciliado = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoBancario", x => x.MovimientoBancarioId);
                    table.CheckConstraint("CK_MovimientoBancario_Importes", "[Importe] > 0 AND [Cargo] >= 0 AND [Abono] >= 0 AND (([Cargo] > 0 AND [Abono] = 0) OR ([Abono] > 0 AND [Cargo] = 0))");
                    table.ForeignKey(
                        name: "FK_MovimientoBancario_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoBancario_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoBancario_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoBancario_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CajaSesion",
                columns: table => new
                {
                    CajaSesionId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CajaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioAperturaId = table.Column<int>(type: "int", nullable: false),
                    FechaHoraApertura = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SaldoInicial = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaHoraCierre = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SaldoTeorico = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoContado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Diferencia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MotivoDiferencia = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    UsuarioCierreId = table.Column<int>(type: "int", nullable: true),
                    AprobadoDiferenciaPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    AsientoDiferenciaId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CajaSesion", x => x.CajaSesionId);
                    table.CheckConstraint("CK_CajaSesion_SaldoInicial", "[SaldoInicial] >= 0");
                    table.ForeignKey(
                        name: "FK_CajaSesion_AsientoContable_AsientoDiferenciaId",
                        column: x => x.AsientoDiferenciaId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CajaSesion_Caja_CajaId",
                        column: x => x.CajaId,
                        principalTable: "Caja",
                        principalColumn: "CajaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudEgreso",
                columns: table => new
                {
                    SolicitudEgresoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SolicitanteUsuarioId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    CategoriaEgresoId = table.Column<int>(type: "int", nullable: false),
                    BeneficiarioTipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BeneficiarioId = table.Column<int>(type: "int", nullable: true),
                    BeneficiarioNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FechaSolicitud = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ImporteSolicitado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DocumentoSustento = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    AprobadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAprobacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ComentarioAprobacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudEgreso", x => x.SolicitudEgresoId);
                    table.CheckConstraint("CK_SolicitudEgreso_Importe", "[ImporteSolicitado] > 0 AND [TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_SolicitudEgreso_CategoriaEgreso_CategoriaEgresoId",
                        column: x => x.CategoriaEgresoId,
                        principalTable: "CategoriaEgreso",
                        principalColumn: "CategoriaEgresoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudEgreso_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudEgreso_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudEgreso_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EntregaFondoFijo",
                columns: table => new
                {
                    EntregaFondoFijoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FondoFijoId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    FechaEntrega = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteEntregado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MedioPagoCodigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: true),
                    CajaId = table.Column<int>(type: "int", nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    EntregadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntregaFondoFijo", x => x.EntregaFondoFijoId);
                    table.CheckConstraint("CK_EntregaFondoFijo_Importe", "[ImporteEntregado] > 0");
                    table.ForeignKey(
                        name: "FK_EntregaFondoFijo_Caja_CajaId",
                        column: x => x.CajaId,
                        principalTable: "Caja",
                        principalColumn: "CajaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntregaFondoFijo_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntregaFondoFijo_FondoFijo_FondoFijoId",
                        column: x => x.FondoFijoId,
                        principalTable: "FondoFijo",
                        principalColumn: "FondoFijoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EntregaFondoFijo_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComisionBancaria",
                columns: table => new
                {
                    ComisionBancariaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    CategoriaEgresoId = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    MovimientoBancarioId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_ComisionBancaria", x => x.ComisionBancariaId);
                    table.CheckConstraint("CK_ComisionBancaria_Importe", "[Importe] > 0 AND [TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_ComisionBancaria_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionBancaria_CategoriaEgreso_CategoriaEgresoId",
                        column: x => x.CategoriaEgresoId,
                        principalTable: "CategoriaEgreso",
                        principalColumn: "CategoriaEgresoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionBancaria_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionBancaria_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionBancaria_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionBancaria_MovimientoBancario_MovimientoBancarioId",
                        column: x => x.MovimientoBancarioId,
                        principalTable: "MovimientoBancario",
                        principalColumn: "MovimientoBancarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComisionBancaria_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TransferenciaBancaria",
                columns: table => new
                {
                    TransferenciaBancariaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaOrigenId = table.Column<int>(type: "int", nullable: false),
                    CuentaDestinoId = table.Column<int>(type: "int", nullable: false),
                    SucursalOrigenId = table.Column<int>(type: "int", nullable: false),
                    SucursalDestinoId = table.Column<int>(type: "int", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaOrigenCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    MonedaDestinoCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ImporteOrigen = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteDestino = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    AutorizadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAutorizacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EjecutadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaEjecucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MovimientoSalidaId = table.Column<long>(type: "bigint", nullable: true),
                    MovimientoEntradaId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_TransferenciaBancaria", x => x.TransferenciaBancariaId);
                    table.CheckConstraint("CK_TransferenciaBancaria_CuentasEImportes", "[CuentaOrigenId] <> [CuentaDestinoId] AND [ImporteOrigen] > 0 AND [ImporteDestino] > 0 AND [TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_CuentaBancaria_CuentaDestinoId",
                        column: x => x.CuentaDestinoId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_CuentaBancaria_CuentaOrigenId",
                        column: x => x.CuentaOrigenId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_Moneda_MonedaDestinoCodigo",
                        column: x => x.MonedaDestinoCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_Moneda_MonedaOrigenCodigo",
                        column: x => x.MonedaOrigenCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_MovimientoBancario_MovimientoEntradaId",
                        column: x => x.MovimientoEntradaId,
                        principalTable: "MovimientoBancario",
                        principalColumn: "MovimientoBancarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_MovimientoBancario_MovimientoSalidaId",
                        column: x => x.MovimientoSalidaId,
                        principalTable: "MovimientoBancario",
                        principalColumn: "MovimientoBancarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_Sucursal_SucursalDestinoId",
                        column: x => x.SucursalDestinoId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TransferenciaBancaria_Sucursal_SucursalOrigenId",
                        column: x => x.SucursalOrigenId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ArqueoCaja",
                columns: table => new
                {
                    ArqueoCajaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CajaId = table.Column<int>(type: "int", nullable: false),
                    CajaSesionId = table.Column<long>(type: "bigint", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SaldoTeorico = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EfectivoContado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OtrosMedios = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalContado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Diferencia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Observacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    UsuarioArqueoId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArqueoCaja", x => x.ArqueoCajaId);
                    table.CheckConstraint("CK_ArqueoCaja_Importes", "[EfectivoContado] >= 0 AND [OtrosMedios] >= 0 AND [TotalContado] >= 0");
                    table.ForeignKey(
                        name: "FK_ArqueoCaja_CajaSesion_CajaSesionId",
                        column: x => x.CajaSesionId,
                        principalTable: "CajaSesion",
                        principalColumn: "CajaSesionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ArqueoCaja_Caja_CajaId",
                        column: x => x.CajaId,
                        principalTable: "Caja",
                        principalColumn: "CajaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IngresoTesoreria",
                columns: table => new
                {
                    IngresoTesoreriaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CategoriaIngresoId = table.Column<int>(type: "int", nullable: false),
                    TerceroTipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TerceroId = table.Column<int>(type: "int", nullable: true),
                    TerceroNombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    FechaIngreso = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MedioPagoCodigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: true),
                    CajaId = table.Column<int>(type: "int", nullable: true),
                    CajaSesionId = table.Column<long>(type: "bigint", nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DocumentoTipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DocumentoNumero = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    ConfirmadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaConfirmacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MovimientoCajaId = table.Column<long>(type: "bigint", nullable: true),
                    MovimientoBancarioId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_IngresoTesoreria", x => x.IngresoTesoreriaId);
                    table.CheckConstraint("CK_IngresoTesoreria_Importe", "[Importe] > 0 AND [TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_CajaSesion_CajaSesionId",
                        column: x => x.CajaSesionId,
                        principalTable: "CajaSesion",
                        principalColumn: "CajaSesionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_Caja_CajaId",
                        column: x => x.CajaId,
                        principalTable: "Caja",
                        principalColumn: "CajaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_CategoriaIngreso_CategoriaIngresoId",
                        column: x => x.CategoriaIngresoId,
                        principalTable: "CategoriaIngreso",
                        principalColumn: "CategoriaIngresoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreria_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientoCaja",
                columns: table => new
                {
                    MovimientoCajaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CajaId = table.Column<int>(type: "int", nullable: false),
                    CajaSesionId = table.Column<long>(type: "bigint", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoMovimiento = table.Column<byte>(type: "tinyint", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    EsIngreso = table.Column<bool>(type: "bit", nullable: false),
                    SaldoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPosterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    DocumentoOrigenTipo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    DocumentoOrigenId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_MovimientoCaja", x => x.MovimientoCajaId);
                    table.CheckConstraint("CK_MovimientoCaja_Importe", "[Importe] >= 0 AND [SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
                    table.ForeignKey(
                        name: "FK_MovimientoCaja_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoCaja_CajaSesion_CajaSesionId",
                        column: x => x.CajaSesionId,
                        principalTable: "CajaSesion",
                        principalColumn: "CajaSesionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoCaja_Caja_CajaId",
                        column: x => x.CajaId,
                        principalTable: "Caja",
                        principalColumn: "CajaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoCaja_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MovimientoCaja_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AprobacionEgreso",
                columns: table => new
                {
                    AprobacionEgresoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudEgresoId = table.Column<long>(type: "bigint", nullable: false),
                    Nivel = table.Column<short>(type: "smallint", nullable: false),
                    UsuarioAprobadorId = table.Column<int>(type: "int", nullable: false),
                    Decision = table.Column<byte>(type: "tinyint", nullable: false),
                    Comentario = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaDecision = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AprobacionEgreso", x => x.AprobacionEgresoId);
                    table.ForeignKey(
                        name: "FK_AprobacionEgreso_SolicitudEgreso_SolicitudEgresoId",
                        column: x => x.SolicitudEgresoId,
                        principalTable: "SolicitudEgreso",
                        principalColumn: "SolicitudEgresoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EgresoTesoreria",
                columns: table => new
                {
                    EgresoTesoreriaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SolicitudEgresoId = table.Column<long>(type: "bigint", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    CategoriaEgresoId = table.Column<int>(type: "int", nullable: false),
                    FechaEgreso = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MedioPagoCodigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: true),
                    CajaId = table.Column<int>(type: "int", nullable: true),
                    CajaSesionId = table.Column<long>(type: "bigint", nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    EjecutadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaEjecucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MovimientoCajaId = table.Column<long>(type: "bigint", nullable: true),
                    MovimientoBancarioId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_EgresoTesoreria", x => x.EgresoTesoreriaId);
                    table.CheckConstraint("CK_EgresoTesoreria_Importe", "[Importe] > 0 AND [TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_CajaSesion_CajaSesionId",
                        column: x => x.CajaSesionId,
                        principalTable: "CajaSesion",
                        principalColumn: "CajaSesionId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_Caja_CajaId",
                        column: x => x.CajaId,
                        principalTable: "Caja",
                        principalColumn: "CajaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_CategoriaEgreso_CategoriaEgresoId",
                        column: x => x.CategoriaEgresoId,
                        principalTable: "CategoriaEgreso",
                        principalColumn: "CategoriaEgresoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_SolicitudEgreso_SolicitudEgresoId",
                        column: x => x.SolicitudEgresoId,
                        principalTable: "SolicitudEgreso",
                        principalColumn: "SolicitudEgresoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EgresoTesoreria_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudEgresoDetalle",
                columns: table => new
                {
                    SolicitudEgresoDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudEgresoId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudEgresoDetalle", x => x.SolicitudEgresoDetalleId);
                    table.CheckConstraint("CK_SolicitudEgresoDetalle_Importe", "[Importe] > 0");
                    table.ForeignKey(
                        name: "FK_SolicitudEgresoDetalle_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudEgresoDetalle_SolicitudEgreso_SolicitudEgresoId",
                        column: x => x.SolicitudEgresoId,
                        principalTable: "SolicitudEgreso",
                        principalColumn: "SolicitudEgresoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RendicionFondoFijo",
                columns: table => new
                {
                    RendicionFondoFijoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FondoFijoId = table.Column<int>(type: "int", nullable: false),
                    EntregaFondoFijoId = table.Column<long>(type: "bigint", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    ResponsableUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FechaRendicion = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteEntregado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteGastado = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteDevuelto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteRendido = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    AprobadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAprobacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Observacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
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
                    table.PrimaryKey("PK_RendicionFondoFijo", x => x.RendicionFondoFijoId);
                    table.CheckConstraint("CK_RendicionFondoFijo_Importes", "[ImporteEntregado] > 0 AND [ImporteGastado] >= 0 AND [ImporteDevuelto] >= 0 AND [ImporteRendido] = [ImporteGastado] + [ImporteDevuelto]");
                    table.ForeignKey(
                        name: "FK_RendicionFondoFijo_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RendicionFondoFijo_EntregaFondoFijo_EntregaFondoFijoId",
                        column: x => x.EntregaFondoFijoId,
                        principalTable: "EntregaFondoFijo",
                        principalColumn: "EntregaFondoFijoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RendicionFondoFijo_FondoFijo_FondoFijoId",
                        column: x => x.FondoFijoId,
                        principalTable: "FondoFijo",
                        principalColumn: "FondoFijoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RendicionFondoFijo_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ArqueoCajaDetalle",
                columns: table => new
                {
                    ArqueoCajaDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ArqueoCajaId = table.Column<long>(type: "bigint", nullable: false),
                    Denominacion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Cantidad = table.Column<int>(type: "int", nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ArqueoCajaDetalle", x => x.ArqueoCajaDetalleId);
                    table.CheckConstraint("CK_ArqueoCajaDetalle_Valores", "[Denominacion] > 0 AND [Cantidad] >= 0 AND [Subtotal] >= 0");
                    table.ForeignKey(
                        name: "FK_ArqueoCajaDetalle_ArqueoCaja_ArqueoCajaId",
                        column: x => x.ArqueoCajaId,
                        principalTable: "ArqueoCaja",
                        principalColumn: "ArqueoCajaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IngresoTesoreriaDetalle",
                columns: table => new
                {
                    IngresoTesoreriaDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IngresoTesoreriaId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngresoTesoreriaDetalle", x => x.IngresoTesoreriaDetalleId);
                    table.CheckConstraint("CK_IngresoTesoreriaDetalle_Importe", "[Importe] > 0");
                    table.ForeignKey(
                        name: "FK_IngresoTesoreriaDetalle_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngresoTesoreriaDetalle_IngresoTesoreria_IngresoTesoreriaId",
                        column: x => x.IngresoTesoreriaId,
                        principalTable: "IngresoTesoreria",
                        principalColumn: "IngresoTesoreriaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RendicionFondoFijoDetalle",
                columns: table => new
                {
                    RendicionFondoFijoDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RendicionFondoFijoId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroLinea = table.Column<int>(type: "int", nullable: false),
                    FechaGasto = table.Column<DateOnly>(type: "date", nullable: false),
                    CategoriaEgresoId = table.Column<int>(type: "int", nullable: false),
                    CentroCostoId = table.Column<int>(type: "int", nullable: true),
                    TipoDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SerieDocumento = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NumeroDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RucProveedor = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NombreProveedor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Concepto = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RendicionFondoFijoDetalle", x => x.RendicionFondoFijoDetalleId);
                    table.CheckConstraint("CK_RendicionFondoFijoDetalle_Importe", "[Importe] > 0");
                    table.ForeignKey(
                        name: "FK_RendicionFondoFijoDetalle_CategoriaEgreso_CategoriaEgresoId",
                        column: x => x.CategoriaEgresoId,
                        principalTable: "CategoriaEgreso",
                        principalColumn: "CategoriaEgresoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RendicionFondoFijoDetalle_CentroCosto_CentroCostoId",
                        column: x => x.CentroCostoId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RendicionFondoFijoDetalle_RendicionFondoFijo_RendicionFondoFijoId",
                        column: x => x.RendicionFondoFijoId,
                        principalTable: "RendicionFondoFijo",
                        principalColumn: "RendicionFondoFijoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReposicionFondoFijo",
                columns: table => new
                {
                    ReposicionFondoFijoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FondoFijoId = table.Column<int>(type: "int", nullable: false),
                    RendicionFondoFijoId = table.Column<long>(type: "bigint", nullable: false),
                    SucursalId = table.Column<int>(type: "int", nullable: false),
                    FechaReposicion = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteRepuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    MedioPagoCodigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: true),
                    CajaId = table.Column<int>(type: "int", nullable: true),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Estado = table.Column<byte>(type: "tinyint", nullable: false),
                    EjecutadoPorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    MovimientoBancarioId = table.Column<long>(type: "bigint", nullable: true),
                    MovimientoCajaId = table.Column<long>(type: "bigint", nullable: true),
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
                    table.PrimaryKey("PK_ReposicionFondoFijo", x => x.ReposicionFondoFijoId);
                    table.CheckConstraint("CK_ReposicionFondoFijo_Importe", "[ImporteRepuesto] > 0");
                    table.ForeignKey(
                        name: "FK_ReposicionFondoFijo_AsientoContable_AsientoContableId",
                        column: x => x.AsientoContableId,
                        principalTable: "AsientoContable",
                        principalColumn: "AsientoContableId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReposicionFondoFijo_Caja_CajaId",
                        column: x => x.CajaId,
                        principalTable: "Caja",
                        principalColumn: "CajaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReposicionFondoFijo_CuentaBancaria_CuentaBancariaId",
                        column: x => x.CuentaBancariaId,
                        principalTable: "CuentaBancaria",
                        principalColumn: "CuentaBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReposicionFondoFijo_FondoFijo_FondoFijoId",
                        column: x => x.FondoFijoId,
                        principalTable: "FondoFijo",
                        principalColumn: "FondoFijoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReposicionFondoFijo_RendicionFondoFijo_RendicionFondoFijoId",
                        column: x => x.RendicionFondoFijoId,
                        principalTable: "RendicionFondoFijo",
                        principalColumn: "RendicionFondoFijoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReposicionFondoFijo_Sucursal_SucursalId",
                        column: x => x.SucursalId,
                        principalTable: "Sucursal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Rol",
                columns: new[] { "RolId", "Activo", "Codigo", "Nombre" },
                values: new object[,]
                {
                    { 27, true, "ANALISTA_INGRESOS", "Analista de Ingresos" },
                    { 28, true, "ANALISTA_EGRESOS", "Analista de Egresos" },
                    { 29, true, "CAJERO_TESORERIA", "Cajero de Tesorería" },
                    { 30, true, "RESPONSABLE_FONDO_FIJO", "Responsable de Fondo Fijo" },
                    { 31, true, "APROBADOR_EGRESOS", "Aprobador de Egresos" },
                    { 32, true, "CONTADOR_GENERAL", "Contador General" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AprobacionEgreso_SolicitudEgresoId",
                table: "AprobacionEgreso",
                column: "SolicitudEgresoId");

            migrationBuilder.CreateIndex(
                name: "IX_ArqueoCaja_CajaId",
                table: "ArqueoCaja",
                column: "CajaId");

            migrationBuilder.CreateIndex(
                name: "IX_ArqueoCaja_CajaSesionId",
                table: "ArqueoCaja",
                column: "CajaSesionId");

            migrationBuilder.CreateIndex(
                name: "IX_ArqueoCajaDetalle_ArqueoCajaId",
                table: "ArqueoCajaDetalle",
                column: "ArqueoCajaId");

            migrationBuilder.CreateIndex(
                name: "IX_Caja_CuentaContableId",
                table: "Caja",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "IX_Caja_MonedaCodigo",
                table: "Caja",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_Caja_Sucursal_Estado",
                table: "Caja",
                columns: new[] { "SucursalId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "UX_Caja_Codigo",
                table: "Caja",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CajaSesion_AsientoDiferenciaId",
                table: "CajaSesion",
                column: "AsientoDiferenciaId");

            migrationBuilder.CreateIndex(
                name: "UX_CajaSesion_Caja_Abierta",
                table: "CajaSesion",
                column: "CajaId",
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaEgreso_CuentaContableId",
                table: "CategoriaEgreso",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "UX_CategoriaEgreso_Codigo",
                table: "CategoriaEgreso",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CategoriaIngreso_CuentaContableId",
                table: "CategoriaIngreso",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "UX_CategoriaIngreso_Codigo",
                table: "CategoriaIngreso",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComisionBancaria_AsientoContableId",
                table: "ComisionBancaria",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionBancaria_CategoriaEgresoId",
                table: "ComisionBancaria",
                column: "CategoriaEgresoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionBancaria_CentroCostoId",
                table: "ComisionBancaria",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionBancaria_MonedaCodigo",
                table: "ComisionBancaria",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionBancaria_MovimientoBancarioId",
                table: "ComisionBancaria",
                column: "MovimientoBancarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ComisionBancaria_SucursalId",
                table: "ComisionBancaria",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_ComisionBancaria_Codigo",
                table: "ComisionBancaria",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ComisionBancaria_Unica",
                table: "ComisionBancaria",
                columns: new[] { "CuentaBancariaId", "Referencia", "Fecha", "Importe" },
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 4");

            migrationBuilder.CreateIndex(
                name: "IX_EgresoTesoreria_AsientoContableId",
                table: "EgresoTesoreria",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_EgresoTesoreria_CajaId",
                table: "EgresoTesoreria",
                column: "CajaId");

            migrationBuilder.CreateIndex(
                name: "IX_EgresoTesoreria_CajaSesionId",
                table: "EgresoTesoreria",
                column: "CajaSesionId");

            migrationBuilder.CreateIndex(
                name: "IX_EgresoTesoreria_CategoriaEgresoId",
                table: "EgresoTesoreria",
                column: "CategoriaEgresoId");

            migrationBuilder.CreateIndex(
                name: "IX_EgresoTesoreria_CentroCostoId",
                table: "EgresoTesoreria",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_EgresoTesoreria_MonedaCodigo",
                table: "EgresoTesoreria",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_EgresoTesoreria_SucursalId",
                table: "EgresoTesoreria",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_EgresoTesoreria_Banco_Referencia",
                table: "EgresoTesoreria",
                columns: new[] { "CuentaBancariaId", "Referencia" },
                unique: true,
                filter: "[Habilitado] = 1 AND [CuentaBancariaId] IS NOT NULL AND [Estado] <> 4");

            migrationBuilder.CreateIndex(
                name: "UX_EgresoTesoreria_Codigo",
                table: "EgresoTesoreria",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_EgresoTesoreria_Solicitud_Activa",
                table: "EgresoTesoreria",
                column: "SolicitudEgresoId",
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 4");

            migrationBuilder.CreateIndex(
                name: "IX_EntregaFondoFijo_CajaId",
                table: "EntregaFondoFijo",
                column: "CajaId");

            migrationBuilder.CreateIndex(
                name: "IX_EntregaFondoFijo_CuentaBancariaId",
                table: "EntregaFondoFijo",
                column: "CuentaBancariaId");

            migrationBuilder.CreateIndex(
                name: "IX_EntregaFondoFijo_FondoFijoId",
                table: "EntregaFondoFijo",
                column: "FondoFijoId");

            migrationBuilder.CreateIndex(
                name: "IX_EntregaFondoFijo_SucursalId",
                table: "EntregaFondoFijo",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_EntregaFondoFijo_Codigo",
                table: "EntregaFondoFijo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FondoFijo_CuentaContableId",
                table: "FondoFijo",
                column: "CuentaContableId");

            migrationBuilder.CreateIndex(
                name: "IX_FondoFijo_MonedaCodigo",
                table: "FondoFijo",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_FondoFijo_SucursalId",
                table: "FondoFijo",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_FondoFijo_Codigo",
                table: "FondoFijo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IngresoTesoreria_AsientoContableId",
                table: "IngresoTesoreria",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_IngresoTesoreria_CajaSesionId",
                table: "IngresoTesoreria",
                column: "CajaSesionId");

            migrationBuilder.CreateIndex(
                name: "IX_IngresoTesoreria_CategoriaIngresoId",
                table: "IngresoTesoreria",
                column: "CategoriaIngresoId");

            migrationBuilder.CreateIndex(
                name: "IX_IngresoTesoreria_CentroCostoId",
                table: "IngresoTesoreria",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_IngresoTesoreria_MonedaCodigo",
                table: "IngresoTesoreria",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_IngresoTesoreria_SucursalId",
                table: "IngresoTesoreria",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_IngresoTesoreria_Banco_Referencia",
                table: "IngresoTesoreria",
                columns: new[] { "CuentaBancariaId", "Referencia" },
                unique: true,
                filter: "[Habilitado] = 1 AND [CuentaBancariaId] IS NOT NULL AND [Estado] <> 5");

            migrationBuilder.CreateIndex(
                name: "UX_IngresoTesoreria_Caja_Referencia",
                table: "IngresoTesoreria",
                columns: new[] { "CajaId", "Referencia" },
                unique: true,
                filter: "[Habilitado] = 1 AND [CajaId] IS NOT NULL AND [Estado] <> 5");

            migrationBuilder.CreateIndex(
                name: "UX_IngresoTesoreria_Codigo",
                table: "IngresoTesoreria",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IngresoTesoreriaDetalle_CentroCostoId",
                table: "IngresoTesoreriaDetalle",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "UX_IngresoTesoreriaDetalle_Linea",
                table: "IngresoTesoreriaDetalle",
                columns: new[] { "IngresoTesoreriaId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoBancario_AsientoContableId",
                table: "MovimientoBancario",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoBancario_Cuenta_Fecha",
                table: "MovimientoBancario",
                columns: new[] { "CuentaBancariaId", "FechaOperacion" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoBancario_MonedaCodigo",
                table: "MovimientoBancario",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoBancario_SucursalId",
                table: "MovimientoBancario",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_MovimientoBancario_Codigo",
                table: "MovimientoBancario",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_MovimientoBancario_Origen_Cuenta",
                table: "MovimientoBancario",
                columns: new[] { "CuentaBancariaId", "DocumentoOrigenTipo", "DocumentoOrigenId" },
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 4");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCaja_AsientoContableId",
                table: "MovimientoCaja",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCaja_CajaId",
                table: "MovimientoCaja",
                column: "CajaId");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCaja_MonedaCodigo",
                table: "MovimientoCaja",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCaja_Sesion_Fecha",
                table: "MovimientoCaja",
                columns: new[] { "CajaSesionId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCaja_SucursalId",
                table: "MovimientoCaja",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_MovimientoCaja_Codigo",
                table: "MovimientoCaja",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RendicionFondoFijo_AsientoContableId",
                table: "RendicionFondoFijo",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_RendicionFondoFijo_FondoFijoId",
                table: "RendicionFondoFijo",
                column: "FondoFijoId");

            migrationBuilder.CreateIndex(
                name: "IX_RendicionFondoFijo_SucursalId",
                table: "RendicionFondoFijo",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_RendicionFondoFijo_Codigo",
                table: "RendicionFondoFijo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RendicionFondoFijo_Entrega",
                table: "RendicionFondoFijo",
                column: "EntregaFondoFijoId",
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 4");

            migrationBuilder.CreateIndex(
                name: "IX_RendicionFondoFijoDetalle_CategoriaEgresoId",
                table: "RendicionFondoFijoDetalle",
                column: "CategoriaEgresoId");

            migrationBuilder.CreateIndex(
                name: "IX_RendicionFondoFijoDetalle_CentroCostoId",
                table: "RendicionFondoFijoDetalle",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_RendicionFondoFijoDetalle_RendicionFondoFijoId",
                table: "RendicionFondoFijoDetalle",
                column: "RendicionFondoFijoId");

            migrationBuilder.CreateIndex(
                name: "UX_RendicionFondoFijoDetalle_Comprobante",
                table: "RendicionFondoFijoDetalle",
                columns: new[] { "RucProveedor", "TipoDocumento", "SerieDocumento", "NumeroDocumento" },
                unique: true,
                filter: "[Habilitado] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ReposicionFondoFijo_AsientoContableId",
                table: "ReposicionFondoFijo",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_ReposicionFondoFijo_CajaId",
                table: "ReposicionFondoFijo",
                column: "CajaId");

            migrationBuilder.CreateIndex(
                name: "IX_ReposicionFondoFijo_CuentaBancariaId",
                table: "ReposicionFondoFijo",
                column: "CuentaBancariaId");

            migrationBuilder.CreateIndex(
                name: "IX_ReposicionFondoFijo_FondoFijoId",
                table: "ReposicionFondoFijo",
                column: "FondoFijoId");

            migrationBuilder.CreateIndex(
                name: "IX_ReposicionFondoFijo_SucursalId",
                table: "ReposicionFondoFijo",
                column: "SucursalId");

            migrationBuilder.CreateIndex(
                name: "UX_ReposicionFondoFijo_Codigo",
                table: "ReposicionFondoFijo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ReposicionFondoFijo_Rendicion",
                table: "ReposicionFondoFijo",
                column: "RendicionFondoFijoId",
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 4");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudEgreso_CategoriaEgresoId",
                table: "SolicitudEgreso",
                column: "CategoriaEgresoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudEgreso_CentroCostoId",
                table: "SolicitudEgreso",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudEgreso_MonedaCodigo",
                table: "SolicitudEgreso",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudEgreso_Sucursal_Estado",
                table: "SolicitudEgreso",
                columns: new[] { "SucursalId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudEgreso_Codigo",
                table: "SolicitudEgreso",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudEgresoDetalle_CentroCostoId",
                table: "SolicitudEgresoDetalle",
                column: "CentroCostoId");

            migrationBuilder.CreateIndex(
                name: "UX_SolicitudEgresoDetalle_Linea",
                table: "SolicitudEgresoDetalle",
                columns: new[] { "SolicitudEgresoId", "NumeroLinea" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_AsientoContableId",
                table: "TransferenciaBancaria",
                column: "AsientoContableId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_CuentaDestinoId",
                table: "TransferenciaBancaria",
                column: "CuentaDestinoId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_MonedaDestinoCodigo",
                table: "TransferenciaBancaria",
                column: "MonedaDestinoCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_MonedaOrigenCodigo",
                table: "TransferenciaBancaria",
                column: "MonedaOrigenCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_MovimientoEntradaId",
                table: "TransferenciaBancaria",
                column: "MovimientoEntradaId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_MovimientoSalidaId",
                table: "TransferenciaBancaria",
                column: "MovimientoSalidaId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_SucursalDestinoId",
                table: "TransferenciaBancaria",
                column: "SucursalDestinoId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferenciaBancaria_SucursalOrigenId",
                table: "TransferenciaBancaria",
                column: "SucursalOrigenId");

            migrationBuilder.CreateIndex(
                name: "UX_TransferenciaBancaria_Codigo",
                table: "TransferenciaBancaria",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_TransferenciaBancaria_Cuentas_Referencia",
                table: "TransferenciaBancaria",
                columns: new[] { "CuentaOrigenId", "CuentaDestinoId", "Referencia" },
                unique: true,
                filter: "[Habilitado] = 1 AND [Estado] <> 4 AND [Estado] <> 5");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AprobacionEgreso");

            migrationBuilder.DropTable(
                name: "ArqueoCajaDetalle");

            migrationBuilder.DropTable(
                name: "ComisionBancaria");

            migrationBuilder.DropTable(
                name: "EgresoTesoreria");

            migrationBuilder.DropTable(
                name: "IngresoTesoreriaDetalle");

            migrationBuilder.DropTable(
                name: "MovimientoCaja");

            migrationBuilder.DropTable(
                name: "RendicionFondoFijoDetalle");

            migrationBuilder.DropTable(
                name: "ReposicionFondoFijo");

            migrationBuilder.DropTable(
                name: "SolicitudEgresoDetalle");

            migrationBuilder.DropTable(
                name: "TransferenciaBancaria");

            migrationBuilder.DropTable(
                name: "ArqueoCaja");

            migrationBuilder.DropTable(
                name: "IngresoTesoreria");

            migrationBuilder.DropTable(
                name: "RendicionFondoFijo");

            migrationBuilder.DropTable(
                name: "SolicitudEgreso");

            migrationBuilder.DropTable(
                name: "MovimientoBancario");

            migrationBuilder.DropTable(
                name: "CajaSesion");

            migrationBuilder.DropTable(
                name: "CategoriaIngreso");

            migrationBuilder.DropTable(
                name: "EntregaFondoFijo");

            migrationBuilder.DropTable(
                name: "CategoriaEgreso");

            migrationBuilder.DropTable(
                name: "Caja");

            migrationBuilder.DropTable(
                name: "FondoFijo");

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 30);

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 31);

            migrationBuilder.DeleteData(
                table: "Rol",
                keyColumn: "RolId",
                keyValue: 32);
        }
    }
}
