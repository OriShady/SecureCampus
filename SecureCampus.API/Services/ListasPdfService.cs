using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SecureCampus.API.Models;

namespace SecureCampus.API.Services
{
    // Genera en PDF las listas de un grupo para el profesor:
    //   Conformidad    · nombre del estudiante y espacio para su firma de conformidad.
    //   Asistencia     · formato para registrar la asistencia por sesion.
    //   Calificaciones · parciales, promedio final y situacion.
    //   Diagnostico    · formato de evaluacion diagnostica.
    public class ListasPdfService
    {
        // Calificacion minima para aprobar una materia.
        public const int CalificacionMinimaAprobatoria = 70;

        // Sesiones que caben en una hoja de asistencia.
        private const int SesionesAsistencia = 24;

        // Naranja de acento de la interfaz (orange-500) y su tono claro (orange-50).
        private const string Naranja = "#F97316";
        private const string NaranjaClaro = "#FFF7ED";

        private static readonly Dictionary<TipoLista, (string Titulo, string Instrucciones)> Textos = new()
        {
            [TipoLista.Conformidad] = (
                "LISTA DE CONFORMIDAD DE CALIFICACIONES",
                "Cada estudiante firma de conformidad con las calificaciones obtenidas en la materia. Cualquier aclaracion debe hacerse antes de firmar."),
            [TipoLista.Asistencia] = (
                "LISTA DE ASISTENCIA",
                "Anote la fecha de cada sesion y marque: / asistencia, X falta, R retardo, J falta justificada."),
            [TipoLista.Calificaciones] = (
                "LISTA DE CALIFICACIONES",
                $"El promedio final se calcula cuando estan capturados todos los parciales. Calificacion minima aprobatoria: {CalificacionMinimaAprobatoria}."),
            [TipoLista.Diagnostico] = (
                "LISTA DE EVALUACION DIAGNOSTICA",
                "Registre el resultado de la evaluacion diagnostica (0 a 100) y observaciones sobre los conocimientos previos del alumno."),
        };

        public byte[] Generar(TipoLista tipo, ListaGrupoDTO datos)
        {
            var (titulo, instrucciones) = Textos[tipo];

            return Document.Create(contenedor =>
            {
                contenedor.Page(pagina =>
                {
                    pagina.Size(PageSizes.A4.Landscape());
                    pagina.Margin(28);
                    pagina.DefaultTextStyle(estilo => estilo.FontSize(9));

                    pagina.Header().Element(c => Encabezado(c, titulo, datos));

                    pagina.Content().PaddingVertical(8).Column(columna =>
                    {
                        columna.Spacing(8);
                        columna.Item().Text(instrucciones).FontSize(8).Italic().FontColor(Colors.Grey.Darken2);

                        columna.Item().Element(c =>
                        {
                            switch (tipo)
                            {
                                case TipoLista.Conformidad: TablaConformidad(c, datos); break;
                                case TipoLista.Asistencia: TablaAsistencia(c, datos); break;
                                case TipoLista.Calificaciones: TablaCalificaciones(c, datos); break;
                                default: TablaDiagnostico(c, datos); break;
                            }
                        });

                        if (tipo == TipoLista.Calificaciones)
                        {
                            columna.Item().Element(c => ResumenCalificaciones(c, datos));
                        }

                        columna.Item().PaddingTop(30).Element(c => Firmas(c, datos));
                    });

                    pagina.Footer().Column(pie =>
                    {
                        pie.Item().LineHorizontal(1).LineColor(Naranja);

                        pie.Item().PaddingTop(3).Row(fila =>
                        {
                            fila.RelativeItem()
                                .Text("Documento de apoyo generado por SecureCampus; no sustituye las listas oficiales de la institucion.")
                                .FontSize(7).FontColor(Colors.Grey.Darken1);

                            fila.ConstantItem(80).AlignRight().Text(texto =>
                            {
                                texto.DefaultTextStyle(e => e.FontSize(7).FontColor(Colors.Grey.Darken1));
                                texto.Span("Pagina ");
                                texto.CurrentPageNumber();
                                texto.Span(" de ");
                                texto.TotalPages();
                            });
                        });
                    });
                });
            }).GeneratePdf();
        }

        // ---------------------------------------------------------------
        // Encabezado comun: institucion, titulo y datos del grupo.
        // ---------------------------------------------------------------
        private static void Encabezado(IContainer contenedor, string titulo, ListaGrupoDTO datos)
        {
            contenedor.Column(columna =>
            {
                columna.Item().Row(fila =>
                {
                    fila.RelativeItem().Column(c =>
                    {
                        c.Item().Text("SECURECAMPUS").FontSize(14).Bold().FontColor(Colors.Blue.Darken4);
                        // Barra corta naranja, como bajo el titulo del inicio de sesion.
                        c.Item().PaddingVertical(2).Width(40).Height(2.5f).Background(Naranja);
                        c.Item().Text("Sistema de Gestion Escolar").FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
                    fila.RelativeItem().AlignRight().AlignMiddle().Text(titulo).FontSize(12).Bold().FontColor(Colors.Blue.Darken4);
                });

                columna.Item().PaddingTop(5).LineHorizontal(2).LineColor(Naranja);

                // Datos del grupo en un recuadro con acento naranja a la izquierda.
                columna.Item().PaddingTop(6).Element(c => RecuadroNaranja(c, recuadro => recuadro.Row(fila =>
                {
                    fila.RelativeItem(3).Column(c =>
                    {
                        c.Item().Text(t => { t.Span("Materia / grupo: ").Bold(); t.Span(datos.Materia); });
                        c.Item().Text(t => { t.Span("Carrera: ").Bold(); t.Span(datos.Carrera); });
                    });
                    fila.RelativeItem(2).Column(c =>
                    {
                        c.Item().Text(t =>
                        {
                            t.Span("Profesor: ").Bold();
                            t.Span(datos.Profesor);
                            if (!string.IsNullOrEmpty(datos.ProfesorNumeroControl)) t.Span($" ({datos.ProfesorNumeroControl})");
                        });
                        c.Item().Text(t => { t.Span("Parciales: ").Bold(); t.Span(datos.CantidadParciales.ToString()); });
                    });
                    fila.RelativeItem(1).Column(c =>
                    {
                        c.Item().Text(t => { t.Span("Alumnos: ").Bold(); t.Span(datos.Alumnos.Count.ToString()); });
                        c.Item().Text(t => { t.Span("Emision: ").Bold(); t.Span(datos.FechaEmision.ToString("dd/MM/yyyy")); });
                    });
                })));
            });
        }

        // Recuadro con fondo naranja claro y una barra naranja a la izquierda.
        private static void RecuadroNaranja(IContainer contenedor, Action<IContainer> contenido)
        {
            contenedor.Row(fila =>
            {
                fila.ConstantItem(3).Background(Naranja);
                fila.RelativeItem().Background(NaranjaClaro).PaddingVertical(5).PaddingHorizontal(8).Element(contenido);
            });
        }

        // ---------------------------------------------------------------
        // Tablas de cada lista.
        // ---------------------------------------------------------------

        // Columnas iniciales comunes: numero, numero de control y nombre.
        private static void ColumnasAlumno(TableColumnsDefinitionDescriptor columnas)
        {
            columnas.ConstantColumn(24);
            columnas.ConstantColumn(62);
            columnas.RelativeColumn();
        }

        private static void EncabezadosAlumno(TableCellDescriptor encabezado)
        {
            encabezado.Cell().Element(CeldaTitulo).Text("N.º");
            encabezado.Cell().Element(CeldaTitulo).Text("No. control");
            encabezado.Cell().Element(CeldaTitulo).Text("Nombre del alumno");
        }

        // Franja naranja bajo los titulos; se repite en cada pagina con el encabezado.
        private static void FranjaNaranja(TableCellDescriptor encabezado, uint columnas)
        {
            encabezado.Cell().ColumnSpan(columnas).Height(2).Background(Naranja);
        }

        private static void CeldasAlumno(TableDescriptor tabla, int indice, AlumnoListaDTO alumno, float altura)
        {
            tabla.Cell().Element(c => Celda(c, altura, indice)).AlignCenter().Text((indice + 1).ToString());
            tabla.Cell().Element(c => Celda(c, altura, indice)).Text(alumno.NumeroControl);
            tabla.Cell().Element(c => Celda(c, altura, indice)).Text(t => NombreAlumno(t, alumno));
        }

        private static void NombreAlumno(TextDescriptor texto, AlumnoListaDTO alumno)
        {
            texto.Span(alumno.Nombre);
            if (alumno.Baja) texto.Span("  (baja)").FontColor(Colors.Red.Darken2).Italic();
        }

        private static void TablaCalificaciones(IContainer contenedor, ListaGrupoDTO datos)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    ColumnasAlumno(columnas);
                    for (int p = 0; p < datos.CantidadParciales; p++) columnas.ConstantColumn(36);
                    columnas.ConstantColumn(50);
                    columnas.ConstantColumn(72);
                });

                tabla.Header(encabezado =>
                {
                    EncabezadosAlumno(encabezado);
                    for (int p = 1; p <= datos.CantidadParciales; p++) encabezado.Cell().Element(CeldaTitulo).Text($"P{p}");
                    encabezado.Cell().Element(CeldaTitulo).Text("Final");
                    encabezado.Cell().Element(CeldaTitulo).Text("Situacion");
                    FranjaNaranja(encabezado, (uint)(3 + datos.CantidadParciales + 2));
                });

                for (int i = 0; i < datos.Alumnos.Count; i++)
                {
                    var alumno = datos.Alumnos[i];
                    int fila = i;
                    CeldasAlumno(tabla, fila, alumno, 16);

                    foreach (var valor in alumno.Parciales)
                    {
                        CeldaCalificacion(tabla, valor, 16, fila);
                    }

                    CeldaCalificacion(tabla, alumno.Final, 16, fila, negrita: true);

                    var (situacion, color) = Situacion(alumno.Final);
                    tabla.Cell().Element(c => Celda(c, 16, fila)).AlignCenter().Text(situacion).FontColor(color);
                }
            });
        }

        // Solo el nombre del estudiante y un renglon amplio para su firma.
        private static void TablaConformidad(IContainer contenedor, ListaGrupoDTO datos)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    columnas.RelativeColumn();
                    columnas.RelativeColumn();
                });

                tabla.Header(encabezado =>
                {
                    encabezado.Cell().Element(CeldaTitulo).Text("Nombre del estudiante");
                    encabezado.Cell().Element(CeldaTitulo).Text("Firma de conformidad");
                    FranjaNaranja(encabezado, 2);
                });

                for (int i = 0; i < datos.Alumnos.Count; i++)
                {
                    var alumno = datos.Alumnos[i];
                    int fila = i;
                    tabla.Cell().Element(c => Celda(c, 30, fila)).Text(t => NombreAlumno(t, alumno));
                    tabla.Cell().Element(c => Celda(c, 30, fila));
                }
            });
        }

        private static void TablaAsistencia(IContainer contenedor, ListaGrupoDTO datos)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    ColumnasAlumno(columnas);
                    for (int s = 0; s < SesionesAsistencia; s++) columnas.ConstantColumn(19);
                    columnas.ConstantColumn(32);
                });

                tabla.Header(encabezado =>
                {
                    EncabezadosAlumno(encabezado);
                    for (int s = 1; s <= SesionesAsistencia; s++) encabezado.Cell().Element(CeldaTitulo).Text(s.ToString()).FontSize(7);
                    encabezado.Cell().Element(CeldaTitulo).Text("Faltas").FontSize(7);
                    FranjaNaranja(encabezado, 3 + SesionesAsistencia + 1);

                    // Renglon en blanco para escribir la fecha de cada sesion.
                    encabezado.Cell().ColumnSpan(3).Element(c => Celda(c, 26, 0)).AlignRight().Text("Fecha (dd/mm)").FontSize(7).Italic().FontColor(Naranja);
                    for (int s = 0; s <= SesionesAsistencia; s++) encabezado.Cell().Element(c => Celda(c, 26, 0));
                });

                for (int i = 0; i < datos.Alumnos.Count; i++)
                {
                    int fila = i;
                    CeldasAlumno(tabla, fila, datos.Alumnos[i], 16);
                    for (int s = 0; s <= SesionesAsistencia; s++) tabla.Cell().Element(c => Celda(c, 16, fila));
                }
            });
        }

        private static void TablaDiagnostico(IContainer contenedor, ListaGrupoDTO datos)
        {
            contenedor.Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    ColumnasAlumno(columnas);
                    columnas.ConstantColumn(70);
                    columnas.RelativeColumn(1.3f);
                });

                tabla.Header(encabezado =>
                {
                    EncabezadosAlumno(encabezado);
                    encabezado.Cell().Element(CeldaTitulo).Text("Resultado (0-100)");
                    encabezado.Cell().Element(CeldaTitulo).Text("Observaciones");
                    FranjaNaranja(encabezado, 5);
                });

                for (int i = 0; i < datos.Alumnos.Count; i++)
                {
                    int fila = i;
                    CeldasAlumno(tabla, fila, datos.Alumnos[i], 20);
                    tabla.Cell().Element(c => Celda(c, 20, fila));
                    tabla.Cell().Element(c => Celda(c, 20, fila));
                }
            });
        }

        // Resumen del grupo al final de la lista de calificaciones.
        private static void ResumenCalificaciones(IContainer contenedor, ListaGrupoDTO datos)
        {
            var finales = datos.Alumnos.Where(a => a.Final.HasValue).Select(a => a.Final!.Value).ToList();
            int aprobados = finales.Count(f => f >= CalificacionMinimaAprobatoria);
            int noAprobados = finales.Count - aprobados;
            int pendientes = datos.Alumnos.Count - finales.Count;
            string promedio = finales.Count > 0
                ? Math.Round(finales.Average(), 2, MidpointRounding.AwayFromZero).ToString("F2")
                : "—";

            RecuadroNaranja(contenedor, recuadro => recuadro.Row(fila =>
            {
                fila.AutoItem().Text(t => { t.Span("Promedio del grupo: ").Bold(); t.Span(promedio); });
                fila.ConstantItem(20);
                fila.AutoItem().Text(t => { t.Span("Aprobados: ").Bold(); t.Span(aprobados.ToString()); });
                fila.ConstantItem(20);
                fila.AutoItem().Text(t => { t.Span("No aprobados: ").Bold(); t.Span(noAprobados.ToString()); });
                fila.ConstantItem(20);
                fila.AutoItem().Text(t => { t.Span("Pendientes: ").Bold(); t.Span(pendientes.ToString()); });
            }));
        }

        // Espacio para la firma del profesor.
        private static void Firmas(IContainer contenedor, ListaGrupoDTO datos)
        {
            contenedor.AlignCenter().Width(260).Column(c =>
            {
                c.Item().BorderTop(0.75f).BorderColor(Colors.Black).PaddingTop(3)
                    .AlignCenter().Text(datos.Profesor).Bold();
                c.Item().AlignCenter().Text("Nombre y firma del profesor").FontSize(8).FontColor(Naranja);
            });
        }

        // ---------------------------------------------------------------
        // Estilos de celdas.
        // ---------------------------------------------------------------
        private static IContainer CeldaTitulo(IContainer contenedor) => contenedor
            .Border(0.5f).BorderColor(Colors.Grey.Darken1)
            .Background(Colors.Blue.Darken4)
            .PaddingVertical(3).PaddingHorizontal(2)
            .AlignCenter().AlignMiddle()
            .DefaultTextStyle(e => e.FontColor(Colors.White).Bold().FontSize(8));

        // Los renglones alternos llevan un fondo naranja muy claro para seguir la fila.
        private static IContainer Celda(IContainer contenedor, float altura, int fila) => contenedor
            .Border(0.5f).BorderColor(Colors.Grey.Medium)
            .Background(fila % 2 == 1 ? NaranjaClaro : Colors.White)
            .MinHeight(altura)
            .PaddingHorizontal(3)
            .AlignMiddle();

        private static void CeldaCalificacion(TableDescriptor tabla, int? valor, float altura, int fila, bool negrita = false)
        {
            var texto = tabla.Cell().Element(c => Celda(c, altura, fila)).AlignCenter()
                .Text(valor?.ToString() ?? "—");

            if (valor.HasValue && valor < CalificacionMinimaAprobatoria) texto.FontColor(Colors.Red.Darken2);
            if (!valor.HasValue) texto.FontColor(Colors.Grey.Medium);
            if (negrita) texto.Bold();
        }

        private static (string Texto, string Color) Situacion(int? final) => final switch
        {
            null => ("Pendiente", Colors.Grey.Darken1),
            >= CalificacionMinimaAprobatoria => ("Aprobado", Colors.Green.Darken3),
            _ => ("No aprobado", Colors.Red.Darken2),
        };
    }
}
