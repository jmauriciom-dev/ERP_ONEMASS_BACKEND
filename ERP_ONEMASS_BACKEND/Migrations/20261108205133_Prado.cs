using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP_ONEMASS_BACKEND.Migrations
{
    /// <inheritdoc />
    public partial class Prado : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CamaraFrio",
                columns: table => new
                {
                    IdCamaraFrio = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoCamara = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NombreCamara = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Ubicacion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CapacidadKg = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TemperaturaMinima = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    TemperaturaMaxima = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CamaraFrio", x => x.IdCamaraFrio);
                    table.CheckConstraint("CK_CamaraFrio_Temperaturas", "[TemperaturaMinima] <= [TemperaturaMaxima]");
                });

            migrationBuilder.CreateTable(
                name: "Conductor",
                columns: table => new
                {
                    IdConductor = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombres = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TipoDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NumeroDocumento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NumeroLicencia = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CategoriaLicencia = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaVencimientoLicencia = table.Column<DateTime>(type: "date", nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CorreoElectronico = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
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
                    table.PrimaryKey("PK_Conductor", x => x.IdConductor);
                });

            migrationBuilder.CreateTable(
                name: "Ruta",
                columns: table => new
                {
                    IdRuta = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoRuta = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NombreRuta = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Destino = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DistanciaKm = table.Column<decimal>(type: "decimal(8,2)", nullable: true),
                    TiempoEstimadoMinutos = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ruta", x => x.IdRuta);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudTransporte",
                columns: table => new
                {
                    IdSolicitudTransporte = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CodigoSolicitud = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaSolicitud = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaRequerida = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Origen = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Destino = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TipoCarga = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    PesoEstimadoKg = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    RequiereRefrigeracion = table.Column<bool>(type: "bit", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudTransporte", x => x.IdSolicitudTransporte);
                    table.CheckConstraint("CK_SolicitudTransporte_Peso", "[PesoEstimadoKg] IS NULL OR [PesoEstimadoKg] > 0");
                });

            migrationBuilder.CreateTable(
                name: "Vehiculo",
                columns: table => new
                {
                    IdVehiculo = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Placa = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Marca = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Modelo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TipoVehiculo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AnioFabricacion = table.Column<int>(type: "int", nullable: true),
                    CapacidadKg = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    EsRefrigerado = table.Column<bool>(type: "bit", nullable: false),
                    FechaVencimientoSoat = table.Column<DateTime>(type: "date", nullable: true),
                    FechaVencimientoRevisionTecnica = table.Column<DateTime>(type: "date", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehiculo", x => x.IdVehiculo);
                });

            migrationBuilder.CreateTable(
                name: "RegistroTemperatura",
                columns: table => new
                {
                    IdRegistroTemperatura = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdCamaraFrio = table.Column<int>(type: "int", nullable: false),
                    FechaLecturaUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TemperaturaRegistrada = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    OrigenLectura = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CodigoSensor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistroTemperatura", x => x.IdRegistroTemperatura);
                    table.ForeignKey(
                        name: "FK_RegistroTemperatura_CamaraFrio_IdCamaraFrio",
                        column: x => x.IdCamaraFrio,
                        principalTable: "CamaraFrio",
                        principalColumn: "IdCamaraFrio",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProgramacionTransporte",
                columns: table => new
                {
                    IdProgramacionTransporte = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdSolicitudTransporte = table.Column<int>(type: "int", nullable: false),
                    IdVehiculo = table.Column<int>(type: "int", nullable: false),
                    IdConductor = table.Column<int>(type: "int", nullable: false),
                    IdRuta = table.Column<int>(type: "int", nullable: false),
                    FechaSalidaProgramada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaLlegadaEstimada = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaSalidaReal = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaLlegadaReal = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramacionTransporte", x => x.IdProgramacionTransporte);
                    table.CheckConstraint("CK_ProgramacionTransporte_Fechas", "[FechaLlegadaEstimada] >= [FechaSalidaProgramada]");
                    table.ForeignKey(
                        name: "FK_ProgramacionTransporte_Conductor_IdConductor",
                        column: x => x.IdConductor,
                        principalTable: "Conductor",
                        principalColumn: "IdConductor",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramacionTransporte_Ruta_IdRuta",
                        column: x => x.IdRuta,
                        principalTable: "Ruta",
                        principalColumn: "IdRuta",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramacionTransporte_SolicitudTransporte_IdSolicitudTransporte",
                        column: x => x.IdSolicitudTransporte,
                        principalTable: "SolicitudTransporte",
                        principalColumn: "IdSolicitudTransporte",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProgramacionTransporte_Vehiculo_IdVehiculo",
                        column: x => x.IdVehiculo,
                        principalTable: "Vehiculo",
                        principalColumn: "IdVehiculo",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AlertaTemperatura",
                columns: table => new
                {
                    IdAlertaTemperatura = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdRegistroTemperatura = table.Column<int>(type: "int", nullable: false),
                    FechaAlertaUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoAlerta = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NivelGravedad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AccionCorrectiva = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaAtencionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertaTemperatura", x => x.IdAlertaTemperatura);
                    table.ForeignKey(
                        name: "FK_AlertaTemperatura_RegistroTemperatura_IdRegistroTemperatura",
                        column: x => x.IdRegistroTemperatura,
                        principalTable: "RegistroTemperatura",
                        principalColumn: "IdRegistroTemperatura",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IncidenciaTransporte",
                columns: table => new
                {
                    IdIncidenciaTransporte = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdProgramacionTransporte = table.Column<int>(type: "int", nullable: false),
                    FechaIncidencia = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TipoIncidencia = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NivelGravedad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AccionCorrectiva = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaResolucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaModificacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModificadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    Habilitado = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IncidenciaTransporte", x => x.IdIncidenciaTransporte);
                    table.ForeignKey(
                        name: "FK_IncidenciaTransporte_ProgramacionTransporte_IdProgramacionTransporte",
                        column: x => x.IdProgramacionTransporte,
                        principalTable: "ProgramacionTransporte",
                        principalColumn: "IdProgramacionTransporte",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertaTemperatura_IdRegistroTemperatura",
                table: "AlertaTemperatura",
                column: "IdRegistroTemperatura");

            migrationBuilder.CreateIndex(
                name: "IX_CamaraFrio_CodigoCamara",
                table: "CamaraFrio",
                column: "CodigoCamara",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Conductor_NumeroLicencia",
                table: "Conductor",
                column: "NumeroLicencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Conductor_TipoDocumento_NumeroDocumento",
                table: "Conductor",
                columns: new[] { "TipoDocumento", "NumeroDocumento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IncidenciaTransporte_IdProgramacionTransporte",
                table: "IncidenciaTransporte",
                column: "IdProgramacionTransporte");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionTransporte_IdConductor",
                table: "ProgramacionTransporte",
                column: "IdConductor");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionTransporte_IdRuta",
                table: "ProgramacionTransporte",
                column: "IdRuta");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionTransporte_IdSolicitudTransporte",
                table: "ProgramacionTransporte",
                column: "IdSolicitudTransporte");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramacionTransporte_IdVehiculo",
                table: "ProgramacionTransporte",
                column: "IdVehiculo");

            migrationBuilder.CreateIndex(
                name: "IX_RegistroTemperatura_IdCamaraFrio",
                table: "RegistroTemperatura",
                column: "IdCamaraFrio");

            migrationBuilder.CreateIndex(
                name: "IX_Ruta_CodigoRuta",
                table: "Ruta",
                column: "CodigoRuta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudTransporte_CodigoSolicitud",
                table: "SolicitudTransporte",
                column: "CodigoSolicitud",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Vehiculo_Placa",
                table: "Vehiculo",
                column: "Placa",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertaTemperatura");

            migrationBuilder.DropTable(
                name: "IncidenciaTransporte");

            migrationBuilder.DropTable(
                name: "RegistroTemperatura");

            migrationBuilder.DropTable(
                name: "ProgramacionTransporte");

            migrationBuilder.DropTable(
                name: "CamaraFrio");

            migrationBuilder.DropTable(
                name: "Conductor");

            migrationBuilder.DropTable(
                name: "Ruta");

            migrationBuilder.DropTable(
                name: "SolicitudTransporte");

            migrationBuilder.DropTable(
                name: "Vehiculo");
        }
    }
}
