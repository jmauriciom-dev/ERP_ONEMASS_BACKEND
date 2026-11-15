using System.Data;
using Microsoft.EntityFrameworkCore;
using ERP_ONEMASS_BACKEND.Data;

namespace ERP_ONEMASS_BACKEND.Data.AccesoDatos.Inventario
{
    public class MovimientoKardexDto
    {
        public int Id { get; set; }
        public string Fecha { get; set; } = string.Empty;
        public string DocRef { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Tipo { get; set; } = "INGRESO";
        public string TipoMovimientoFormal { get; set; } = "Ingreso por compra";
        public decimal Precio { get; set; }
        public string Zona { get; set; } = "seco";
        public string Lote { get; set; } = string.Empty;
        public string Vencimiento { get; set; } = string.Empty;
        public decimal StockActual { get; set; }
        public string Estado { get; set; } = "Optimo";
        public decimal SaldoInicialCant { get; set; }
        public decimal SaldoInicialSoles { get; set; }
        public decimal CantidadMovimiento { get; set; }
        public decimal CostoUnitario { get; set; }
        public decimal CostoTotalMovimiento { get; set; }
        public decimal SaldoFinalCant { get; set; }
        public decimal SaldoFinalSoles { get; set; }
    }

    public class RegistroUbicacionDto
    {
        public string OrdenCompra { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public decimal Cantidad { get; set; }
        public decimal CostoUnitario { get; set; }
        public string Lote { get; set; } = string.Empty;
        public string Vencimiento { get; set; } = string.Empty;
        public string Zona { get; set; } = "seco";
    }

    public class ItemMermaDto
    {
        public string Sku { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string? Lote { get; set; }
        public decimal Precio { get; set; }
        public decimal ConteoFisico { get; set; }
        public decimal Diferencia { get; set; }
    }

    public class RegularizarMermaDto
    {
        public string TipoMerma { get; set; } = "AUDITORIA";
        public string Observaciones { get; set; } = string.Empty;
        public List<ItemMermaDto> ItemsConDiferencia { get; set; } = new();
    }

    public class DAInventario
    {
        private readonly ApplicationDbContext _context;

        public DAInventario(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task AsegurarTablaAsync()
        {
            const string sql = @"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='KardexMovimientosPO03' AND xtype='U')
                BEGIN
                    CREATE TABLE KardexMovimientosPO03 (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        Fecha NVARCHAR(20) NOT NULL,
                        DocRef NVARCHAR(80) NOT NULL,
                        Sku NVARCHAR(50) NOT NULL,
                        Descripcion NVARCHAR(200) NOT NULL,
                        Tipo NVARCHAR(20) NOT NULL,
                        TipoMovimientoFormal NVARCHAR(80) NOT NULL,
                        Precio DECIMAL(18,2) NOT NULL,
                        Zona NVARCHAR(20) NOT NULL,
                        Lote NVARCHAR(50) NOT NULL,
                        Vencimiento NVARCHAR(20) NOT NULL,
                        StockActual DECIMAL(18,2) NOT NULL,
                        Estado NVARCHAR(30) NOT NULL,
                        SaldoInicialCant DECIMAL(18,2) NOT NULL,
                        SaldoInicialSoles DECIMAL(18,2) NOT NULL,
                        CantidadMovimiento DECIMAL(18,2) NOT NULL,
                        CostoUnitario DECIMAL(18,2) NOT NULL,
                        CostoTotalMovimiento DECIMAL(18,2) NOT NULL,
                        SaldoFinalCant DECIMAL(18,2) NOT NULL,
                        SaldoFinalSoles DECIMAL(18,2) NOT NULL
                    );
                END";
            await _context.Database.ExecuteSqlRawAsync(sql);
        }

        /// <summary>
        /// Sincroniza el nuevo Stock Final y el descuento/ingreso directamente en las tablas
        /// relacionales de la BD en Azure (Productos, StockUbicaciones y Lotes).
        /// </summary>
        private async Task SincronizarStockEnTablasBDAsync(
            string skuNorm,
            string codigoLote,
            decimal cantidadMovimiento,
            decimal nuevoStockFinalTotal,
            decimal costoPromedioVigente,
            bool esSalida)
        {
            decimal delta = esSalida ? -Math.Abs(cantidadMovimiento) : Math.Abs(cantidadMovimiento);

            const string sqlSync = @"
                DECLARE @ProdId INT;
                SELECT TOP 1 @ProdId = Id FROM Productos WHERE UPPER(LTRIM(RTRIM(SKU))) = @p0;

                -- 1. Si la tabla Productos tiene columna StockActual, la actualiza con el nuevo Saldo Final
                IF COL_LENGTH('Productos', 'StockActual') IS NOT NULL
                BEGIN
                    EXEC sp_executesql 
                        N'UPDATE Productos SET StockActual = @s WHERE UPPER(LTRIM(RTRIM(SKU))) = @k',
                        N'@s DECIMAL(18,2), @k NVARCHAR(50)',
                        @s = @p1, @k = @p0;
                END

                IF @ProdId IS NOT NULL
                BEGIN
                    -- 2. Actualizar StockUbicaciones en la BD (descuenta o suma el movimiento)
                    IF OBJECT_ID('StockUbicaciones', 'U') IS NOT NULL
                    BEGIN
                        IF COL_LENGTH('StockUbicaciones', 'Cantidad') IS NOT NULL
                            EXEC sp_executesql N'UPDATE StockUbicaciones SET Cantidad = CASE WHEN Cantidad + @d < 0 THEN 0 ELSE Cantidad + @d END WHERE ProductoId = @pid', N'@d DECIMAL(18,2), @pid INT', @d = @p2, @pid = @ProdId;
                        ELSE IF COL_LENGTH('StockUbicaciones', 'StockActual') IS NOT NULL
                            EXEC sp_executesql N'UPDATE StockUbicaciones SET StockActual = @s WHERE ProductoId = @pid', N'@s DECIMAL(18,2), @pid INT', @s = @p1, @pid = @ProdId;
                        ELSE IF COL_LENGTH('StockUbicaciones', 'StockDisponible') IS NOT NULL
                            EXEC sp_executesql N'UPDATE StockUbicaciones SET StockDisponible = CASE WHEN StockDisponible + @d < 0 THEN 0 ELSE StockDisponible + @d END WHERE ProductoId = @pid', N'@d DECIMAL(18,2), @pid INT', @d = @p2, @pid = @ProdId;
                    END

                    -- 3. Actualizar tabla Lotes en la BD (descuenta del lote específico afectado por la merma)
                    IF OBJECT_ID('Lotes', 'U') IS NOT NULL
                    BEGIN
                        IF COL_LENGTH('Lotes', 'CantidadActual') IS NOT NULL
                            EXEC sp_executesql N'UPDATE Lotes SET CantidadActual = CASE WHEN CantidadActual + @d < 0 THEN 0 ELSE CantidadActual + @d END WHERE ProductoId = @pid AND (CodigoLote = @lote OR NumeroLote = @lote OR @lote = '''')', N'@d DECIMAL(18,2), @pid INT, @lote NVARCHAR(50)', @d = @p2, @pid = @ProdId, @lote = @p3;
                        ELSE IF COL_LENGTH('Lotes', 'CantidadDisponible') IS NOT NULL
                            EXEC sp_executesql N'UPDATE Lotes SET CantidadDisponible = CASE WHEN CantidadDisponible + @d < 0 THEN 0 ELSE CantidadDisponible + @d END WHERE ProductoId = @pid', N'@d DECIMAL(18,2), @pid INT', @d = @p2, @pid = @ProdId;
                        ELSE IF COL_LENGTH('Lotes', 'StockActual') IS NOT NULL
                            EXEC sp_executesql N'UPDATE Lotes SET StockActual = CASE WHEN StockActual + @d < 0 THEN 0 ELSE StockActual + @d END WHERE ProductoId = @pid', N'@d DECIMAL(18,2), @pid INT', @d = @p2, @pid = @ProdId;
                    END
                END";

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    sqlSync,
                    skuNorm,
                    nuevoStockFinalTotal,
                    delta,
                    codigoLote ?? string.Empty);
            }
            catch
            {
                // Si alguna tabla opcional aún no fue migrada, KardexMovimientosPO03 mantiene el descuento exacto
            }
        }

        public async Task<List<MovimientoKardexDto>> ListarKardexAsync()
        {
            await AsegurarTablaAsync();
            var lista = new List<MovimientoKardexDto>();
            var conn = _context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT Id, Fecha, DocRef, Sku, Descripcion, Tipo, TipoMovimientoFormal,
                       Precio, Zona, Lote, Vencimiento, StockActual, Estado,
                       SaldoInicialCant, SaldoInicialSoles, CantidadMovimiento,
                       CostoUnitario, CostoTotalMovimiento, SaldoFinalCant, SaldoFinalSoles
                FROM KardexMovimientosPO03
                ORDER BY Id DESC";

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                lista.Add(MapearReader(reader));
            }
            return lista;
        }

        public async Task<MovimientoKardexDto?> ObtenerPorIdAsync(int id)
        {
            await AsegurarTablaAsync();
            var conn = _context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT * FROM KardexMovimientosPO03 WHERE Id = @id";
            var param = cmd.CreateParameter();
            param.ParameterName = "@id";
            param.Value = id;
            cmd.Parameters.Add(param);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapearReader(reader);
            }
            return null;
        }

        public async Task<(MovimientoKardexDto movimiento, decimal nuevoCostoPromedio)> RegistrarUbicacionAsync(RegistroUbicacionDto dto)
        {
            await AsegurarTablaAsync();
            string skuNorm = dto.Sku.Trim().ToUpper();
            string loteNorm = dto.Lote.Trim().ToUpper();

            var existentes = await ListarKardexAsync();
            var ultimoSku = existentes.FirstOrDefault(x => x.Sku.ToUpper() == skuNorm);

            string nombreProducto = ultimoSku?.Descripcion ?? $"Producto {skuNorm}";
            var prodMaestro = await _context.Set<Models.Entidades.Maestros.Producto>()
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.SKU.ToUpper() == skuNorm);
            if (prodMaestro != null)
            {
                nombreProducto = prodMaestro.Nombre;
            }

            decimal saldoIniCant = ultimoSku?.SaldoFinalCant ?? 0m;
            decimal saldoIniSoles = ultimoSku?.SaldoFinalSoles ?? 0m;

            decimal cantMov = dto.Cantidad;
            decimal costoCompra = dto.CostoUnitario;
            decimal costoTotalMov = Math.Round(cantMov * costoCompra, 2);

            decimal saldoFinCant = saldoIniCant + cantMov;
            decimal saldoFinSoles = Math.Round(saldoIniSoles + costoTotalMov, 2);
            decimal costoPromedioNuevo = saldoFinCant > 0
                ? Math.Round(saldoFinSoles / saldoFinCant, 2)
                : costoCompra;

            string fechaHoy = DateTime.UtcNow.AddHours(-5).ToString("yyyy-MM-dd");
            string estadoStock = saldoFinCant <= 15 ? "Quiebre Stock" : "Optimo";

            const string sqlInsert = @"
                INSERT INTO KardexMovimientosPO03
                (Fecha, DocRef, Sku, Descripcion, Tipo, TipoMovimientoFormal, Precio, Zona, Lote, Vencimiento,
                 StockActual, Estado, SaldoInicialCant, SaldoInicialSoles, CantidadMovimiento,
                 CostoUnitario, CostoTotalMovimiento, SaldoFinalCant, SaldoFinalSoles)
                VALUES
                (@p0, @p1, @p2, @p3, 'INGRESO', 'Ingreso por compra', @p4, @p5, @p6, @p7,
                 @p8, @p9, @p10, @p11, @p12, @p13, @p14, @p15, @p16)";

            await _context.Database.ExecuteSqlRawAsync(sqlInsert,
                fechaHoy,
                dto.OrdenCompra.Trim().ToUpper(),
                skuNorm,
                nombreProducto,
                costoPromedioNuevo,
                string.IsNullOrWhiteSpace(dto.Zona) ? "seco" : dto.Zona.Trim().ToLower(),
                loteNorm,
                dto.Vencimiento,
                saldoFinCant,
                estadoStock,
                saldoIniCant,
                saldoIniSoles,
                cantMov,
                costoCompra,
                costoTotalMov,
                saldoFinCant,
                saldoFinSoles
            );

            // Actualiza también todos los registros previos de ese SKU en KardexMovimientosPO03 para reflejar el StockActual vigente
            await _context.Database.ExecuteSqlRawAsync(
                "UPDATE KardexMovimientosPO03 SET StockActual = {0}, Estado = {1} WHERE UPPER(Sku) = {2}",
                saldoFinCant, estadoStock, skuNorm);

            // Sincroniza el nuevo stock en Productos, StockUbicaciones y Lotes de la BD
            await SincronizarStockEnTablasBDAsync(skuNorm, loteNorm, cantMov, saldoFinCant, costoPromedioNuevo, esSalida: false);

            var actualizado = (await ListarKardexAsync()).First();
            return (actualizado, costoPromedioNuevo);
        }

        public async Task<int> RegularizarMermaAsync(RegularizarMermaDto payload)
        {
            await AsegurarTablaAsync();
            int procesados = 0;
            string fechaHoy = DateTime.UtcNow.AddHours(-5).ToString("yyyy-MM-dd");
            string docRef = $"MERMA-{payload.TipoMerma.Trim().ToUpper()}";

            foreach (var item in payload.ItemsConDiferencia)
            {
                decimal cantSalida = Math.Abs(item.Diferencia);
                if (cantSalida <= 0) continue;

                string skuNorm = item.Sku.Trim().ToUpper();
                var existentes = await ListarKardexAsync();
                var ultimo = existentes.FirstOrDefault(x => x.Sku.ToUpper() == skuNorm);

                decimal saldoIniCant = ultimo?.SaldoFinalCant ?? (item.ConteoFisico + cantSalida);
                decimal costoPromVigente = ultimo != null && ultimo.SaldoFinalCant > 0
                    ? Math.Round(ultimo.SaldoFinalSoles / ultimo.SaldoFinalCant, 2)
                    : item.Precio;
                decimal saldoIniSoles = ultimo?.SaldoFinalSoles ?? Math.Round(saldoIniCant * costoPromVigente, 2);

                decimal costoTotalSalida = Math.Round(cantSalida * costoPromVigente, 2);
                decimal saldoFinCant = Math.Max(0, saldoIniCant - cantSalida);
                decimal saldoFinSoles = Math.Max(0, Math.Round(saldoIniSoles - costoTotalSalida, 2));
                string estadoStock = saldoFinCant <= 15 ? "Quiebre Stock" : "Optimo";
                string loteAfectado = !string.IsNullOrWhiteSpace(item.Lote)
                    ? item.Lote.Trim().ToUpper()
                    : (ultimo?.Lote ?? "AJUSTE");

                const string sqlInsert = @"
                    INSERT INTO KardexMovimientosPO03
                    (Fecha, DocRef, Sku, Descripcion, Tipo, TipoMovimientoFormal, Precio, Zona, Lote, Vencimiento,
                     StockActual, Estado, SaldoInicialCant, SaldoInicialSoles, CantidadMovimiento,
                     CostoUnitario, CostoTotalMovimiento, SaldoFinalCant, SaldoFinalSoles)
                    VALUES
                    (@p0, @p1, @p2, @p3, 'SALIDA', 'Salida por merma / auditoría', @p4, @p5, @p6, @p7,
                     @p8, @p9, @p10, @p11, @p12, @p13, @p14, @p15, @p16)";

                await _context.Database.ExecuteSqlRawAsync(sqlInsert,
                    fechaHoy,
                    docRef,
                    skuNorm,
                    ultimo?.Descripcion ?? item.Descripcion,
                    costoPromVigente,
                    ultimo?.Zona ?? "seco",
                    loteAfectado,
                    ultimo?.Vencimiento ?? fechaHoy,
                    saldoFinCant,
                    estadoStock,
                    saldoIniCant,
                    saldoIniSoles,
                    cantSalida,
                    costoPromVigente,
                    costoTotalSalida,
                    saldoFinCant,
                    saldoFinSoles
                );

                // Actualiza el StockActual del producto en la tabla de Kardex de la BD
                await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE KardexMovimientosPO03 SET StockActual = {0}, Estado = {1} WHERE UPPER(Sku) = {2}",
                    saldoFinCant, estadoStock, skuNorm);

                // Descuenta el stock directamente en las tablas Productos, StockUbicaciones y Lotes de la BD en Azure
                await SincronizarStockEnTablasBDAsync(skuNorm, loteAfectado, cantSalida, saldoFinCant, costoPromVigente, esSalida: true);

                procesados++;
            }

            return procesados;
        }

        public async Task<bool> EliminarMovimientoAsync(int id)
        {
            await AsegurarTablaAsync();
            int filas = await _context.Database.ExecuteSqlRawAsync(
                "DELETE FROM KardexMovimientosPO03 WHERE Id = {0}", id);
            return filas > 0;
        }

        private static MovimientoKardexDto MapearReader(IDataReader r)
        {
            return new MovimientoKardexDto
            {
                Id = Convert.ToInt32(r["Id"]),
                Fecha = r["Fecha"]?.ToString() ?? "",
                DocRef = r["DocRef"]?.ToString() ?? "",
                Sku = r["Sku"]?.ToString() ?? "",
                Descripcion = r["Descripcion"]?.ToString() ?? "",
                Tipo = r["Tipo"]?.ToString() ?? "INGRESO",
                TipoMovimientoFormal = r["TipoMovimientoFormal"]?.ToString() ?? "",
                Precio = Convert.ToDecimal(r["Precio"]),
                Zona = r["Zona"]?.ToString() ?? "seco",
                Lote = r["Lote"]?.ToString() ?? "",
                Vencimiento = r["Vencimiento"]?.ToString() ?? "",
                StockActual = Convert.ToDecimal(r["StockActual"]),
                Estado = r["Estado"]?.ToString() ?? "Optimo",
                SaldoInicialCant = Convert.ToDecimal(r["SaldoInicialCant"]),
                SaldoInicialSoles = Convert.ToDecimal(r["SaldoInicialSoles"]),
                CantidadMovimiento = Convert.ToDecimal(r["CantidadMovimiento"]),
                CostoUnitario = Convert.ToDecimal(r["CostoUnitario"]),
                CostoTotalMovimiento = Convert.ToDecimal(r["CostoTotalMovimiento"]),
                SaldoFinalCant = Convert.ToDecimal(r["SaldoFinalCant"]),
                SaldoFinalSoles = Convert.ToDecimal(r["SaldoFinalSoles"])
            };
        }
    }
}