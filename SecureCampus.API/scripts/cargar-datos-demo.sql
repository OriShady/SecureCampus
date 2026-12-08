-- Datos ficticios para una instancia local de demostracion.
-- Este script reemplaza TODOS los datos de las tablas de la aplicacion.
--
-- Contenido:
--   * 1 administrador (unico).
--   * 3 carreras (Sistemas, Industrial y Quimica), cada una con su jefe.
--   * 3 profesores por carrera.
--   * Plan de 9 semestres por carrera (51 materias cada una).
--   * 1 alumno por semestre (1 a 9) en cada carrera, y en Sistemas
--     un alumno mas de 9.o semestre (Orion Sara).
--   * Historial completo de cada alumno: materias aprobadas de los semestres
--     anteriores y las del semestre actual en curso (sin el ultimo parcial,
--     que se captura al cierre del 18 de diciembre), con su horario.
-- No incluye solicitudes ni documentos.
PRAGMA foreign_keys = ON;
BEGIN IMMEDIATE;

DELETE FROM "LogsActividad";
DELETE FROM "Solicitudes";
DELETE FROM "RecuperacionesAcceso";
DELETE FROM "BloquesHorario";
DELETE FROM "Calificaciones";
DELETE FROM "Inscripciones";
DELETE FROM "Documentos";
DELETE FROM "PerfilesAdministradores";
DELETE FROM "PerfilesJefes";
DELETE FROM "PerfilesProfesores";
DELETE FROM "PerfilesEstudiantes";
DELETE FROM "Cursos";
DELETE FROM "Usuarios";
DELETE FROM "Carreras";
DELETE FROM "Departamentos";

-- Reinicia los contadores para que los folios y los Id empiecen de nuevo.
DELETE FROM "sqlite_sequence";

-- Los profesores deben pertenecer a un departamento: uno por carrera.
INSERT INTO "Departamentos" ("Id", "Nombre") VALUES
    (1, 'Sistemas y Computacion'),
    (2, 'Ingenieria Industrial'),
    (3, 'Ingenieria Quimica y Bioquimica');

-- La clave forma el prefijo del numero de control de los alumnos.
INSERT INTO "Carreras" ("Id", "Nombre", "Clave", "CreditosPlan") VALUES
    (1, 'Ingenieria en Sistemas Computacionales', 'SIS', 260),
    (2, 'Ingenieria Industrial', 'IND', 260),
    (3, 'Ingenieria Quimica', 'QUI', 260);

-- Todos los usuarios de demostracion usan DemoCampus26! como contrasena.
-- No reutilizar estas cuentas ni esta contrasena en produccion.
--
-- Los correos de abajo son provisionales: al iniciar, la API asigna a cada
-- usuario su numero de control (admin, JEF28xx, PRF28xx, SIS/IND/QUI28xx)
-- y cambia su correo a <numero>@securecampus.mx. Reinicia la API despues
-- de cargar este script y consulta los nuevos correos en Administracion.
INSERT INTO "Usuarios"
    ("Id", "Nombre", "ApellidoPaterno", "ApellidoMaterno", "Correo",
     "Password", "Telefono", "Rol", "IntentosFallidos")
VALUES
    -- Administrador (solo puede existir uno).
    (1, 'Monserrat', 'Vega', '', 'admin.demo@toluca.tec.mx', 'DemoCampus26!', '', 2, 0),

    -- Jefes de carrera.
    (2, 'Lucia', 'Mendoza', 'Cruz', 'jefa.sistemas@toluca.tec.mx', 'DemoCampus26!', '', 3, 0),
    (3, 'Carlos', 'Vega', 'Nunez', 'jefe.industrial@toluca.tec.mx', 'DemoCampus26!', '', 3, 0),
    (4, 'Patricia', 'Rios', 'Salazar', 'jefa.quimica@toluca.tec.mx', 'DemoCampus26!', '', 3, 0),

    -- Profesores de Sistemas.
    (5, 'Andres', 'Castillo', 'Mora', 'andres.castillo@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    (6, 'Daniela', 'Herrera', 'Lopez', 'daniela.herrera@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    (7, 'Roberto', 'Navarro', 'Diaz', 'roberto.navarro@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    -- Profesores de Industrial.
    (8, 'Fernanda', 'Aguilar', 'Ruiz', 'fernanda.aguilar@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    (9, 'Miguel', 'Dominguez', 'Paredes', 'miguel.dominguez@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    (10, 'Laura', 'Guzman', 'Ibarra', 'laura.guzman@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    -- Profesores de Quimica.
    (11, 'Ricardo', 'Espinoza', 'Medina', 'ricardo.espinoza@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    (12, 'Gabriela', 'Fuentes', 'Ortiz', 'gabriela.fuentes@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),
    (13, 'Jorge', 'Cervantes', 'Luna', 'jorge.cervantes@toluca.tec.mx', 'DemoCampus26!', '', 1, 0),

    -- Alumnos de Sistemas (semestres 1 a 9, y Orion Sara en 9.o).
    (14, 'Diego', 'Ramirez', 'Flores', 'diego.ramirez@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (15, 'Valeria', 'Ortega', 'Sanchez', 'valeria.ortega@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (16, 'Camila', 'Torres', 'Reyes', 'camila.torres@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (17, 'Mateo', 'Jimenez', 'Morales', 'mateo.jimenez@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (18, 'Renata', 'Flores', 'Castro', 'renata.flores@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (19, 'Emiliano', 'Cruz', 'Vargas', 'emiliano.cruz@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (20, 'Sofia', 'Morales', 'Romero', 'sofia.morales@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (21, 'Leonardo', 'Reyes', 'Mendoza', 'leonardo.reyes@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (22, 'Ximena', 'Castro', 'Jimenez', 'ximena.castro@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (23, 'Orion', 'Sara', '', 'orion.sara@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),

    -- Alumnos de Industrial (semestres 1 a 9).
    (24, 'Sebastian', 'Vargas', 'Torres', 'sebastian.vargas@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (25, 'Regina', 'Diaz', 'Ortega', 'regina.diaz@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (26, 'Santiago', 'Salazar', 'Ramirez', 'santiago.salazar@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (27, 'Mariana', 'Lopez', 'Herrera', 'mariana.lopez@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (28, 'Nicolas', 'Nunez', 'Vega', 'nicolas.nunez@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (29, 'Isabella', 'Rivera', 'Solis', 'isabella.rivera@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (30, 'Gael', 'Mora', 'Castillo', 'gael.mora@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (31, 'Elena', 'Sanchez', 'Ortega', 'elena.sanchez@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (32, 'Hugo', 'Flores', 'Ramirez', 'hugo.flores@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),

    -- Alumnos de Quimica (semestres 1 a 9).
    (33, 'Natalia', 'Torres', 'Jimenez', 'natalia.torres@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (34, 'Pablo', 'Reyes', 'Cruz', 'pablo.reyes@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (35, 'Abril', 'Vega', 'Navarro', 'abril.vega@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (36, 'Joaquin', 'Herrera', 'Mendoza', 'joaquin.herrera@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (37, 'Aitana', 'Navarro', 'Rios', 'aitana.navarro@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (38, 'Bruno', 'Romero', 'Salazar', 'bruno.romero@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (39, 'Zoe', 'Vargas', 'Diaz', 'zoe.vargas@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (40, 'Andrea', 'Molina', 'Pacheco', 'andrea.molina@toluca.tec.mx', 'DemoCampus26!', '', 0, 0),
    (41, 'Tomas', 'Ibarra', 'Cordero', 'tomas.ibarra@toluca.tec.mx', 'DemoCampus26!', '', 0, 0);

UPDATE "Usuarios"
SET "Telefono" = '7220000' || printf('%03d', "Id");

INSERT INTO "PerfilesAdministradores"
    ("Id", "NumeroEmpleado", "NivelAcceso", "UsuarioId")
VALUES (1, 'ADM-DEMO-001', 'Completo', 1);

-- Cada jefe coordina una carrera (materias, profesores, alumnos y constancias).
INSERT INTO "PerfilesJefes"
    ("Id", "NumeroEmpleado", "FechaNombramiento", "UsuarioId", "CarreraId")
VALUES
    (1, 'JEF-DEMO-001', '2026-01-15T00:00:00Z', 2, 1),
    (2, 'JEF-DEMO-002', '2026-01-15T00:00:00Z', 3, 2),
    (3, 'JEF-DEMO-003', '2026-01-15T00:00:00Z', 4, 3);

INSERT INTO "PerfilesProfesores"
    ("Id", "NumeroEmpleado", "UsuarioId", "DepartamentoId")
VALUES
    (1, 'DOC-DEMO-001', 5, 1),
    (2, 'DOC-DEMO-002', 6, 1),
    (3, 'DOC-DEMO-003', 7, 1),
    (4, 'DOC-DEMO-004', 8, 2),
    (5, 'DOC-DEMO-005', 9, 2),
    (6, 'DOC-DEMO-006', 10, 2),
    (7, 'DOC-DEMO-007', 11, 3),
    (8, 'DOC-DEMO-008', 12, 3),
    (9, 'DOC-DEMO-009', 13, 3);

-- Los numeros de control definitivos los asigna la API al iniciar.
INSERT INTO "PerfilesEstudiantes"
    ("Id", "NumeroControl", "SemestreActual", "EstadoAcademico", "UsuarioId", "CarreraId")
VALUES
    (1, '2026100001', 1, 0, 14, 1),
    (2, '2026100002', 2, 0, 15, 1),
    (3, '2026100003', 3, 0, 16, 1),
    (4, '2026100004', 4, 0, 17, 1),
    (5, '2026100005', 5, 0, 18, 1),
    (6, '2026100006', 6, 0, 19, 1),
    (7, '2026100007', 7, 0, 20, 1),
    (8, '2026100008', 8, 0, 21, 1),
    (9, '2026100009', 9, 0, 22, 1),
    (10, '2026100010', 9, 0, 23, 1),
    (11, '2026100011', 1, 0, 24, 2),
    (12, '2026100012', 2, 0, 25, 2),
    (13, '2026100013', 3, 0, 26, 2),
    (14, '2026100014', 4, 0, 27, 2),
    (15, '2026100015', 5, 0, 28, 2),
    (16, '2026100016', 6, 0, 29, 2),
    (17, '2026100017', 7, 0, 30, 2),
    (18, '2026100018', 8, 0, 31, 2),
    (19, '2026100019', 9, 0, 32, 2),
    (20, '2026100020', 1, 0, 33, 3),
    (21, '2026100021', 2, 0, 34, 3),
    (22, '2026100022', 3, 0, 35, 3),
    (23, '2026100023', 4, 0, 36, 3),
    (24, '2026100024', 5, 0, 37, 3),
    (25, '2026100025', 6, 0, 38, 3),
    (26, '2026100026', 7, 0, 39, 3),
    (27, '2026100027', 8, 0, 40, 3),
    (28, '2026100028', 9, 0, 41, 3);

-- Plan de estudios de 9 semestres por carrera. La clave lleva el prefijo
-- de la carrera, el semestre en que se cursa y el numero de materia
-- (SIS-503 = Sistemas, 5.o semestre, materia 3). Los profesores de cada
-- carrera se reparten sus materias.
INSERT INTO "Cursos" ("Id", "Nombre", "Clave", "Creditos", "CantidadParciales", "ProfesorId", "CarreraId") VALUES
    -- Sistemas: profesores 5, 6 y 7.
    (1, 'Calculo Diferencial', 'SIS-101', 5, 3, 5, 1),
    (2, 'Fundamentos de Programacion', 'SIS-102', 5, 3, 6, 1),
    (3, 'Taller de Etica', 'SIS-103', 4, 3, 7, 1),
    (4, 'Matematicas Discretas', 'SIS-104', 5, 3, 5, 1),
    (5, 'Taller de Administracion', 'SIS-105', 4, 3, 6, 1),
    (6, 'Fundamentos de Investigacion', 'SIS-106', 4, 3, 7, 1),
    (7, 'Calculo Integral', 'SIS-201', 5, 3, 5, 1),
    (8, 'Programacion Orientada a Objetos', 'SIS-202', 5, 3, 6, 1),
    (9, 'Contabilidad Financiera', 'SIS-203', 4, 3, 7, 1),
    (10, 'Quimica', 'SIS-204', 4, 3, 5, 1),
    (11, 'Algebra Lineal', 'SIS-205', 5, 3, 6, 1),
    (12, 'Probabilidad y Estadistica', 'SIS-206', 5, 3, 7, 1),
    (13, 'Calculo Vectorial', 'SIS-301', 5, 3, 5, 1),
    (14, 'Estructura de Datos', 'SIS-302', 5, 3, 6, 1),
    (15, 'Cultura Empresarial', 'SIS-303', 4, 3, 7, 1),
    (16, 'Investigacion de Operaciones', 'SIS-304', 4, 3, 5, 1),
    (17, 'Desarrollo Sustentable', 'SIS-305', 5, 3, 6, 1),
    (18, 'Fisica General', 'SIS-306', 5, 3, 7, 1),
    (19, 'Ecuaciones Diferenciales', 'SIS-401', 5, 3, 5, 1),
    (20, 'Metodos Numericos', 'SIS-402', 4, 3, 6, 1),
    (21, 'Topicos Avanzados de Programacion', 'SIS-403', 5, 3, 7, 1),
    (22, 'Fundamentos de Bases de Datos', 'SIS-404', 5, 3, 5, 1),
    (23, 'Simulacion', 'SIS-405', 5, 3, 6, 1),
    (24, 'Principios Electricos y Aplicaciones Digitales', 'SIS-406', 5, 3, 7, 1),
    (25, 'Graficacion', 'SIS-501', 4, 3, 5, 1),
    (26, 'Fundamentos de Telecomunicaciones', 'SIS-502', 4, 3, 6, 1),
    (27, 'Sistemas Operativos', 'SIS-503', 4, 3, 7, 1),
    (28, 'Taller de Bases de Datos', 'SIS-504', 4, 3, 5, 1),
    (29, 'Fundamentos de Ingenieria de Software', 'SIS-505', 4, 3, 6, 1),
    (30, 'Arquitectura de Computadoras', 'SIS-506', 5, 3, 7, 1),
    (31, 'Lenguajes y Automatas I', 'SIS-601', 5, 3, 5, 1),
    (32, 'Redes de Computadoras', 'SIS-602', 5, 3, 6, 1),
    (33, 'Taller de Sistemas Operativos', 'SIS-603', 4, 3, 7, 1),
    (34, 'Administracion de Bases de Datos', 'SIS-604', 5, 3, 5, 1),
    (35, 'Ingenieria de Software', 'SIS-605', 5, 3, 6, 1),
    (36, 'Lenguajes de Interfaz', 'SIS-606', 4, 3, 7, 1),
    (37, 'Lenguajes y Automatas II', 'SIS-701', 5, 3, 5, 1),
    (38, 'Conmutacion y Enrutamiento en Redes de Datos', 'SIS-702', 5, 3, 6, 1),
    (39, 'Taller de Investigacion I', 'SIS-703', 4, 3, 7, 1),
    (40, 'Gestion de Proyectos de Software', 'SIS-704', 6, 3, 5, 1),
    (41, 'Sistemas Programables', 'SIS-705', 4, 3, 6, 1),
    (42, 'Programacion Web', 'SIS-706', 5, 3, 7, 1),
    (43, 'Programacion Logica y Funcional', 'SIS-801', 4, 3, 5, 1),
    (44, 'Administracion de Redes', 'SIS-802', 4, 3, 6, 1),
    (45, 'Taller de Investigacion II', 'SIS-803', 4, 3, 7, 1),
    (46, 'Inteligencia Artificial', 'SIS-804', 4, 3, 5, 1),
    (47, 'Desarrollo de Aplicaciones Moviles', 'SIS-805', 5, 3, 6, 1),
    (48, 'Computo en la Nube', 'SIS-806', 5, 3, 7, 1),
    (49, 'Residencia Profesional', 'SIS-901', 10, 3, 5, 1),
    (50, 'Seguridad Informatica', 'SIS-902', 5, 3, 6, 1),
    (51, 'Ciencia de Datos', 'SIS-903', 5, 3, 7, 1),

    -- Industrial: profesores 8, 9 y 10.
    (52, 'Fundamentos de Investigacion', 'IND-101', 4, 3, 8, 2),
    (53, 'Taller de Etica', 'IND-102', 4, 3, 9, 2),
    (54, 'Calculo Diferencial', 'IND-103', 5, 3, 10, 2),
    (55, 'Taller de Herramientas Intelectuales', 'IND-104', 4, 3, 8, 2),
    (56, 'Quimica', 'IND-105', 5, 3, 9, 2),
    (57, 'Dibujo Industrial', 'IND-106', 6, 3, 10, 2),
    (58, 'Electricidad y Electronica Industrial', 'IND-201', 5, 3, 8, 2),
    (59, 'Propiedades de los Materiales', 'IND-202', 4, 3, 9, 2),
    (60, 'Calculo Integral', 'IND-203', 5, 3, 10, 2),
    (61, 'Probabilidad y Estadistica', 'IND-204', 5, 3, 8, 2),
    (62, 'Analisis de la Realidad Nacional', 'IND-205', 4, 3, 9, 2),
    (63, 'Taller de Liderazgo', 'IND-206', 4, 3, 10, 2),
    (64, 'Metrologia y Normalizacion', 'IND-301', 4, 3, 8, 2),
    (65, 'Algebra Lineal', 'IND-302', 5, 3, 9, 2),
    (66, 'Calculo Vectorial', 'IND-303', 5, 3, 10, 2),
    (67, 'Economia', 'IND-304', 4, 3, 8, 2),
    (68, 'Estadistica Inferencial I', 'IND-305', 5, 3, 9, 2),
    (69, 'Estudio del Trabajo I', 'IND-306', 6, 3, 10, 2),
    (70, 'Procesos de Fabricacion', 'IND-401', 4, 3, 8, 2),
    (71, 'Fisica', 'IND-402', 4, 3, 9, 2),
    (72, 'Algoritmos y Lenguajes de Programacion', 'IND-403', 4, 3, 10, 2),
    (73, 'Investigacion de Operaciones I', 'IND-404', 4, 3, 8, 2),
    (74, 'Estadistica Inferencial II', 'IND-405', 5, 3, 9, 2),
    (75, 'Estudio del Trabajo II', 'IND-406', 6, 3, 10, 2),
    (76, 'Administracion de Proyectos', 'IND-501', 4, 3, 8, 2),
    (77, 'Gestion de Costos', 'IND-502', 5, 3, 9, 2),
    (78, 'Administracion de las Operaciones I', 'IND-503', 4, 3, 10, 2),
    (79, 'Investigacion de Operaciones II', 'IND-504', 4, 3, 8, 2),
    (80, 'Control Estadistico de la Calidad', 'IND-505', 5, 3, 9, 2),
    (81, 'Desarrollo Sustentable', 'IND-506', 5, 3, 10, 2),
    (82, 'Ergonomia', 'IND-601', 5, 3, 8, 2),
    (83, 'Ingenieria Economica', 'IND-602', 5, 3, 9, 2),
    (84, 'Administracion de las Operaciones II', 'IND-603', 4, 3, 10, 2),
    (85, 'Simulacion', 'IND-604', 5, 3, 8, 2),
    (86, 'Higiene y Seguridad Industrial', 'IND-605', 4, 3, 9, 2),
    (87, 'Taller de Investigacion I', 'IND-606', 4, 3, 10, 2),
    (88, 'Planeacion Financiera', 'IND-701', 4, 3, 8, 2),
    (89, 'Mercadotecnia', 'IND-702', 4, 3, 9, 2),
    (90, 'Sistemas de Manufactura', 'IND-703', 4, 3, 10, 2),
    (91, 'Logistica y Cadenas de Suministro', 'IND-704', 5, 3, 8, 2),
    (92, 'Gestion de los Sistemas de Calidad', 'IND-705', 4, 3, 9, 2),
    (93, 'Taller de Investigacion II', 'IND-706', 4, 3, 10, 2),
    (94, 'Planeacion y Diseno de Instalaciones', 'IND-801', 6, 3, 8, 2),
    (95, 'Relaciones Industriales', 'IND-802', 4, 3, 9, 2),
    (96, 'Formulacion y Evaluacion de Proyectos', 'IND-803', 4, 3, 10, 2),
    (97, 'Ingenieria de Sistemas', 'IND-804', 4, 3, 8, 2),
    (98, 'Manufactura Esbelta', 'IND-805', 5, 3, 9, 2),
    (99, 'Automatizacion Industrial', 'IND-806', 5, 3, 10, 2),
    (100, 'Residencia Profesional', 'IND-901', 10, 3, 8, 2),
    (101, 'Seis Sigma', 'IND-902', 5, 3, 9, 2),
    (102, 'Gestion de la Innovacion', 'IND-903', 5, 3, 10, 2),

    -- Quimica: profesores 11, 12 y 13.
    (103, 'Quimica Inorganica', 'QUI-101', 5, 3, 11, 3),
    (104, 'Programacion', 'QUI-102', 4, 3, 12, 3),
    (105, 'Calculo Diferencial', 'QUI-103', 5, 3, 13, 3),
    (106, 'Taller de Etica', 'QUI-104', 4, 3, 11, 3),
    (107, 'Fundamentos de Investigacion', 'QUI-105', 4, 3, 12, 3),
    (108, 'Dibujo Asistido por Computadora', 'QUI-106', 4, 3, 13, 3),
    (109, 'Termodinamica', 'QUI-201', 5, 3, 11, 3),
    (110, 'Quimica Organica I', 'QUI-202', 5, 3, 12, 3),
    (111, 'Calculo Integral', 'QUI-203', 5, 3, 13, 3),
    (112, 'Algebra Lineal', 'QUI-204', 5, 3, 11, 3),
    (113, 'Mecanica Clasica', 'QUI-205', 5, 3, 12, 3),
    (114, 'Taller de Herramientas Intelectuales', 'QUI-206', 4, 3, 13, 3),
    (115, 'Quimica Organica II', 'QUI-301', 5, 3, 11, 3),
    (116, 'Balance de Materia y Energia', 'QUI-302', 5, 3, 12, 3),
    (117, 'Calculo Vectorial', 'QUI-303', 5, 3, 13, 3),
    (118, 'Analisis de Datos Experimentales', 'QUI-304', 4, 3, 11, 3),
    (119, 'Electricidad, Magnetismo y Optica', 'QUI-305', 5, 3, 12, 3),
    (120, 'Gestion de la Calidad', 'QUI-306', 4, 3, 13, 3),
    (121, 'Fisicoquimica I', 'QUI-401', 5, 3, 11, 3),
    (122, 'Quimica Analitica', 'QUI-402', 5, 3, 12, 3),
    (123, 'Ecuaciones Diferenciales', 'QUI-403', 5, 3, 13, 3),
    (124, 'Metodos Numericos', 'QUI-404', 4, 3, 11, 3),
    (125, 'Mecanismos de Transferencia', 'QUI-405', 5, 3, 12, 3),
    (126, 'Ingenieria Ambiental', 'QUI-406', 4, 3, 13, 3),
    (127, 'Fisicoquimica II', 'QUI-501', 5, 3, 11, 3),
    (128, 'Analisis Instrumental', 'QUI-502', 5, 3, 12, 3),
    (129, 'Procesos de Separacion I', 'QUI-503', 5, 3, 13, 3),
    (130, 'Laboratorio Integral I', 'QUI-504', 4, 3, 11, 3),
    (131, 'Ingenieria de Costos', 'QUI-505', 4, 3, 12, 3),
    (132, 'Desarrollo Sustentable', 'QUI-506', 5, 3, 13, 3),
    (133, 'Reactores Quimicos', 'QUI-601', 5, 3, 11, 3),
    (134, 'Procesos de Separacion II', 'QUI-602', 5, 3, 12, 3),
    (135, 'Laboratorio Integral II', 'QUI-603', 4, 3, 13, 3),
    (136, 'Taller de Investigacion I', 'QUI-604', 4, 3, 11, 3),
    (137, 'Salud y Seguridad en el Trabajo', 'QUI-605', 4, 3, 12, 3),
    (138, 'Instrumentacion y Control', 'QUI-606', 5, 3, 13, 3),
    (139, 'Ingenieria de Proyectos', 'QUI-701', 5, 3, 11, 3),
    (140, 'Procesos de Separacion III', 'QUI-702', 5, 3, 12, 3),
    (141, 'Laboratorio Integral III', 'QUI-703', 4, 3, 13, 3),
    (142, 'Taller de Investigacion II', 'QUI-704', 4, 3, 11, 3),
    (143, 'Sintesis y Optimizacion de Procesos', 'QUI-705', 5, 3, 12, 3),
    (144, 'Simulacion de Procesos', 'QUI-706', 5, 3, 13, 3),
    (145, 'Ingenieria de Procesos', 'QUI-801', 4, 3, 11, 3),
    (146, 'Administracion de Empresas', 'QUI-802', 4, 3, 12, 3),
    (147, 'Tecnologia de Alimentos', 'QUI-803', 5, 3, 13, 3),
    (148, 'Polimeros', 'QUI-804', 5, 3, 11, 3),
    (149, 'Biotecnologia', 'QUI-805', 5, 3, 12, 3),
    (150, 'Corrosion', 'QUI-806', 4, 3, 13, 3),
    (151, 'Residencia Profesional', 'QUI-901', 10, 3, 11, 3),
    (152, 'Tratamiento de Aguas Residuales', 'QUI-902', 5, 3, 12, 3),
    (153, 'Ingenieria de Plantas Quimicas', 'QUI-903', 5, 3, 13, 3);

-- Cada alumno esta inscrito en todas las materias de su carrera desde 1.o
-- hasta el semestre que cursa. El semestre de la inscripcion sale de la clave.
INSERT INTO "Inscripciones" ("EstudianteId", "CursoId", "Semestre")
SELECT p."UsuarioId", c."Id", CAST(substr(c."Clave", 5, 1) AS INTEGER)
FROM "PerfilesEstudiantes" AS p
JOIN "Cursos" AS c ON c."CarreraId" = p."CarreraId"
WHERE CAST(substr(c."Clave", 5, 1) AS INTEGER) <= p."SemestreActual";

-- Calificaciones entre 70 y 100: cada alumno tiene su propio nivel, asi que
-- los promedios varian. Los semestres anteriores estan cerrados con todos
-- sus parciales (materias aprobadas). Del semestre actual solo estan los
-- primeros parciales: el ultimo se captura al cierre, el 18 de diciembre.
-- Cada semestre cerro 6 meses antes que el siguiente y los parciales se
-- capturaron cada 5 semanas.
WITH RECURSIVE "Parciales"("Numero") AS (
    SELECT 1 UNION ALL SELECT "Numero" + 1 FROM "Parciales" WHERE "Numero" < 10
)
INSERT INTO "Calificaciones"
    ("EstudianteId", "CursoId", "NumeroParcial", "Valor", "FechaActualizacion")
SELECT i."EstudianteId",
       i."CursoId",
       n."Numero",
       70 + (i."EstudianteId" * 13 % 15)
          + ((i."EstudianteId" * 7 + i."CursoId" * 11 + n."Numero" * 5) % 17),
       datetime('2026-12-18 17:00:00',
                '-' || ((p."SemestreActual" - i."Semestre") * 6) || ' months',
                '-' || ((c."CantidadParciales" - n."Numero") * 35) || ' days')
FROM "Inscripciones" AS i
JOIN "PerfilesEstudiantes" AS p ON p."UsuarioId" = i."EstudianteId"
JOIN "Cursos" AS c ON c."Id" = i."CursoId"
JOIN "Parciales" AS n ON n."Numero" <= c."CantidadParciales"
WHERE i."Semestre" < p."SemestreActual"
   OR n."Numero" < c."CantidadParciales";

-- Horario del semestre actual: cada materia a la misma hora toda la semana,
-- desde las 7:00. Las de 4 creditos tienen 4 dias, alternando de lunes a
-- jueves y de martes a viernes.
-- La residencia profesional se hace fuera del plantel y no tiene horario.
WITH RECURSIVE "Dias"("Dia") AS (
    SELECT 1 UNION ALL SELECT "Dia" + 1 FROM "Dias" WHERE "Dia" < 5
),
"Actuales" AS (
    SELECT i."EstudianteId", c."Id" AS "CursoId", c."Creditos",
           ROW_NUMBER() OVER (PARTITION BY i."EstudianteId" ORDER BY c."Clave") AS "Orden"
    FROM "Inscripciones" AS i
    JOIN "PerfilesEstudiantes" AS p ON p."UsuarioId" = i."EstudianteId"
    JOIN "Cursos" AS c ON c."Id" = i."CursoId"
    WHERE i."Semestre" = p."SemestreActual" AND c."Creditos" < 10
)
INSERT INTO "BloquesHorario" ("EstudianteId", "Dia", "Hora", "CursoId")
SELECT a."EstudianteId", d."Dia", 6 + a."Orden", a."CursoId"
FROM "Actuales" AS a
JOIN "Dias" AS d ON a."Creditos" >= 5
    OR (a."Orden" % 2 = 1 AND d."Dia" <= 4)
    OR (a."Orden" % 2 = 0 AND d."Dia" >= 2);

COMMIT;

SELECT 'Usuarios' AS "Tabla", COUNT(*) AS "Registros" FROM "Usuarios"
UNION ALL SELECT 'Administradores', COUNT(*) FROM "PerfilesAdministradores"
UNION ALL SELECT 'Carreras', COUNT(*) FROM "Carreras"
UNION ALL SELECT 'Jefes de carrera', COUNT(*) FROM "PerfilesJefes"
UNION ALL SELECT 'Profesores', COUNT(*) FROM "PerfilesProfesores"
UNION ALL SELECT 'Estudiantes', COUNT(*) FROM "PerfilesEstudiantes"
UNION ALL SELECT 'Materias', COUNT(*) FROM "Cursos"
UNION ALL SELECT 'Inscripciones', COUNT(*) FROM "Inscripciones"
UNION ALL SELECT 'Calificaciones', COUNT(*) FROM "Calificaciones"
UNION ALL SELECT 'Bloques de horario', COUNT(*) FROM "BloquesHorario";
