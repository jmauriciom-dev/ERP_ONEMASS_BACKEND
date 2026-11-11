using System.Text.RegularExpressions;

namespace ERP_ONEMASS_BACKEND.Servicios;

public record GuiaSunat(bool Valida, Dictionary<string, decimal>? CantidadesPorSku);

public interface ISunatService
{
    GuiaSunat ConsultarGuia(string serie, string numero, IReadOnlyDictionary<string, decimal> cantidadesOC);
}
public class SunatSimulado : ISunatService
{
    public GuiaSunat ConsultarGuia(string serie, string numero, IReadOnlyDictionary<string, decimal> cantidadesOC)
    {
        var formatoOk = Regex.IsMatch(serie, "^T[A-Z0-9]{3}$") && Regex.IsMatch(numero, @"^\d{1,8}$");
        if (!formatoOk)
            return new GuiaSunat(false, null);

        var cantidades = new Dictionary<string, decimal>(cantidadesOC);

        if (serie == "T001" && numero == "004562" && cantidades.ContainsKey("10047"))
            cantidades["10047"] += 20;

        return new GuiaSunat(true, cantidades);
    }
}