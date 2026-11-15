using System.Data;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.ActivosFijos
{
    public class ActivoFijoVistaDto
    {
        public int Id { get; set; }
        public string CodigoPatrimonial { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public int ClaseActivoId { get; set; }
        public string ClaseActivo { get; set; } = string.Empty;
        public int VidaUtilMeses { get; set; }
        public decimal TasaAnual { get; set; }
        public string DocumentoOrigen { get; set; } = string.Empty;
        public string AreaUbicacion { get; set; } = string.Empty;
        public string Custodio { get; set; } = string.Empty;
        public string FechaAdquisicion { get; set; } = string.Empty;
        public decimal ValorAdquisicion { get; set; }
        public decimal ValorResidual { get; set; }
        public decimal DepreciacionAcumulada { get; set; }
        public decimal ValorNetoLibros { get; set; }
        public string Estado { get; set; } = "PENDIENTE_CAPITALIZAR";
    }

    public class AltaActivoFijoDto
    {
        public string Nombre { get; set; } = string.Empty;
        public int ClaseActivoId { get; set; } = 1;
        public string Marca { get; set; } = string.Empty;
        public string DocumentoOrigen { get; set; } = string.Empty;
        public string CustodioResponsable { get; set; } = string.Empty;
        public string AreaUbicacion { get; set; } = string.Empty;
        public decimal ValorAdquisicion { get; set; }
        public decimal ValorResidual { get; set; }
    }

    public class CapitalizarActivoDto
    {
        public decimal CostosAdicionalesCapitalizables { get; set; }
    }

    public class TransferirActivoDto
    {
        public string NuevoCustodio { get; set; } = string.Empty;
        public string NuevaAreaUbicacion { get; set; } = string.Empty;
        public string Motivo { get; set; } = string.Empty;
    }

    public class CalcularDepreciacionDto
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
    }

    public class BajaActivoDto
    {
        public string MotivoBaja { get; set; } = string.Empty;
    }

    public class DAActivoFijo
    {
        private readonly ApplicationDbContext _context;

        public DAActivoFijo(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task AsegurarTablaAsync()
        {
            const string sql = @"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='ActivosFijosPatrimonioPO03' AND xtype='U')
                BEGIN
                    CREATE TABLE ActivosFijosPatrimonioPO03 (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        CodigoPatrimonial NVARCHAR(40) NOT NULL,
                        Nombre NVARCHAR(200) NOT NULL,
                        Marca NVARCHAR(100) NOT NULL,
                        ClaseActivoId INT NOT NULL,
                        ClaseActivo NVARCHAR(150) NOT NULL,
                        VidaUtilMeses INT NOT NULL,
                        TasaAnual DECIMAL(18,2) NOT NULL,
                        DocumentoOrigen NVARCHAR(100) NOT NULL,
                        AreaUbicacion NVARCHAR(150) NOT NULL,
                        Custodio NVARCHAR(150) NOT NULL,
                        FechaAdquisicion NVARCHAR(20) NOT NULL,
                        ValorAdquisicion DECIMAL(18,2) NOT NULL,
                        ValorResidual DECIMAL(18,2) NOT NULL,
                        DepreciacionAcumulada DECIMAL(18,2) NOT NULL,
                        ValorNetoLibros DECIMAL(18,2) NOT NULL,
                        Estado NVARCHAR(40) NOT NULL
                    );
                END";
            await _context.Database.ExecuteSqlRawAsync(sql);
        }

        public async Task<List<ActivoFijoVistaDto>> ListarAsync()
        {
            await AsegurarTablaAsync();
            var lista = new List<ActivoFijoVistaDto>();
            var conn = _context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM ActivosFijosPatrimonioPO03 ORDER BY Id DESC";

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(Mapear(reader));
            }
            return lista;
        }

        public async Task<ActivoFijoVistaDto?> ObtenerPorIdAsync(int id)
        {
            await AsegurarTablaAsync();
            var conn = _context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM ActivosFijosPatrimonioPO03 WHERE Id = @id";
            var p = cmd.CreateParameter();
            p.ParameterName = "@id";
            p.Value = id;
            cmd.Parameters.Add(p);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return Mapear(reader);
            }
            return null;
        }

        public async Task<ActivoFijoVistaDto> CrearAltaAsync(AltaActivoFijoDto dto)
        {
            await AsegurarTablaAsync();
            var actuales = await ListarAsync();
            int correlativo = actuales.Count + 1;
            string codigo = $"AF-2026-{correlativo:D4}";

            string nombreClase = dto.ClaseActivoId switch
            {
                2 => "Equipos de Cómputo y Terminales POS",
                3 => "Racks Metálicos, Góndolas y Mobiliario",
                _ => "Equipos de Refrigeración y Cámaras Frío"
            };
            int vidaUtilMeses = dto.ClaseActivoId == 2 ? 48 : 120;
            decimal tasaAnual = dto.ClaseActivoId == 2 ? 25m : 10m;
            string fechaHoy = DateTime.UtcNow.AddHours(-5).ToString("yyyy-MM-dd");

            const string sql = @"
                INSERT INTO ActivosFijosPatrimonioPO03
                (CodigoPatrimonial, Nombre, Marca, ClaseActivoId, ClaseActivo, VidaUtilMeses, TasaAnual,
                 DocumentoOrigen, AreaUbicacion, Custodio, FechaAdquisicion, ValorAdquisicion,
                 ValorResidual, DepreciacionAcumulada, ValorNetoLibros, Estado)
                VALUES
                (@p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8, @p9, @p10, @p11, @p12, 0, @p13, 'PENDIENTE_CAPITALIZAR')";

            await _context.Database.ExecuteSqlRawAsync(sql,
                codigo,
                dto.Nombre.Trim(),
                dto.Marca.Trim(),
                dto.ClaseActivoId,
                nombreClase,
                vidaUtilMeses,
                tasaAnual,
                dto.DocumentoOrigen.Trim().ToUpper(),
                dto.AreaUbicacion.Trim(),
                dto.CustodioResponsable.Trim(),
                fechaHoy,
                dto.ValorAdquisicion,
                dto.ValorResidual,
                dto.ValorAdquisicion
            );

            return (await ListarAsync()).First();
        }

        public async Task<ActivoFijoVistaDto?> CapitalizarAsync(int id, decimal costosAdicionales)
        {
            await AsegurarTablaAsync();
            var af = await ObtenerPorIdAsync(id);
            if (af == null) return null;

            decimal nuevoValorAdq = af.ValorAdquisicion + costosAdicionales;
            decimal nuevoValorNeto = nuevoValorAdq - af.DepreciacionAcumulada;

            await _context.Database.ExecuteSqlRawAsync(
                "UPDATE ActivosFijosPatrimonioPO03 SET Estado = 'ACTIVO', ValorAdquisicion = {0}, ValorNetoLibros = {1} WHERE Id = {2}",
                nuevoValorAdq, nuevoValorNeto, id);

            return await ObtenerPorIdAsync(id);
        }

        public async Task<ActivoFijoVistaDto?> TransferirAsync(int id, string nuevoCustodio, string nuevaArea)
        {
            await AsegurarTablaAsync();
            var af = await ObtenerPorIdAsync(id);
            if (af == null) return null;

            await _context.Database.ExecuteSqlRawAsync(
                "UPDATE ActivosFijosPatrimonioPO03 SET Custodio = {0}, AreaUbicacion = {1} WHERE Id = {2}",
                nuevoCustodio.Trim(), nuevaArea.Trim(), id);

            return await ObtenerPorIdAsync(id);
        }

        public async Task<decimal> EjecutarDepreciacionMensualAsync()
        {
            await AsegurarTablaAsync();
            var activos = await ListarAsync();
            decimal totalDepreciadoMes = 0m;

            foreach (var af in activos.Where(a => a.Estado == "ACTIVO" && a.ValorNetoLibros > a.ValorResidual))
            {
                int meses = af.VidaUtilMeses > 0 ? af.VidaUtilMeses : 60;
                decimal baseDepreciable = af.ValorAdquisicion - af.ValorResidual;
                decimal cuotaMensual = Math.Round(baseDepreciable / meses, 2);

                decimal nuevaAcumulada = Math.Min(baseDepreciable, af.DepreciacionAcumulada + cuotaMensual);
                decimal nuevoNeto = Math.Max(af.ValorResidual, af.ValorAdquisicion - nuevaAcumulada);
                string nuevoEstado = nuevoNeto <= af.ValorResidual ? "DEPRECIADO_TOTAL" : "ACTIVO";

                await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE ActivosFijosPatrimonioPO03 SET DepreciacionAcumulada = {0}, ValorNetoLibros = {1}, Estado = {2} WHERE Id = {3}",
                    nuevaAcumulada, nuevoNeto, nuevoEstado, af.Id);

                totalDepreciadoMes += cuotaMensual;
            }

            return totalDepreciadoMes;
        }

        public async Task<ActivoFijoVistaDto?> DarDeBajaAsync(int id)
        {
            await AsegurarTablaAsync();
            var af = await ObtenerPorIdAsync(id);
            if (af == null) return null;

            await _context.Database.ExecuteSqlRawAsync(
                "UPDATE ActivosFijosPatrimonioPO03 SET Estado = 'DADO_DE_BAJA' WHERE Id = {0}", id);

            return await ObtenerPorIdAsync(id);
        }

        public async Task<bool> EliminarAsync(int id)
        {
            await AsegurarTablaAsync();
            int filas = await _context.Database.ExecuteSqlRawAsync(
                "DELETE FROM ActivosFijosPatrimonioPO03 WHERE Id = {0}", id);
            return filas > 0;
        }

        private static ActivoFijoVistaDto Mapear(IDataReader r)
        {
            return new ActivoFijoVistaDto
            {
                Id = Convert.ToInt32(r["Id"]),
                CodigoPatrimonial = r["CodigoPatrimonial"]?.ToString() ?? "",
                Nombre = r["Nombre"]?.ToString() ?? "",
                Marca = r["Marca"]?.ToString() ?? "",
                ClaseActivoId = Convert.ToInt32(r["ClaseActivoId"]),
                ClaseActivo = r["ClaseActivo"]?.ToString() ?? "",
                VidaUtilMeses = Convert.ToInt32(r["VidaUtilMeses"]),
                TasaAnual = Convert.ToDecimal(r["TasaAnual"]),
                DocumentoOrigen = r["DocumentoOrigen"]?.ToString() ?? "",
                AreaUbicacion = r["AreaUbicacion"]?.ToString() ?? "",
                Custodio = r["Custodio"]?.ToString() ?? "",
                FechaAdquisicion = r["FechaAdquisicion"]?.ToString() ?? "",
                ValorAdquisicion = Convert.ToDecimal(r["ValorAdquisicion"]),
                ValorResidual = Convert.ToDecimal(r["ValorResidual"]),
                DepreciacionAcumulada = Convert.ToDecimal(r["DepreciacionAcumulada"]),
                ValorNetoLibros = Convert.ToDecimal(r["ValorNetoLibros"]),
                Estado = r["Estado"]?.ToString() ?? "ACTIVO"
            };
        }
    }
}