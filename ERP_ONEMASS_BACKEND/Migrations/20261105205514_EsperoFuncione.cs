using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class EsperoFuncione : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreadoPor",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "Modificado",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "ModificadoPor",
                table: "Usuario");

            migrationBuilder.RenameColumn(
                name: "celular",
                table: "Usuario",
                newName: "Celular");

            migrationBuilder.RenameColumn(
                name: "Password",
                table: "Usuario",
                newName: "PasswordHash");

            migrationBuilder.AlterColumn<string>(
                name: "Celular",
                table: "Usuario",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<DateOnly>(
                name: "FechaNacimiento",
                table: "Usuario",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AddColumn<int>(
                name: "CreadoPorUsuarioId",
                table: "Usuario",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaModificacion",
                table: "Usuario",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ModificadoPorUsuarioId",
                table: "Usuario",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Usuario",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateTable(
                name: "CentroCosto",
                columns: table => new
                {
                    CentroCostoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CentroCostoPadreId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CentroCosto", x => x.CentroCostoId);
                    table.ForeignKey(
                        name: "FK_CentroCosto_CentroCosto_CentroCostoPadreId",
                        column: x => x.CentroCostoPadreId,
                        principalTable: "CentroCosto",
                        principalColumn: "CentroCostoId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CondicionPago",
                columns: table => new
                {
                    CondicionPagoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DiasCredito = table.Column<short>(type: "smallint", nullable: false),
                    EsContado = table.Column<bool>(type: "bit", nullable: false),
                    PermiteCuotas = table.Column<bool>(type: "bit", nullable: false),
                    CantidadCuotas = table.Column<short>(type: "smallint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CondicionPago", x => x.CondicionPagoId);
                    table.CheckConstraint("CK_CondicionPago_CantidadCuotas", "[CantidadCuotas] IS NULL OR [CantidadCuotas] > 0");
                    table.CheckConstraint("CK_CondicionPago_DiasCredito", "[DiasCredito] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "CuentaContable",
                columns: table => new
                {
                    CuentaContableId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NaturalezaCodigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PermiteMovimiento = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaContable", x => x.CuentaContableId);
                });

            migrationBuilder.CreateTable(
                name: "EntidadBancaria",
                columns: table => new
                {
                    EntidadBancariaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Ruc = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: true),
                    CodigoSbs = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntidadBancaria", x => x.EntidadBancariaId);
                });

            migrationBuilder.CreateTable(
                name: "Moneda",
                columns: table => new
                {
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Simbolo = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    EsMonedaBase = table.Column<bool>(type: "bit", nullable: false),
                    Habilitada = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Moneda", x => x.MonedaCodigo);
                });

            migrationBuilder.CreateTable(
                name: "MotivoBloqueo",
                columns: table => new
                {
                    MotivoBloqueoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MotivoBloqueo", x => x.MotivoBloqueoId);
                });

            migrationBuilder.CreateTable(
                name: "MotivoRechazoPago",
                columns: table => new
                {
                    MotivoRechazoPagoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    OrigenCodigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MotivoRechazoPago", x => x.MotivoRechazoPagoId);
                });

            migrationBuilder.CreateTable(
                name: "TipoComprobante",
                columns: table => new
                {
                    TipoComprobanteCodigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CodigoSunat = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    IncrementaDeuda = table.Column<bool>(type: "bit", nullable: false),
                    DisminuyeDeuda = table.Column<bool>(type: "bit", nullable: false),
                    RequiereSerie = table.Column<bool>(type: "bit", nullable: false),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipoComprobante", x => x.TipoComprobanteCodigo);
                });

            migrationBuilder.CreateTable(
                name: "CuentaBancaria",
                columns: table => new
                {
                    CuentaBancariaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EntidadBancariaId = table.Column<int>(type: "int", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    NumeroCuenta = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CodigoCuentaInterbancario = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Titular = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TipoCuentaCodigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LimiteOperacion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PermitePagos = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaBancaria", x => x.CuentaBancariaId);
                    table.CheckConstraint("CK_CuentaBancaria_LimiteOperacion", "[LimiteOperacion] >= 0");
                    table.ForeignKey(
                        name: "FK_CuentaBancaria_EntidadBancaria_EntidadBancariaId",
                        column: x => x.EntidadBancariaId,
                        principalTable: "EntidadBancaria",
                        principalColumn: "EntidadBancariaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaBancaria_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Proveedor",
                columns: table => new
                {
                    ProveedorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ruc = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    RazonSocial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NombreComercial = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Correo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    CondicionPagoDias = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proveedor", x => x.ProveedorId);
                    table.ForeignKey(
                        name: "FK_Proveedor_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TipoCambio",
                columns: table => new
                {
                    TipoCambioId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaOrigenCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    MonedaDestinoCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TasaCompra = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    TasaVenta = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Fuente = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipoCambio", x => x.TipoCambioId);
                    table.CheckConstraint("CK_TipoCambio_Monedas", "[MonedaOrigenCodigo] <> [MonedaDestinoCodigo]");
                    table.CheckConstraint("CK_TipoCambio_TasaCompra", "[TasaCompra] > 0");
                    table.CheckConstraint("CK_TipoCambio_TasaVenta", "[TasaVenta] > 0");
                    table.ForeignKey(
                        name: "FK_TipoCambio_Moneda_MonedaDestinoCodigo",
                        column: x => x.MonedaDestinoCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TipoCambio_Moneda_MonedaOrigenCodigo",
                        column: x => x.MonedaOrigenCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComprobantesProveedor",
                columns: table => new
                {
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    TipoComprobanteCodigo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    Serie = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Numero = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaEmision = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaRecepcion = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Impuesto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OrdenCompraId = table.Column<long>(type: "bigint", nullable: true),
                    RecepcionId = table.Column<long>(type: "bigint", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprobantesProveedor", x => x.ComprobanteProveedorId);
                    table.CheckConstraint("CK_Comprobante_Fechas", "[FechaRecepcion] >= [FechaEmision]");
                    table.CheckConstraint("CK_Comprobante_ImporteTotal", "[ImporteTotal] > 0");
                    table.CheckConstraint("CK_Comprobante_Impuesto", "[Impuesto] >= 0");
                    table.CheckConstraint("CK_Comprobante_Subtotal", "[Subtotal] >= 0");
                    table.ForeignKey(
                        name: "FK_ComprobantesProveedor_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobantesProveedor_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ComprobantesProveedor_TipoComprobante_TipoComprobanteCodigo",
                        column: x => x.TipoComprobanteCodigo,
                        principalTable: "TipoComprobante",
                        principalColumn: "TipoComprobanteCodigo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ComprobanteProveedorDetalle",
                columns: table => new
                {
                    ComprobanteProveedorDetalleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: false),
                    ProductoId = table.Column<long>(type: "bigint", nullable: false),
                    Cantidad = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PrecioUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ImporteTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComprobanteProveedorDetalle", x => x.ComprobanteProveedorDetalleId);
                    table.CheckConstraint("CK_ComprobanteDetalle_Cantidad", "[Cantidad] > 0");
                    table.CheckConstraint("CK_ComprobanteDetalle_Importe", "[ImporteTotal] >= 0");
                    table.CheckConstraint("CK_ComprobanteDetalle_Precio", "[PrecioUnitario] >= 0");
                    table.ForeignKey(
                        name: "FK_ComprobanteProveedorDetalle_ComprobantesProveedor_ComprobanteProveedorId",
                        column: x => x.ComprobanteProveedorId,
                        principalTable: "ComprobantesProveedor",
                        principalColumn: "ComprobanteProveedorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuentaPorPagar",
                columns: table => new
                {
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ProveedorId = table.Column<int>(type: "int", nullable: false),
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: false),
                    FechaRegistro = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    MonedaCodigo = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ImporteOriginal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ImporteMonedaBase = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Estado = table.Column<short>(type: "smallint", nullable: false),
                    Bloqueada = table.Column<bool>(type: "bit", nullable: false),
                    MotivoBloqueo = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    FechaBloqueo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    BloqueadaPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuentaPorPagar", x => x.CuentaPorPagarId);
                    table.CheckConstraint("CK_CuentaPorPagar_Fechas", "[FechaVencimiento] >= [FechaRegistro]");
                    table.CheckConstraint("CK_CuentaPorPagar_Importe", "[ImporteOriginal] > 0");
                    table.CheckConstraint("CK_CuentaPorPagar_ImporteBase", "[ImporteMonedaBase] > 0");
                    table.CheckConstraint("CK_CuentaPorPagar_Saldo", "[SaldoPendiente] >= 0 AND [SaldoPendiente] <= [ImporteOriginal]");
                    table.CheckConstraint("CK_CuentaPorPagar_TipoCambio", "[TipoCambio] > 0");
                    table.ForeignKey(
                        name: "FK_CuentaPorPagar_ComprobantesProveedor_ComprobanteProveedorId",
                        column: x => x.ComprobanteProveedorId,
                        principalTable: "ComprobantesProveedor",
                        principalColumn: "ComprobanteProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaPorPagar_Moneda_MonedaCodigo",
                        column: x => x.MonedaCodigo,
                        principalTable: "Moneda",
                        principalColumn: "MonedaCodigo",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaPorPagar_Proveedor_ProveedorId",
                        column: x => x.ProveedorId,
                        principalTable: "Proveedor",
                        principalColumn: "ProveedorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CuentaPorPagar_Usuario_BloqueadaPorUsuarioId",
                        column: x => x.BloqueadaPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ValidacionDocumentaria",
                columns: table => new
                {
                    ValidacionDocumentariaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ComprobanteProveedorId = table.Column<long>(type: "bigint", nullable: false),
                    FechaValidacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpedienteCompleto = table.Column<bool>(type: "bit", nullable: false),
                    ProveedorValido = table.Column<bool>(type: "bit", nullable: false),
                    ComprobanteValido = table.Column<bool>(type: "bit", nullable: false),
                    ComprobanteDuplicado = table.Column<bool>(type: "bit", nullable: false),
                    DocumentosCoincidentes = table.Column<bool>(type: "bit", nullable: false),
                    ResultadoCodigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ObservacionGeneral = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ValidacionDocumentaria", x => x.ValidacionDocumentariaId);
                    table.ForeignKey(
                        name: "FK_ValidacionDocumentaria_ComprobantesProveedor_ComprobanteProveedorId",
                        column: x => x.ComprobanteProveedorId,
                        principalTable: "ComprobantesProveedor",
                        principalColumn: "ComprobanteProveedorId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CuotaCuentaPorPagar",
                columns: table => new
                {
                    CuotaCuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroCuota = table.Column<short>(type: "smallint", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    ImporteCuota = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoCuota = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CuotaCuentaPorPagar", x => x.CuotaCuentaPorPagarId);
                    table.CheckConstraint("CK_Cuota_Importe", "[ImporteCuota] > 0");
                    table.CheckConstraint("CK_Cuota_Numero", "[NumeroCuota] > 0");
                    table.CheckConstraint("CK_Cuota_Saldo", "[SaldoCuota] >= 0 AND [SaldoCuota] <= [ImporteCuota]");
                    table.ForeignKey(
                        name: "FK_CuotaCuentaPorPagar_CuentaPorPagar_CuentaPorPagarId",
                        column: x => x.CuentaPorPagarId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MovimientoCuentaPorPagar",
                columns: table => new
                {
                    MovimientoCuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CuentaPorPagarId = table.Column<long>(type: "bigint", nullable: false),
                    TipoMovimiento = table.Column<short>(type: "smallint", nullable: false),
                    FechaMovimiento = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoAnterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPosterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    DocumentoReferencia = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovimientoCuentaPorPagar", x => x.MovimientoCuentaPorPagarId);
                    table.CheckConstraint("CK_MovimientoCxp_Importe", "[Importe] > 0");
                    table.CheckConstraint("CK_MovimientoCxp_Saldos", "[SaldoAnterior] >= 0 AND [SaldoPosterior] >= 0");
                    table.ForeignKey(
                        name: "FK_MovimientoCuentaPorPagar_CuentaPorPagar_CuentaPorPagarId",
                        column: x => x.CuentaPorPagarId,
                        principalTable: "CuentaPorPagar",
                        principalColumn: "CuentaPorPagarId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CentroCosto_CentroCostoPadreId",
                table: "CentroCosto",
                column: "CentroCostoPadreId");

            migrationBuilder.CreateIndex(
                name: "IX_CentroCosto_Codigo",
                table: "CentroCosto",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobanteProveedorDetalle_ComprobanteProveedorId",
                table: "ComprobanteProveedorDetalle",
                column: "ComprobanteProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobantesProveedor_MonedaCodigo",
                table: "ComprobantesProveedor",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_ComprobantesProveedor_ProveedorId_TipoComprobanteCodigo_Serie_Numero",
                table: "ComprobantesProveedor",
                columns: new[] { "ProveedorId", "TipoComprobanteCodigo", "Serie", "Numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ComprobantesProveedor_TipoComprobanteCodigo",
                table: "ComprobantesProveedor",
                column: "TipoComprobanteCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_CondicionPago_Codigo",
                table: "CondicionPago",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaBancaria_CodigoCuentaInterbancario",
                table: "CuentaBancaria",
                column: "CodigoCuentaInterbancario",
                unique: true,
                filter: "[CodigoCuentaInterbancario] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaBancaria_EntidadBancariaId_NumeroCuenta",
                table: "CuentaBancaria",
                columns: new[] { "EntidadBancariaId", "NumeroCuenta" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaBancaria_MonedaCodigo",
                table: "CuentaBancaria",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaContable_Codigo",
                table: "CuentaContable",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_BloqueadaPorUsuarioId",
                table: "CuentaPorPagar",
                column: "BloqueadaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_Codigo",
                table: "CuentaPorPagar",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_ComprobanteProveedorId",
                table: "CuentaPorPagar",
                column: "ComprobanteProveedorId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_Estado_FechaVencimiento",
                table: "CuentaPorPagar",
                columns: new[] { "Estado", "FechaVencimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_MonedaCodigo",
                table: "CuentaPorPagar",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_CuentaPorPagar_ProveedorId",
                table: "CuentaPorPagar",
                column: "ProveedorId");

            migrationBuilder.CreateIndex(
                name: "IX_CuotaCuentaPorPagar_CuentaPorPagarId_NumeroCuota",
                table: "CuotaCuentaPorPagar",
                columns: new[] { "CuentaPorPagarId", "NumeroCuota" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntidadBancaria_Codigo",
                table: "EntidadBancaria",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EntidadBancaria_Ruc",
                table: "EntidadBancaria",
                column: "Ruc",
                unique: true,
                filter: "[Ruc] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MotivoBloqueo_Codigo",
                table: "MotivoBloqueo",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MotivoRechazoPago_Codigo",
                table: "MotivoRechazoPago",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovimientoCuentaPorPagar_CuentaPorPagarId_FechaMovimiento",
                table: "MovimientoCuentaPorPagar",
                columns: new[] { "CuentaPorPagarId", "FechaMovimiento" });

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_MonedaCodigo",
                table: "Proveedor",
                column: "MonedaCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_Proveedor_Ruc",
                table: "Proveedor",
                column: "Ruc",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TipoCambio_Fecha_MonedaOrigenCodigo_MonedaDestinoCodigo",
                table: "TipoCambio",
                columns: new[] { "Fecha", "MonedaOrigenCodigo", "MonedaDestinoCodigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TipoCambio_MonedaDestinoCodigo",
                table: "TipoCambio",
                column: "MonedaDestinoCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_TipoCambio_MonedaOrigenCodigo",
                table: "TipoCambio",
                column: "MonedaOrigenCodigo");

            migrationBuilder.CreateIndex(
                name: "IX_ValidacionDocumentaria_ComprobanteProveedorId",
                table: "ValidacionDocumentaria",
                column: "ComprobanteProveedorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CentroCosto");

            migrationBuilder.DropTable(
                name: "ComprobanteProveedorDetalle");

            migrationBuilder.DropTable(
                name: "CondicionPago");

            migrationBuilder.DropTable(
                name: "CuentaBancaria");

            migrationBuilder.DropTable(
                name: "CuentaContable");

            migrationBuilder.DropTable(
                name: "CuotaCuentaPorPagar");

            migrationBuilder.DropTable(
                name: "MotivoBloqueo");

            migrationBuilder.DropTable(
                name: "MotivoRechazoPago");

            migrationBuilder.DropTable(
                name: "MovimientoCuentaPorPagar");

            migrationBuilder.DropTable(
                name: "TipoCambio");

            migrationBuilder.DropTable(
                name: "ValidacionDocumentaria");

            migrationBuilder.DropTable(
                name: "EntidadBancaria");

            migrationBuilder.DropTable(
                name: "CuentaPorPagar");

            migrationBuilder.DropTable(
                name: "ComprobantesProveedor");

            migrationBuilder.DropTable(
                name: "Proveedor");

            migrationBuilder.DropTable(
                name: "TipoComprobante");

            migrationBuilder.DropTable(
                name: "Moneda");

            migrationBuilder.DropColumn(
                name: "CreadoPorUsuarioId",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "FechaModificacion",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "ModificadoPorUsuarioId",
                table: "Usuario");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Usuario");

            migrationBuilder.RenameColumn(
                name: "Celular",
                table: "Usuario",
                newName: "celular");

            migrationBuilder.RenameColumn(
                name: "PasswordHash",
                table: "Usuario",
                newName: "Password");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "FechaNacimiento",
                table: "Usuario",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1),
                oldClrType: typeof(DateOnly),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "celular",
                table: "Usuario",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(15)",
                oldMaxLength: 15,
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreadoPor",
                table: "Usuario",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "Modificado",
                table: "Usuario",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "ModificadoPor",
                table: "Usuario",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");
        }
    }
}
