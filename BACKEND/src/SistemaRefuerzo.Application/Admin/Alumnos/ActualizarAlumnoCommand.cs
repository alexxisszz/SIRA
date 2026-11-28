using MediatR;
using SistemaRefuerzo.Domain.Enums;

namespace SistemaRefuerzo.Application.Admin.Alumnos;

public record ActualizarAlumnoCommand(
    Guid AlumnoId,
    string Nombres,
    string Apellidos,
    string Grado,
    GrupoInvestigacion Grupo) : IRequest;
