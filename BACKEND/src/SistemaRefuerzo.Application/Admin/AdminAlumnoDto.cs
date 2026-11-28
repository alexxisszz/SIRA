namespace SistemaRefuerzo.Application.Admin;

/// <param name="Grupo">"Experimental" o "Control" (diseño cuasi-experimental de la investigación).</param>
public record AdminAlumnoDto(
    Guid AlumnoId,
    Guid UsuarioId,
    string CorreoElectronico,
    bool Activo,
    string Nombres,
    string Apellidos,
    string Grado,
    string Grupo);
