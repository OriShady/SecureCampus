
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    // Servicio encargado de generar constancias en PDF: de inscripcion o de
    // estudios con promedio. Solo se generan a partir de una solicitud
    // autorizada por el jefe de carrera.
    public class ConstanciaPdfService
    {
        public byte[] GenerarConstancia(ConstanciaDTO datos)
        {
            bool conPromedio = datos.Tipo == TipoSolicitud.ConstanciaEstudiosConPromedio;

            var documento = Document.Create(contenedor =>
            {
                contenedor.Page(pagina =>
                {
                    // Configuracion general del documento.
                    pagina.Size(PageSizes.A4);
                    pagina.Margin(50);

                    // Encabezado.
                    pagina.Header()
                        .AlignCenter()
                        .Text("SECURECAMPUS")
                        .FontSize(20)
                        .Bold();

                    // Contenido de la constancia.
                    pagina.Content()
                        .PaddingVertical(30)
                        .Column(columna =>
                        {
                            columna.Spacing(20);

                            columna.Item()
                                .AlignCenter()
                                .Text(conPromedio ? "CONSTANCIA DE ESTUDIOS CON PROMEDIO" : "CONSTANCIA DE INSCRIPCION")
                                .FontSize(16)
                                .Bold();

                            columna.Item()
                                .Text(
                                    $"Por medio de la presente se hace constar que " +
                                    $"{datos.NombreEstudiante}, con numero de control " +
                                    $"{datos.NumeroControl}, se encuentra actualmente " +
                                    $"inscrito(a) como estudiante de la carrera de " +
                                    $"{datos.Carrera}, cursando el semestre " +
                                    $"{datos.Semestre}."
                                )
                                .FontSize(12)
                                .LineHeight(1.5f);

                            if (conPromedio)
                            {
                                columna.Item()
                                    .Text(DatosAcademicos(datos))
                                    .FontSize(12)
                                    .LineHeight(1.5f);
                            }

                            columna.Item()
                                .Text(
                                    $"Fecha de expedicion: " +
                                    $"{datos.FechaExpedicion:dd/MM/yyyy}"
                                )
                                .FontSize(11);

                            // Datos de la autorizacion.
                            columna.Item()
                                .PaddingTop(30)
                                .Column(autorizacion =>
                                {
                                    autorizacion.Spacing(4);
                                    autorizacion.Item().Text($"Folio: {datos.Folio}").FontSize(10).Bold();
                                    autorizacion.Item().Text($"Autorizo: {datos.AutorizadoPor}").FontSize(10);
                                    autorizacion.Item().Text("Jefatura de Carrera").FontSize(10);
                                });
                        });

                    // Pie de pagina.
                    pagina.Footer()
                        .AlignCenter()
                        .Text("SecureCampus - Sistema de Gestion Escolar")
                        .FontSize(9);
                });
            });

            // Genera el archivo PDF.
            return documento.GeneratePdf();
        }

        // Parrafo con los datos academicos registrados al aprobar la solicitud.
        private static string DatosAcademicos(ConstanciaDTO datos)
        {
            string creditos = datos.CreditosPlan is int plan && plan > 0
                ? $"{datos.CreditosAcumulados} de los {plan} creditos de su plan de estudios " +
                  $"({Math.Min(100, Math.Round(datos.CreditosAcumulados * 100m / plan, 0))} % de avance)"
                : $"{datos.CreditosAcumulados} creditos";

            string promedio = datos.PromedioGeneral.HasValue
                ? $"con un promedio general de {datos.PromedioGeneral.Value:0.##} en escala de 0 a 100"
                : "sin materias concluidas para calcular un promedio general";

            return $"A la fecha de expedicion ha aprobado {datos.MateriasAprobadas} materia(s), " +
                   $"con {creditos}, {promedio}.";
        }
    }
}
