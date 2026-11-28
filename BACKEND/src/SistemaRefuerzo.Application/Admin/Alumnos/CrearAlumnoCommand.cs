using MediatR;
using SistemaRefuerzo.Domain.Enums;

namespace SistemaRefuerzo.Application.Admin.Alumnos;

public record CrearAlumnoCommand(
    string CorreoElectronico,
    string Contrasena,
    string Nombres,
    string Apellidos,
    string Grado,
    GrupoInvestigacion Grupo = GrupoInvestigacion.Experimental) : IRequest<Guid>;
