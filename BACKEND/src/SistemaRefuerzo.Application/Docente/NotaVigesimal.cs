using System.Globalization;

namespace SistemaRefuerzo.Application.Reportes.Docente;

/// <summary>
/// El sistema guarda el puntaje de cada evaluación como porcentaje (0-100); la institución y la
/// investigación califican en escala vigesimal (0-20). Misma conversión que usa el frontend: puntaje / 5.
/// </summary>
public static class NotaVigesimal
{
    public static string Formatear(int puntaje) =>
        $"{Math.Round(puntaje / 5.0, 1).ToString("0.#", CultureInfo.InvariantCulture)}/20";
}
