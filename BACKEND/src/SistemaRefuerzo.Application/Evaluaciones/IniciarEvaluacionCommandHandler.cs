using MediatR;
using SistemaRefuerzo.Application.Common.Exceptions;
using SistemaRefuerzo.Application.Common.Interfaces;
using SistemaRefuerzo.Domain.Entities;
using SistemaRefuerzo.Domain.Enums;

namespace SistemaRefuerzo.Application.Evaluaciones;

public class IniciarEvaluacionCommandHandler(
    ITemaRepository temaRepository,
    IUsuarioRepository usuarioRepository,
    IEvaluacionRepository evaluacionRepository,
    IPreguntaRepository preguntaRepository,
    ProgresoTemaService progresoTemaService,
    IUnitOfWork unitOfWork) : IRequestHandler<IniciarEvaluacionCommand, Guid>
{
    private static readonly TimeSpan TiempoEsperaEntreIntentos = TimeSpan.Zero;
    private const int CantidadPreguntasPorEvaluacion = 10;
    private const int PreguntasPorIndicadorEnPruebaDeFicha = 5;

    public async Task<Guid> Handle(IniciarEvaluacionCommand request, CancellationToken cancellationToken)
    {
        var tema = await temaRepository.ObtenerPorIdAsync(request.TemaId, cancellationToken)
            ?? throw new NotFoundException(nameof(Tema), request.TemaId);

        var alumno = await usuarioRepository.ObtenerAlumnoPorUsuarioIdAsync(request.UsuarioId, cancellationToken)
            ?? throw new NotFoundException(nameof(Alumno), request.UsuarioId);

        if (!await progresoTemaService.TemaDesbloqueadoAsync(tema, alumno.Id, cancellationToken))
            throw new ReglaDeNegocioException("Debes aprobar la prueba final del tema anterior para acceder a este tema.");

        if (alumno.EsGrupoControl)
            await ValidarFlujoGrupoControlAsync(request, alumno.Id, cancellationToken);
        else
            await ValidarRequisitoPrevioAsync(request, alumno.Id, cancellationToken);

        var ultimaEvaluacion = await evaluacionRepository.ObtenerUltimaFinalizadaAsync(
            alumno.Id, tema.Id, request.Tipo, request.Nivel, cancellationToken);
        if (ultimaEvaluacion?.FechaFin is DateTime fechaFin)
        {
            var proximoIntentoDisponible = fechaFin.Add(TiempoEsperaEntreIntentos);
            if (proximoIntentoDisponible > DateTime.UtcNow)
            {
                var horasRestantes = Math.Ceiling((proximoIntentoDisponible - DateTime.UtcNow).TotalHours);
                throw new ReglaDeNegocioException(
                    $"Ya realizaste esta evaluación recientemente. Podrás repetirla en aproximadamente {horasRestantes} hora(s).");
            }
        }

        var preguntasDisponibles = request.Nivel is NivelDesempeno nivelPool
            ? await preguntaRepository.ObtenerPorTemaYNivelAsync(tema.Id, nivelPool, cancellationToken)
            : await preguntaRepository.ObtenerPorTemaAsync(tema.Id, cancellationToken);

        // La prueba de entrada y la final alimentan la ficha (D1): se toman las mismas preguntas
        // por indicador (I1, I2, I3) para que cada nota se calcule sobre igual cantidad de ítems.
        var preguntasAsignadas = request.Nivel is null && AlimentaFicha(request.Tipo)
            ? SeleccionarBalanceadasPorIndicador(preguntasDisponibles)
            : preguntasDisponibles
                .OrderBy(_ => Guid.NewGuid())
                .Take(CantidadPreguntasPorEvaluacion)
                .Select(p => p.Id);

        var evaluacion = new Evaluacion(tema.Id, alumno.Id, request.Tipo, preguntasAsignadas, request.Nivel);

        evaluacionRepository.Agregar(evaluacion);
        await unitOfWork.GuardarCambiosAsync(cancellationToken);

        return evaluacion.Id;
    }

    private static bool AlimentaFicha(TipoEvaluacion tipo) =>
        tipo is TipoEvaluacion.Diagnostica or TipoEvaluacion.Final;

    private static IEnumerable<Guid> SeleccionarBalanceadasPorIndicador(IEnumerable<Pregunta> preguntas) =>
        preguntas
            .GroupBy(p => p.Indicador)
            .SelectMany(g => g.OrderBy(_ => Guid.NewGuid()).Take(PreguntasPorIndicadorEnPruebaDeFicha))
            .OrderBy(_ => Guid.NewGuid())
            .Select(p => p.Id);

    /// <summary>
    /// El grupo de control no usa el sistema: solo rinde la prueba de entrada (pretest) y,
    /// una vez completada esta, la prueba final (postest), sin pasar por los niveles.
    /// </summary>
    private async Task ValidarFlujoGrupoControlAsync(IniciarEvaluacionCommand request, Guid alumnoId, CancellationToken cancellationToken)
    {
        if (request.Tipo is not (TipoEvaluacion.Diagnostica or TipoEvaluacion.Final))
            throw new ReglaDeNegocioException("Tu grupo solo rinde la prueba de entrada y la prueba final.");

        // El pretest y el postest se rinden una sola vez.
        var yaRendida = await evaluacionRepository.ObtenerUltimaFinalizadaAsync(
            alumnoId, request.TemaId, request.Tipo, null, cancellationToken);
        if (yaRendida is not null)
            throw new ReglaDeNegocioException("Ya rendiste esta prueba.");

        if (request.Tipo == TipoEvaluacion.Final)
        {
            var entrada = await evaluacionRepository.ObtenerUltimaFinalizadaAsync(
                alumnoId, request.TemaId, TipoEvaluacion.Diagnostica, null, cancellationToken);
            if (entrada is null)
                throw new ReglaDeNegocioException("Debes completar la prueba de entrada antes de rendir la prueba final.");
        }
    }

    private async Task ValidarRequisitoPrevioAsync(IniciarEvaluacionCommand request, Guid alumnoId, CancellationToken cancellationToken)
    {
        switch (request.Tipo)
        {
            case TipoEvaluacion.Diagnostica:
                return;

            case TipoEvaluacion.PorNivel when request.Nivel == NivelDesempeno.Basico:
                var diagnostico = await evaluacionRepository.ObtenerUltimaFinalizadaAsync(
                    alumnoId, request.TemaId, TipoEvaluacion.Diagnostica, null, cancellationToken);
                if (diagnostico is null)
                    throw new ReglaDeNegocioException("Debes completar la prueba de entrada del tema antes de rendir una evaluación por nivel.");
                return;

            case TipoEvaluacion.PorNivel when request.Nivel == NivelDesempeno.Intermedio:
                await ExigirAprobacionAsync(alumnoId, request.TemaId, NivelDesempeno.Basico, "Básico", cancellationToken);
                return;

            case TipoEvaluacion.PorNivel when request.Nivel == NivelDesempeno.Avanzado:
                await ExigirAprobacionAsync(alumnoId, request.TemaId, NivelDesempeno.Intermedio, "Intermedio", cancellationToken);
                return;

            case TipoEvaluacion.Final:
                await ExigirAprobacionAsync(alumnoId, request.TemaId, NivelDesempeno.Avanzado, "Avanzado", cancellationToken);
                return;

            default:
                return;
        }
    }

    private async Task ExigirAprobacionAsync(
        Guid alumnoId, Guid temaId, NivelDesempeno nivelRequerido, string nombreNivel, CancellationToken cancellationToken)
    {
        var aprobado = await progresoTemaService.EstaAprobadaAsync(
            alumnoId, temaId, TipoEvaluacion.PorNivel, nivelRequerido, ProgresoTemaService.PuntajeAprobacionNivel, cancellationToken);
        if (!aprobado)
            throw new ReglaDeNegocioException($"Debes aprobar el nivel {nombreNivel} antes de continuar.");
    }
}
