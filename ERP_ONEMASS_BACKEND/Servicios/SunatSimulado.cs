using System.Text.RegularExpressions;

namespace ERP_ONEMASS_BACKEND.Servicios;

public record GuiaSunat(bool Valida, Dictionary<string, int>? CantidadesPorSku);

public interface ISunatService
{
    GuiaSunat ConsultarGuia(string serie, string numero, IReadOnlyDictionary<string, int> cantidadesOC);
}

// Simulación de la consulta a SUNAT. Se reemplaza cuando exista la conexión real.
public class SunatSimulado : ISunatService
{
    public GuiaSunat ConsultarGuia(string serie, string numero, IReadOnlyDictionary<string, int> cantidadesOC)
    {
        // Guía de remisión remitente: serie T + 3 caracteres y número de hasta 8 dígitos
        var formatoOk = Regex.IsMatch(serie, "^T[A-Z0-9]{3}$") && Regex.IsMatch(numero, @"^\d{1,8}$");
        if (!formatoOk)
            return new GuiaSunat(false, null);

        // Una guía válida trae las mismas cantidades de la OC...
        var cantidades = new Dictionary<string, int>(cantidadesOC);

        // ...salvo la guía de demostración (la misma del frontend): la leche llega con 20 de más
        if (serie == "T001" && numero == "004562" && cantidades.ContainsKey("10047"))
            cantidades["10047"] += 20;

        return new GuiaSunat(true, cantidades);
    }
}