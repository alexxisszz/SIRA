namespace SistemaRefuerzo.Domain.Enums;

/// <summary>
/// Grupo del diseño cuasi-experimental. El grupo Experimental usa el sistema completo;
/// el grupo de Control solo rinde la prueba de entrada (pretest) y la prueba final (postest).
/// </summary>
public enum GrupoInvestigacion
{
    Experimental,
    Control,
}
