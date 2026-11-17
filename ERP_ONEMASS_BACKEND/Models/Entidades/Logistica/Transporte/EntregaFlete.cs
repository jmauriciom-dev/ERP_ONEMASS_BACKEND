using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;
using ERP_ONEMASS_BACKEND.Models.Entidades.Distribucion;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Logistica.Transporte;

public sealed class EvidenciaEntregaTransporte : EntidadAuditable
{
    public int Id { get; set; }
    public long RecepcionTiendaId { get; set; }

    [DeleteBehavior(DeleteBehavior.Restrict)]
    public RecepcionTienda RecepcionTienda { get; set; } = null!;

    [MaxLength(180)]
    public string NombreArchivo { get; set; } = string.Empty;

    [MaxLength(30)]
    public string TipoContenido { get; set; } = string.Empty;

    public byte[] Contenido { get; set; } = [];
    public int TamanoBytes { get; set; }
}

public sealed class FleteTransporte : EntidadAuditable
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int IdProgramacionTransporte { get; set; }

    [ForeignKey(nameof(IdProgramacionTransporte))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public ProgramacionTransporte ProgramacionTransporte { get; set; } = null!;

    [Precision(18, 2)]
    public decimal Importe { get; set; }

    [MaxLength(3)]
    public string MonedaCodigo { get; set; } = string.Empty;

    [ForeignKey(nameof(MonedaCodigo))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Moneda Moneda { get; set; } = null!;

    [MaxLength(120)]
    public string? Referencia { get; set; }

    [MaxLength(300)]
    public string? Observacion { get; set; }
}
