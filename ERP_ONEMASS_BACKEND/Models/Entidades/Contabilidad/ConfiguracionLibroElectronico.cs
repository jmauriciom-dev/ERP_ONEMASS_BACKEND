using System.ComponentModel.DataAnnotations;
using ERP_ONEMASS_BACKEND.Models.Entidades.Base;

namespace ERP_ONEMASS_BACKEND.Models.Entidades.Contabilidad;

public class ConfiguracionLibroElectronico : EntidadAuditable
{
    [Key]
    public int ConfiguracionLibroElectronicoId { get; set; }

    [Required, StringLength(11)]
    public string RucEmpresa { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string RazonSocialEmpresa { get; set; } = string.Empty;

    [Required, StringLength(10)]
    public string Sistema { get; set; } = "PLE"; // PLE | SIRE

    [Required, StringLength(6)]
    public string CodigoLibro { get; set; } = string.Empty; // 140100 | 080100 | 050100 | 060100 | 140400 | 080400

    [Required, StringLength(120)]
    public string NombreLibro { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string VersionEstructura { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string CatalogosSunatUtilizados { get; set; } = "Tabla 2, Tabla 8, Tabla 10, Catálogo 01/06/09/10";

    [Required, StringLength(2)]
    public string CodigoOportunidad { get; set; } = "00";

    [Required, StringLength(1)]
    public string IndicadorOperaciones { get; set; } = "1";

    [Required, StringLength(1)]
    public string IndicadorMoneda { get; set; } = "1";

    [Required, StringLength(2)]
    public string CodigoPlanContable { get; set; } = "01";

    [StringLength(200)]
    public string? RutaOficialReferencia { get; set; }

    public bool Activo { get; set; } = true;
}
