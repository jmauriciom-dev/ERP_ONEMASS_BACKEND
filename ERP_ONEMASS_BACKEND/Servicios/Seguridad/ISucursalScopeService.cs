using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad
{
    public enum TipoErrorAlcanceSucursal
    {
        DatosInvalidos,
        NoAutenticado,
        AccesoDenegado,
        NoEncontrado,
        NoProcesable
    }

    public sealed class AlcanceSucursalException : Exception
    {
        public AlcanceSucursalException(TipoErrorAlcanceSucursal tipo, string mensaje)
            : base(mensaje)
        {
            Tipo = tipo;
        }

        public TipoErrorAlcanceSucursal Tipo { get; }
    }

    public sealed record SucursalAutorizadaItem(
        int SucursalId,
        string Codigo,
        string Nombre,
        string TipoSucursal,
        bool EsPrincipal,
        bool PuedeConsultar,
        bool PuedeOperar);

    public sealed record AlcanceTerritorialUsuario(
        int UsuarioId,
        bool AlcanceGlobalConsulta,
        bool AlcanceGlobalOperacion,
        bool PuedeVerAlmacenesSinSucursal,
        bool PuedeOperarAlmacenesSinSucursal,
        int? SucursalPrincipalId,
        IReadOnlyList<SucursalAutorizadaItem> Sucursales,
        IReadOnlySet<int> SucursalesConsultaIds,
        IReadOnlySet<int> SucursalesOperacionIds);

    public interface ISucursalScopeService
    {
        Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(
            CancellationToken cancellationToken = default);

        Task<bool> PuedeConsultarSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default);

        Task<bool> PuedeOperarSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default);

        Task ValidarConsultaSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default);

        Task ValidarOperacionSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default);

        Task ValidarConsultaAlmacenAsync(
            int almacenId,
            int? sucursalIdEsperada = null,
            CancellationToken cancellationToken = default);

        Task ValidarOperacionAlmacenAsync(
            int almacenId,
            int? sucursalIdEsperada = null,
            CancellationToken cancellationToken = default);

        IQueryable<Sucursal> AplicarFiltroConsultaSucursales(
            IQueryable<Sucursal> query,
            AlcanceTerritorialUsuario alcance);

        IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(
            IQueryable<Almacen> query,
            AlcanceTerritorialUsuario alcance);
    }
}
