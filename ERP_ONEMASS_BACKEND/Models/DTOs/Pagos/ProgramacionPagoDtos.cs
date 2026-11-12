using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using ERP_ONEMASS_BACKEND.Models.Enums;

namespace ERP_ONEMASS_BACKEND.Models.DTOs.Pagos
{
    public sealed record ProgramacionPagoListaDto(
        long ProgramacionPagoId,
        string Codigo,
        DateOnly FechaProgramacion,
        DateOnly FechaPropuestaPago,
        string MonedaCodigo,
        decimal ImporteTotal,
        string Estado,
        int CantidadDetalles,
        int CantidadProveedores,
        bool Habilitado
    );

    public sealed record ProgramacionPagoDetalleDto(
        long ProgramacionPagoDetalleId,
        CuentaPorPagarProgramacionDto CuentaPorPagar,
        CuotaProgramacionPagoDto Cuota,
        ProveedorProgramacionPagoDto Proveedor,
        FacturaProgramacionPagoDto Factura,
        decimal ImporteProgramado,
        short Prioridad,
        decimal DescuentoProntoPago
    );

    public sealed record CuentaPorPagarProgramacionDto(
        long CuentaPorPagarId,
        string Codigo,
        string Estado,
        string MonedaCodigo,
        decimal SaldoPendiente,
        bool Bloqueada
    );

    public sealed record CuotaProgramacionPagoDto(
        long CuotaCuentaPorPagarId,
        short NumeroCuota,
        DateOnly FechaVencimiento,
        decimal ImporteCuota,
        decimal SaldoCuota
    );

    public sealed record ProveedorProgramacionPagoDto(
        int ProveedorId,
        string Ruc,
        string Nombre
    );

    public sealed record FacturaProgramacionPagoDto(
        long ComprobanteProveedorId,
        string TipoComprobanteCodigo,
        string Serie,
        string Numero,
        DateOnly FechaEmision,
        decimal ImporteTotal
    );

    public sealed record ProgramacionPagoDetalleRespuestaDto(
        long ProgramacionPagoId,
        string Codigo,
        DateOnly FechaProgramacion,
        DateOnly FechaPropuestaPago,
        string MonedaCodigo,
        decimal ImporteTotal,
        string Estado,
        bool Habilitado,
        IReadOnlyList<ProgramacionPagoDetalleDto> Detalles
    );

    public sealed class CrearProgramacionPagoDto
    {
        public DateOnly FechaProgramacion
        {
            get;
            set;
        }

        public DateOnly FechaPropuestaPago
        {
            get;
            set;
        }

        [Required]
        [StringLength(3, MinimumLength = 3)]
        public string MonedaCodigo
        {
            get;
            set;
        } = string.Empty;

        [Required]
        [MinLength(
            1,
            ErrorMessage =
                "Debe incluir al menos una cuota."
        )]
        public List<CrearProgramacionPagoDetalleDto> Detalles
        {
            get;
            set;
        } = [];
    }

    public sealed class CrearProgramacionPagoDetalleDto
    {
        [Range(
            typeof(long),
            "1",
            "9223372036854775807",
            ErrorMessage =
                "La cuota seleccionada no es válida."
        )]
        public long CuotaCuentaPorPagarId
        {
            get;
            set;
        }

        [Range(
            0.01,
            double.MaxValue,
            ErrorMessage =
                "El importe programado debe ser mayor que cero."
        )]
        public decimal ImporteProgramado
        {
            get;
            set;
        }

        [Range(
            1,
            short.MaxValue,
            ErrorMessage =
                "La prioridad debe ser mayor que cero."
        )]
        public short Prioridad
        {
            get;
            set;
        } = 1;

        [Range(
            0,
            double.MaxValue,
            ErrorMessage =
                "El descuento no puede ser negativo."
        )]
        public decimal DescuentoProntoPago
        {
            get;
            set;
        }
    }

    public sealed record ProgramacionPagoCreadaDto(
        long ProgramacionPagoId,
        string Codigo,
        DateOnly FechaProgramacion,
        DateOnly FechaPropuestaPago,
        string MonedaCodigo,
        decimal ImporteTotal,
        string Estado,
        int CantidadDetalles
    );

    public sealed record EnviarAutorizacionProgramacionPagoDto(
        long ProgramacionPagoId,
        string Codigo,
        string Estado,
        long AutorizacionPagoId,
        int UsuarioAutorizadorId,
        string UsuarioAutorizador,
        short NivelAutorizacion,
        string Decision
    );

    public sealed record AutorizacionPagoDto(
        long AutorizacionPagoId,
        long ProgramacionPagoId,
        int UsuarioAutorizadorId,
        string UsuarioAutorizador,
        short NivelAutorizacion,
        string Decision,
        DateTimeOffset? FechaDecision,
        string? Comentario,
        bool Habilitado
    );

    public sealed class DecidirAutorizacionPagoDto
    {
        [JsonConverter(typeof(DecisionAutorizacionPagoNullableJsonConverter))]
        public DecisionAutorizacionPago? Decision { get; init; }

        [StringLength(500)]
        public string? Comentario { get; init; }

        public string? RowVersion { get; init; }
    }

    public sealed record DecisionAutorizacionPagoRespuestaDto(
        long AutorizacionPagoId,
        long ProgramacionPagoId,
        int UsuarioAutorizadorId,
        short NivelAutorizacion,
        [property: JsonConverter(typeof(DecisionAutorizacionPagoJsonConverter))]
        DecisionAutorizacionPago Decision,
        DateTimeOffset? FechaDecision,
        string? Comentario,
        string EstadoProgramacion,
        string RowVersion,
        string Mensaje
    );

    public sealed class DecisionAutorizacionPagoJsonConverter
        : JsonConverter<DecisionAutorizacionPago>
    {
        public override DecisionAutorizacionPago Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException(
                    "Decision debe ser Aprobada, Rechazada u Observada."
                );
            }

            return reader.GetString() switch
            {
                nameof(DecisionAutorizacionPago.Aprobada) =>
                    DecisionAutorizacionPago.Aprobada,
                nameof(DecisionAutorizacionPago.Rechazada) =>
                    DecisionAutorizacionPago.Rechazada,
                nameof(DecisionAutorizacionPago.Observada) =>
                    DecisionAutorizacionPago.Observada,
                _ => throw new JsonException(
                    "Decision debe ser Aprobada, Rechazada u Observada."
                )
            };
        }

        public override void Write(
            Utf8JsonWriter writer,
            DecisionAutorizacionPago value,
            JsonSerializerOptions options)
        {
            if (value is not DecisionAutorizacionPago.Aprobada and
                not DecisionAutorizacionPago.Rechazada and
                not DecisionAutorizacionPago.Observada)
            {
                throw new JsonException(
                    "Solo se pueden serializar decisiones finales."
                );
            }

            writer.WriteStringValue(value.ToString());
        }
    }

    public sealed class DecisionAutorizacionPagoNullableJsonConverter
        : JsonConverter<DecisionAutorizacionPago?>
    {
        public override DecisionAutorizacionPago? Read(
            ref Utf8JsonReader reader,
            Type typeToConvert,
            JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException(
                    "Decision debe ser Aprobada, Rechazada u Observada."
                );
            }

            return reader.GetString() switch
            {
                nameof(DecisionAutorizacionPago.Aprobada) =>
                    DecisionAutorizacionPago.Aprobada,
                nameof(DecisionAutorizacionPago.Rechazada) =>
                    DecisionAutorizacionPago.Rechazada,
                nameof(DecisionAutorizacionPago.Observada) =>
                    DecisionAutorizacionPago.Observada,
                _ => throw new JsonException(
                    "Decision debe ser Aprobada, Rechazada u Observada."
                )
            };
        }

        public override void Write(
            Utf8JsonWriter writer,
            DecisionAutorizacionPago? value,
            JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            if (value is not DecisionAutorizacionPago.Aprobada and
                not DecisionAutorizacionPago.Rechazada and
                not DecisionAutorizacionPago.Observada)
            {
                throw new JsonException(
                    "Solo se pueden serializar decisiones finales."
                );
            }

            writer.WriteStringValue(value.Value.ToString());
        }
    }
}
