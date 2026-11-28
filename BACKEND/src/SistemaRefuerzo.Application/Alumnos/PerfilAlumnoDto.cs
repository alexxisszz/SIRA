namespace SistemaRefuerzo.Application.Alumnos;

/// <param name="Grupo">"Experimental" o "Control" (diseño cuasi-experimental de la investigación).</param>
public record PerfilAlumnoDto(string Nombres, string Apellidos, string Grado, string Grupo);
