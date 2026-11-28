using SistemaRefuerzo.Domain.Enums;

namespace SistemaRefuerzo.Domain.Entities;

public class Alumno
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string Nombres { get; private set; } = null!;
    public string Apellidos { get; private set; } = null!;
    public string Grado { get; private set; } = null!;
    public GrupoInvestigacion Grupo { get; private set; } = GrupoInvestigacion.Experimental;

    private Alumno() { }

    public Alumno(Guid usuarioId, string nombres, string apellidos, string grado)
    {
        Id = Guid.NewGuid();
        UsuarioId = usuarioId;
        Nombres = nombres;
        Apellidos = apellidos;
        Grado = grado;
    }

    public bool EsGrupoControl => Grupo == GrupoInvestigacion.Control;

    public void CambiarGrupo(GrupoInvestigacion grupo) => Grupo = grupo;

    public void ActualizarDatos(string nombres, string apellidos, string grado)
    {
        Nombres = nombres;
        Apellidos = apellidos;
        Grado = grado;
    }
}