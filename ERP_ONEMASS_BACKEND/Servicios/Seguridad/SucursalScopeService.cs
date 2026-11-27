using System.Security.Claims;
using ERP_ONEMASS_BACKEND.Data;
using ERP_ONEMASS_BACKEND.Models.Entidades.Maestros;
using ERP_ONEMASS_BACKEND.Models.Entidades.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace ERP_ONEMASS_BACKEND.Servicios.Seguridad
{
    /// <summary>
    /// Servicio central Scoped para resolver y validar el alcance territorial
    /// por Sucursal y Almacén del usuario autenticado durante el request HTTP actual.
    /// </summary>
    public class SucursalScopeService : ISucursalScopeService
    {
        private const string RolGestorMaestros = "GESTOR_MAESTROS";

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ApplicationDbContext _context;
        private Task<AlcanceTerritorialUsuario>? _alcanceCacheTask;

        public SucursalScopeService(
            IHttpContextAccessor httpContextAccessor,
            ApplicationDbContext context)
        {
            _httpContextAccessor = httpContextAccessor;
            _context = context;
        }

        public Task<AlcanceTerritorialUsuario> ObtenerAlcanceActualAsync(
            CancellationToken cancellationToken = default)
        {
            _alcanceCacheTask ??= ResolverAlcanceInternoAsync(cancellationToken);
            return _alcanceCacheTask;
        }

        public async Task<IReadOnlyList<SucursalAutorizadaItem>> ObtenerSucursalesPermitidasAsync(
            CancellationToken cancellationToken = default)
        {
            var alcance = await ObtenerAlcanceActualAsync(cancellationToken);
            return alcance.Sucursales;
        }

        public async Task<bool> PuedeConsultarSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default)
        {
            if (sucursalId <= 0)
            {
                return false;
            }

            var sucursalActiva = await _context.Sucursal
                .AsNoTracking()
                .AnyAsync(s => s.Id == sucursalId && s.Habilitado && s.Activo, cancellationToken);

            if (!sucursalActiva)
            {
                return false;
            }

            var alcance = await ObtenerAlcanceActualAsync(cancellationToken);
            return alcance.AlcanceGlobalConsulta || alcance.SucursalesConsultaIds.Contains(sucursalId);
        }

        public async Task<bool> PuedeOperarSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default)
        {
            if (sucursalId <= 0)
            {
                return false;
            }

            var sucursalActiva = await _context.Sucursal
                .AsNoTracking()
                .AnyAsync(s => s.Id == sucursalId && s.Habilitado && s.Activo, cancellationToken);

            if (!sucursalActiva)
            {
                return false;
            }

            var alcance = await ObtenerAlcanceActualAsync(cancellationToken);
            return alcance.AlcanceGlobalOperacion || alcance.SucursalesOperacionIds.Contains(sucursalId);
        }

        public async Task ValidarConsultaSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default)
        {
            if (sucursalId <= 0)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.DatosInvalidos,
                    "El identificador de la sucursal no es válido.");
            }

            var sucursal = await _context.Sucursal
                .AsNoTracking()
                .Where(s => s.Id == sucursalId)
                .Select(s => new { s.Id, s.Activo, s.Habilitado })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoEncontrado,
                    $"No existe la sucursal {sucursalId}.");

            if (!sucursal.Habilitado || !sucursal.Activo)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoProcesable,
                    $"La sucursal {sucursalId} se encuentra inactiva o deshabilitada.");
            }

            var alcance = await ObtenerAlcanceActualAsync(cancellationToken);
            if (!alcance.AlcanceGlobalConsulta && !alcance.SucursalesConsultaIds.Contains(sucursalId))
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tienes permiso para consultar la sucursal solicitada.");
            }
        }

        public async Task ValidarOperacionSucursalAsync(
            int sucursalId,
            CancellationToken cancellationToken = default)
        {
            if (sucursalId <= 0)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.DatosInvalidos,
                    "El identificador de la sucursal no es válido.");
            }

            var sucursal = await _context.Sucursal
                .AsNoTracking()
                .Where(s => s.Id == sucursalId)
                .Select(s => new { s.Id, s.Activo, s.Habilitado })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoEncontrado,
                    $"No existe la sucursal {sucursalId}.");

            if (!sucursal.Habilitado || !sucursal.Activo)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoProcesable,
                    $"La sucursal {sucursalId} se encuentra inactiva o deshabilitada.");
            }

            var alcance = await ObtenerAlcanceActualAsync(cancellationToken);
            if (!alcance.AlcanceGlobalOperacion && !alcance.SucursalesOperacionIds.Contains(sucursalId))
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tiene permiso para operar en la sucursal seleccionada.");
            }
        }

        public async Task ValidarConsultaAlmacenAsync(
            int almacenId,
            int? sucursalIdEsperada = null,
            CancellationToken cancellationToken = default)
        {
            var almacen = await CargarYValidarAlmacenBaseAsync(almacenId, sucursalIdEsperada, cancellationToken);
            var alcance = await ObtenerAlcanceActualAsync(cancellationToken);

            if (!almacen.SucursalId.HasValue)
            {
                if (!alcance.PuedeVerAlmacenesSinSucursal)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "No tienes permiso para consultar almacenes sin sucursal asignada.");
                }

                return;
            }

            if (!almacen.SucursalActiva)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoProcesable,
                    "La sucursal asociada al almacén se encuentra inactiva o deshabilitada.");
            }

            if (!alcance.AlcanceGlobalConsulta && !alcance.SucursalesConsultaIds.Contains(almacen.SucursalId.Value))
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tienes permiso para consultar el almacén solicitado.");
            }
        }

        public async Task ValidarOperacionAlmacenAsync(
            int almacenId,
            int? sucursalIdEsperada = null,
            CancellationToken cancellationToken = default)
        {
            var almacen = await CargarYValidarAlmacenBaseAsync(almacenId, sucursalIdEsperada, cancellationToken);
            var alcance = await ObtenerAlcanceActualAsync(cancellationToken);

            if (!almacen.SucursalId.HasValue)
            {
                if (!alcance.PuedeOperarAlmacenesSinSucursal)
                {
                    throw new AlcanceSucursalException(
                        TipoErrorAlcanceSucursal.AccesoDenegado,
                        "No tienes permiso para operar sobre almacenes sin sucursal asignada.");
                }

                return;
            }

            if (!almacen.SucursalActiva)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoProcesable,
                    "La sucursal asociada al almacén se encuentra inactiva o deshabilitada.");
            }

            if (!alcance.AlcanceGlobalOperacion && !alcance.SucursalesOperacionIds.Contains(almacen.SucursalId.Value))
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "No tienes permiso para operar en el almacén solicitado.");
            }
        }

        public IQueryable<Sucursal> AplicarFiltroConsultaSucursales(
            IQueryable<Sucursal> query,
            AlcanceTerritorialUsuario alcance)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(alcance);

            if (alcance.AlcanceGlobalConsulta)
            {
                return query;
            }

            var permitidas = alcance.SucursalesConsultaIds;
            return query.Where(s => permitidas.Contains(s.Id));
        }

        public IQueryable<Almacen> AplicarFiltroConsultaAlmacenes(
            IQueryable<Almacen> query,
            AlcanceTerritorialUsuario alcance)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(alcance);

            if (alcance.AlcanceGlobalConsulta && alcance.PuedeVerAlmacenesSinSucursal)
            {
                return query;
            }

            if (alcance.AlcanceGlobalConsulta)
            {
                return query.Where(a => a.SucursalId != null);
            }

            var permitidas = alcance.SucursalesConsultaIds;
            if (alcance.PuedeVerAlmacenesSinSucursal)
            {
                return query.Where(a => a.SucursalId == null || permitidas.Contains(a.SucursalId.Value));
            }

            return query.Where(a => a.SucursalId != null && permitidas.Contains(a.SucursalId.Value));
        }

        private async Task<AlcanceTerritorialUsuario> ResolverAlcanceInternoAsync(
            CancellationToken cancellationToken)
        {
            var principal = _httpContextAccessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoAutenticado,
                    "Sesión no autenticada.");
            }

            var claimId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(claimId, out var usuarioId) || usuarioId <= 0)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "La identidad del usuario autenticado no contiene un UsuarioId válido.");
            }

            var usuarioActivo = await _context.Usuario
                .AsNoTracking()
                .AnyAsync(
                    u => u.UsuarioId == usuarioId && u.Habilitado && u.EstadoCodigo == "ACTIVO",
                    cancellationToken);

            if (!usuarioActivo)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "El usuario autenticado no se encuentra activo o habilitado.");
            }

            var esAccesoPruebas = principal.IsInRole(RolesErp.AccesoGeneralPruebas);
            var esAdminErp = principal.IsInRole(RolesErp.Administrador);
            var esGerencia = principal.IsInRole(RolesErp.Gerencia);
            var esAuditor = principal.IsInRole(RolesErp.Auditor);
            var esGestorMaestros = principal.IsInRole(RolGestorMaestros);

            // Reglas centralizadas de alcance global (Sección 12 y 14):
            // - ACCESO_GENERAL_PRUEBAS y ADMIN_ERP: consulta y operación global, incluido almacenes sin sucursal.
            // - GERENCIA y AUDITOR: consulta global (incluyendo almacenes sin sucursal), sin operación global.
            // - GESTOR_MAESTROS: puede ver y asignar sucursal a almacenes sin sucursal y consultar el catálogo
            //   de sucursales para administración maestra, pero NO recibe operación territorial global en
            //   módulos transaccionales (Inventario, Recepciones, Distribución).
            var alcanceGlobalConsulta =
                esAccesoPruebas || esAdminErp || esGerencia || esAuditor || esGestorMaestros;

            var alcanceGlobalOperacion =
                esAccesoPruebas || esAdminErp;

            var puedeVerAlmacenesSinSucursal =
                esAccesoPruebas || esAdminErp || esGerencia || esAuditor || esGestorMaestros;

            var puedeOperarAlmacenesSinSucursal =
                esAccesoPruebas || esAdminErp || esGestorMaestros;

            var ahora = DateTime.UtcNow;

            var asignacionesVigentes = await _context.UsuarioSucursal
                .AsNoTracking()
                .Where(us => us.UsuarioId == usuarioId
                             && us.Habilitado
                             && us.FechaInicio <= ahora
                             && (us.FechaFin == null || us.FechaFin >= ahora)
                             && us.Usuario.Habilitado
                             && us.Usuario.EstadoCodigo == "ACTIVO"
                             && us.Sucursal.Habilitado
                             && us.Sucursal.Activo
                             && us.PuedeConsultar)
                .Select(us => new
                {
                    us.SucursalId,
                    us.Sucursal.Codigo,
                    us.Sucursal.Nombre,
                    us.Sucursal.TipoSucursal,
                    us.EsPrincipal,
                    us.PuedeConsultar,
                    PuedeOperar = us.PuedeOperar && us.PuedeConsultar
                })
                .OrderByDescending(us => us.EsPrincipal)
                .ThenBy(us => us.Codigo)
                .ToListAsync(cancellationToken);

            List<SucursalAutorizadaItem> sucursales;

            if (alcanceGlobalConsulta)
            {
                var todasActivas = await _context.Sucursal
                    .AsNoTracking()
                    .Where(s => s.Habilitado && s.Activo)
                    .OrderBy(s => s.Codigo)
                    .Select(s => new
                    {
                        s.Id,
                        s.Codigo,
                        s.Nombre,
                        s.TipoSucursal
                    })
                    .ToListAsync(cancellationToken);

                var mapaAsignaciones = asignacionesVigentes
                    .ToDictionary(a => a.SucursalId);

                sucursales = todasActivas
                    .Select(s =>
                    {
                        var tieneAsignacion = mapaAsignaciones.TryGetValue(s.Id, out var asig);
                        var esPrincipal = tieneAsignacion && asig!.EsPrincipal;
                        var puedeOperar = alcanceGlobalOperacion || (tieneAsignacion && asig!.PuedeOperar);

                        return new SucursalAutorizadaItem(
                            s.Id,
                            s.Codigo,
                            s.Nombre,
                            s.TipoSucursal,
                            esPrincipal,
                            PuedeConsultar: true,
                            PuedeOperar: puedeOperar);
                    })
                    .OrderByDescending(s => s.EsPrincipal)
                    .ThenBy(s => s.Codigo)
                    .ToList();
            }
            else
            {
                sucursales = asignacionesVigentes
                    .Select(a => new SucursalAutorizadaItem(
                        a.SucursalId,
                        a.Codigo,
                        a.Nombre,
                        a.TipoSucursal,
                        a.EsPrincipal,
                        a.PuedeConsultar,
                        a.PuedeOperar))
                    .ToList();
            }

            var consultaIds = sucursales
                .Where(s => s.PuedeConsultar)
                .Select(s => s.SucursalId)
                .ToHashSet();

            var operacionIds = sucursales
                .Where(s => s.PuedeOperar && s.PuedeConsultar)
                .Select(s => s.SucursalId)
                .ToHashSet();

            int? sucursalPrincipalId = sucursales.FirstOrDefault(s => s.EsPrincipal)?.SucursalId
                ?? (sucursales.Count == 1 ? sucursales[0].SucursalId : null);

            return new AlcanceTerritorialUsuario(
                UsuarioId: usuarioId,
                AlcanceGlobalConsulta: alcanceGlobalConsulta,
                AlcanceGlobalOperacion: alcanceGlobalOperacion,
                PuedeVerAlmacenesSinSucursal: puedeVerAlmacenesSinSucursal,
                PuedeOperarAlmacenesSinSucursal: puedeOperarAlmacenesSinSucursal,
                SucursalPrincipalId: sucursalPrincipalId,
                Sucursales: sucursales,
                SucursalesConsultaIds: consultaIds,
                SucursalesOperacionIds: operacionIds);
        }

        private sealed record EstadoAlmacenTerritorial(
            int Id,
            bool Activo,
            int? SucursalId,
            bool SucursalActiva);

        private async Task<EstadoAlmacenTerritorial> CargarYValidarAlmacenBaseAsync(
            int almacenId,
            int? sucursalIdEsperada,
            CancellationToken cancellationToken)
        {
            if (almacenId <= 0)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.DatosInvalidos,
                    "El identificador del almacén no es válido.");
            }

            if (sucursalIdEsperada.HasValue && sucursalIdEsperada.Value <= 0)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.DatosInvalidos,
                    "El identificador de la sucursal no es válido.");
            }

            var almacen = await _context.Almacen
                .AsNoTracking()
                .Where(a => a.Id == almacenId && a.Habilitado)
                .Select(a => new EstadoAlmacenTerritorial(
                    a.Id,
                    a.Activo,
                    a.SucursalId,
                    a.Sucursal != null && a.Sucursal.Habilitado && a.Sucursal.Activo))
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoEncontrado,
                    $"No existe el almacén {almacenId}.");

            if (!almacen.Activo)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.NoProcesable,
                    $"El almacén {almacenId} se encuentra inactivo.");
            }

            if (sucursalIdEsperada.HasValue && almacen.SucursalId != sucursalIdEsperada.Value)
            {
                throw new AlcanceSucursalException(
                    TipoErrorAlcanceSucursal.AccesoDenegado,
                    "El almacén solicitado pertenece a otra sucursal y está fuera del alcance.");
            }

            return almacen;
        }
    }
}
