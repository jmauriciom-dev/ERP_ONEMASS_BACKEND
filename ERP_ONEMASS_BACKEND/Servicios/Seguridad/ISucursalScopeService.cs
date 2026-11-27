using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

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

    public static class SucursalScopeExtensions
    {
        /// <summary>
        /// Valida acceso territorial cuando la consulta acepta un sucursalId específico o modo consolidado (null).
        /// El modo consolidado (null) requiere AlcanceGlobalConsulta.
        /// </summary>
        public static async Task<AlcanceTerritorialUsuario> ValidarConsultaSucursalOConsolidadoAsync(
            this ISucursalScopeService sucursalScope,
            int? sucursalId,
            CancellationToken cancellationToken = default)
        {
            if (sucursalId.HasValue)
            {
                await sucursalScope.ValidarConsultaSucursalAsync(sucursalId.Value, cancellationToken);
                return await sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            }

            var alcance = await sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            if (!alcance.AlcanceGlobalConsulta)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "El acceso consolidado sin sucursal específica requiere alcance global.");
            }

            return alcance;
        }

        /// <summary>
        /// Valida acceso operativo territorial cuando la operación acepta un sucursalId específico o consolidado (null).
        /// El modo consolidado (null) requiere AlcanceGlobalOperacion o AlcanceGlobalConsulta.
        /// </summary>
        public static async Task<AlcanceTerritorialUsuario> ValidarOperacionSucursalOConsolidadoAsync(
            this ISucursalScopeService sucursalScope,
            int? sucursalId,
            CancellationToken cancellationToken = default)
        {
            if (sucursalId.HasValue)
            {
                await sucursalScope.ValidarOperacionSucursalAsync(sucursalId.Value, cancellationToken);
                return await sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            }

            var alcance = await sucursalScope.ObtenerAlcanceActualAsync(cancellationToken);
            if (!alcance.AlcanceGlobalOperacion && !alcance.AlcanceGlobalConsulta)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "La operación consolidada sin sucursal específica requiere alcance global.");
            }

            return alcance;
        }

        public static IActionResult MapearErrorHttp(this AlcanceSucursalException ex) => ex.Tipo switch
        {
            TipoErrorAlcanceSucursal.DatosInvalidos => new BadRequestObjectResult(new { mensaje = ex.Message }),
            TipoErrorAlcanceSucursal.NoAutenticado => new UnauthorizedObjectResult(new { mensaje = ex.Message }),
            TipoErrorAlcanceSucursal.AccesoDenegado => new ObjectResult(new { mensaje = ex.Message })
            {
                StatusCode = StatusCodes.Status403Forbidden
            },
            TipoErrorAlcanceSucursal.NoEncontrado => new NotFoundObjectResult(new { mensaje = ex.Message }),
            TipoErrorAlcanceSucursal.NoProcesable => new ObjectResult(new { mensaje = ex.Message })
            {
                StatusCode = StatusCodes.Status422UnprocessableEntity
            },
            _ => new ObjectResult(new { mensaje = ex.Message })
            {
                StatusCode = StatusCodes.Status403Forbidden
            }
        };
    }
}
