# Guion para Canva: SAST y DAST en SecureCampus

Ocho diapositivas: cuatro de SAST y cuatro de DAST. El texto principal está
pensado para Canva; el guion breve es para leerlo durante la exposición.

## Alcance y resultados reales

En esta revisión sí se ejecutaron herramientas contra el código y una instancia
local:

- **Semgrep SAST:** frontend: 76 archivos, 23 reglas ejecutadas, 0 hallazgos.
  API C#: 105 archivos, 27 reglas ejecutadas, 0 hallazgos.
- **OWASP ZAP DAST (modo seguro/pasivo):** importó 85 URLs de Swagger; 117
  comprobaciones PASS, 2 WARN y 0 FAIL. Las alertas fueron dos encabezados HTTP
  ausentes.
- **Prueba HTTP manual:** `GET /api/LogsActividad` sin token devolvió `401`.

Los resultados guardados son de las ejecuciones locales del **9 de diciembre de 2026**.
No significan que el sistema esté libre de vulnerabilidades: Semgrep analiza
los patrones que cubren sus reglas y ZAP se ejecutó en modo seguro, sin active
scan. Los comandos de abajo permiten repetir las pruebas y generar tus propias
capturas/reportes.

## Archivos de evidencia para abrir y capturar

Estos son los resultados que se generaron al ejecutar los análisis; no son
ejemplos ficticios:

- [Salida Semgrep — frontend (TXT)](evidencias/semgrep-frontend.txt):
  `Ran 23 rules on 76 files: 0 findings`.
- [Salida Semgrep — API C# (TXT)](evidencias/semgrep-api-csharp.txt):
  `Ran 27 rules on 105 files: 0 findings`.
- [Reporte completo OWASP ZAP (HTML)](evidencias/zap-report.html): ábrelo en el
  navegador para revisar y capturar las alertas.
- [Salida de consola de ZAP (TXT)](evidencias/zap-console.txt): resumen y
  ubicaciones de las alertas.
- [Reporte OWASP ZAP (JSON)](evidencias/zap-report.json): datos estructurados
  del escaneo.
- [Respuesta HTTP sin token (TXT)](evidencias/dast-401.txt):
  `HTTP/1.1 401 Unauthorized`.

Para Canva, abre los dos TXT de Semgrep y captura el bloque `Scan Summary`;
abre el HTML de ZAP y captura la tabla de alertas. La tabla de código de la
diapositiva 4 te indica qué archivos abrir para la evidencia del código.

1. Haz clic en cada enlace de evidencia o abre `docs/security/evidencias/` en
   VS Code.
2. En los TXT de Semgrep, captura desde `Scan Summary` hasta `Ran ... rules`.
3. Abre `zap-report.html` en un navegador y captura el resumen y las dos alertas.
4. Para evidencia de código, abre los archivos y bloques de la tabla de la
   diapositiva 4; el reporte del escáner no sustituye esa captura.

---

# SAST — análisis estático del código

## Diapositiva 1 — Qué analiza SAST

**Texto para Canva**

> **SAST analiza el código sin ejecutar la aplicación.** En SecureCampus usamos
> Semgrep para revisar el frontend TypeScript/JavaScript y la API C# en busca de
> patrones de seguridad; los controles de autenticación y autorización se
> contrastan con el código fuente.

**Guion breve**

> Semgrep revisa el código antes de ejecutar la app. Lo usamos para detectar
> patrones conocidos y luego revisamos manualmente el contexto de cada resultado.

**Evidencia**

- Captura del terminal con el resumen de Semgrep (diapositiva 3).
- Captura de los archivos fuente señalados en
  [`Program.cs`](../../SecureCampus.API/Program.cs#L75) y
  [`CalificacionesController.cs`](../../SecureCampus.API/Controllers/CalificacionesController.cs#L33).

---

## Diapositiva 2 — Ejecutar Semgrep en el proyecto

**Texto para Canva**

> Ejecutamos dos conjuntos de reglas: `p/security-audit` para la interfaz web y
> `p/csharp` para el backend. Así no confundimos “cero hallazgos” con “cero
> código analizado”.

**Guion breve**

> Abre una terminal en la raíz del repositorio, asegúrate de que Docker esté
> activo y ejecuta ambos comandos. Semgrep imprime el resumen en la terminal.

**Pasos y comandos — Linux/macOS con Docker**

1. Abre la carpeta raíz `SecureCampus` en una terminal.
2. Ejecuta el análisis del frontend:

   ```bash
   docker run --rm -e SEMGREP_SEND_METRICS=off \
     -v "$PWD:/src:ro" semgrep/semgrep \
     semgrep scan --config=p/security-audit /src/securecampus-ui
   ```

3. Ejecuta por separado el análisis de C#:

   ```bash
   docker run --rm -e SEMGREP_SEND_METRICS=off \
     -v "$PWD:/src:ro" semgrep/semgrep \
     semgrep scan --config=p/csharp /src/SecureCampus.API
   ```

4. Toma una captura de cada resumen. No cierres la terminal hasta capturar el
   número de reglas, archivos y hallazgos.

**Alternativa sin Docker:** instala Semgrep CLI (`pipx install semgrep`) y desde
la raíz ejecuta `semgrep scan --config=p/security-audit securecampus-ui` y
`semgrep scan --config=p/csharp SecureCampus.API`.

**Nota:** `semgrep scan` descarga las reglas seleccionadas del Registry y
presenta el resultado localmente; estos comandos no usan `semgrep ci` ni una
cuenta de Semgrep.

---

## Diapositiva 3 — Resultado de Semgrep

**Texto para Canva**

> **Resultado observado:** frontend, 76 archivos y 23 reglas; API C#, 105
> archivos y 27 reglas. Semgrep reportó **0 hallazgos** en ambos análisis.
> Esto significa que esas reglas no detectaron patrones coincidentes, no que
> se haya demostrado ausencia total de vulnerabilidades.

**Guion breve**

> Mostramos el resumen real de la terminal. Un cero es un resultado válido, pero
> depende del alcance de las reglas; por eso también inspeccionamos el código y
> no lo presentamos como garantía de seguridad.

**Qué capturar**

- La sección `Scan Summary` de cada ejecución, incluyendo:
  `Scan completed successfully`, `Rules run`, `Targets scanned` y `Findings`.
- También puedes abrir [el TXT del frontend](evidencias/semgrep-frontend.txt) y
  [el TXT de C#](evidencias/semgrep-api-csharp.txt) directamente desde VS Code
  para tomar las capturas.
- Si al repetir el análisis aparecen hallazgos, captura también el nombre de la
  regla, el archivo, la línea y el mensaje. No ocultes resultados ni los marques
  como corregidos sin volver a ejecutar el análisis.

**Cuidado al interpretar**

- El análisis C# se ejecuta por separado con `p/csharp`; el conjunto
  `p/security-audit` usado aquí revisa el frontend, no sustituye las reglas C#.
- Revisa falsos positivos y límites de cobertura con el equipo.

---

## Diapositiva 4 — Relación entre el escaneo y el código

**Texto para Canva**

> Semgrep complementa la revisión de controles implementados: validación JWT,
> contraseñas con hash y autorización por rol/propietario. La revisión manual
> ayuda a comprobar reglas de negocio que una regla automática podría no
> entender.

**Guion breve**

> Aquí relacionamos lo que analiza el escáner con código real del proyecto. Los
> fragmentos son evidencia de controles, no hallazgos de Semgrep.

**Fragmentos para Canva**

Validación del JWT en `SecureCampus.API/Program.cs`:

```csharp
ValidateIssuer = true,
ValidateAudience = true,
ValidateLifetime = true,
ValidateIssuerSigningKey = true,
```

Control de rol y propiedad en `SecureCampus.API/Controllers/CalificacionesController.cs`:

```csharp
[Authorize(Roles = RolProfesor)]
...
if (curso.ProfesorId != UsuarioActualId)
{
    return Prohibido("Solo puedes registrar calificaciones en tus propios grupos.");
}
```

**Captura:** muestra el archivo y el bloque relevante en VS Code; agrega por
separado la captura del resumen de Semgrep. No etiquetes el código como una
vulnerabilidad encontrada.

### Mapa de archivos y bloques de código

Los siguientes bloques explican los controles del proyecto que se muestran en
la presentación. **Semgrep no reportó hallazgos en ellos**; son evidencia de
código revisado, no resultados del escáner.

| Tema | Archivo y bloque | Qué mostrar |
|---|---|---|
| Validación JWT | [`Program.cs`, validación del token](../../SecureCampus.API/Program.cs#L75) | `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime` y `ValidateIssuerSigningKey` |
| Protección por defecto | [`Program.cs`, FallbackPolicy](../../SecureCampus.API/Program.cs#L128) | `RequireAuthenticatedUser()` |
| Hash de contraseñas | [`PasswordService.cs`, hash y verificación](../../SecureCampus.API/Services/PasswordService.cs#L18) | `HashPassword` y `VerifyHashedPassword` |
| Inicio de sesión | [`AuthController.cs`, Login](../../SecureCampus.API/Controllers/AuthController.cs#L64) | `[AllowAnonymous]`, ruta `login` y llamada a `Verificar` |
| Autorización por rol y propiedad | [`CalificacionesController.cs`, PostCalificacion](../../SecureCampus.API/Controllers/CalificacionesController.cs#L43) | `[Authorize(Roles = RolProfesor)]` y comparación `curso.ProfesorId != UsuarioActualId` |
| Protección contra acceso a otro kardex | [`DocumentosController.cs`, DescargarKardex](../../SecureCampus.API/Controllers/DocumentosController.cs#L154) | Comparación de `usuarioId` del token con `estudianteId` |
| Endpoint de auditoría | [`LogsActividadController.cs`](../../SecureCampus.API/Controllers/LogsActividadController.cs#L10) | `[Authorize(Roles = nameof(RolUsuario.Administrador))]` |

Fragmento de hash/verificación para copiar:

```csharp
return _hasher.HashPassword(usuario, password);
```

```csharp
var resultado = _hasher.VerifyHashedPassword(
    usuario, usuario.Password, password);
```

Fragmento para explicar la protección del kardex:

```csharp
if (usuarioId != estudianteId)
{
    return Forbid();
}
```

---

# DAST — análisis dinámico de la aplicación

## Diapositiva 5 — Preparar un entorno local seguro

**Texto para Canva**

> **DAST prueba la aplicación en ejecución.** Para SecureCampus usamos la API
> local, su definición OpenAPI/Swagger y una base SQLite aislada; así las
> peticiones de prueba no afectan datos reales.

**Guion breve**

> La API puede actualizar contraseñas al arrancar. Por eso ejecutamos las
> pruebas en una base desechable y no en producción ni en una base con datos
> reales.

**Pasos — Linux**

1. Desde la raíz, crea/actualiza una base local temporal con las migraciones:

   ```bash
   ConnectionStrings__DefaultConnection='Data Source=/tmp/securecampus-dast-test.db' \
     dotnet ef database update --project SecureCampus.API
   ```

2. Inicia la API usando esa misma base:

   ```bash
   ASPNETCORE_ENVIRONMENT=Development \
   ConnectionStrings__DefaultConnection='Data Source=/tmp/securecampus-dast-test.db' \
     dotnet run --project SecureCampus.API --launch-profile http
   ```

3. Mantén esa terminal abierta. Confirma que Swagger responde en
   `http://localhost:5110/swagger/v1/swagger.json`.
4. Abre una segunda terminal para las pruebas. No cargues datos reales en esta
   base de prueba.

**Evidencia:** captura de la API iniciada y de Swagger abierto. El perfil local
está en [`launchSettings.json`](../../SecureCampus.API/Properties/launchSettings.json).

---

## Diapositiva 6 — Escaneo DAST con OWASP ZAP

**Texto para Canva**

> ZAP importa las rutas OpenAPI de la API y revisa respuestas en ejecución. En
> esta demostración usamos **Safe Mode (`-S`)**, que omite el active scan; el
> reporte observado tuvo 0 FAIL y 2 WARN de encabezados HTTP.

**Guion breve**

> Con la API temporal activa, ejecuta ZAP contra Swagger. El modo seguro es
> adecuado para esta evidencia inicial; no equivale a una prueba de penetración
> completa.

**Comando — Linux con Docker**

Desde la raíz del repositorio:

```bash
mkdir -p "$HOME/securecampus-evidencias"
docker run --rm --network host \
  -v "$HOME/securecampus-evidencias:/zap/wrk:rw" \
  -t ghcr.io/zaproxy/zaproxy:stable zap-api-scan.py \
  -t http://127.0.0.1:5110/swagger/v1/swagger.json \
  -f openapi -S \
  -r /zap/wrk/zap-report.html \
  -J /zap/wrk/zap-report.json
```

El reporte HTML y JSON queda en `~/securecampus-evidencias/`. `--network host`
permite que el contenedor en Linux alcance la API local. En Windows con Docker
Desktop, usa `http://host.docker.internal:5110` como destino y quita
`--network host`.

**Captura:** terminal con `Total of ... URLs` y el resumen `FAIL/WARN/PASS`;
también puedes abrir [el reporte HTML generado](evidencias/zap-report.html) y
capturar la lista de alertas. La salida completa está en
[zap-console.txt](evidencias/zap-console.txt).

Si la terminal termina con código `2` y el resumen indica `WARN-NEW: 2` y
`FAIL-NEW: 0`, ZAP completó el análisis y encontró avisos; no significa que el
comando no haya funcionado.

---

## Diapositiva 7 — Resultado observado y prueba HTTP

**Texto para Canva**

> En la ejecución local de ZAP se importaron 85 URLs: **117 PASS, 2 WARN y 0
> FAIL**. También probamos una ruta administrativa sin token y obtuvimos
> `401 Unauthorized`, como se espera para un usuario no autenticado.

**Guion breve**

> Los dos avisos de ZAP corresponden a encabezados HTTP ausentes; son puntos de
> hardening que hay que revisar, no una prueba automática de explotación.

**Alertas observadas**

- `X-Content-Type-Options Header Missing` (`10021`).
- `Cross-Origin-Resource-Policy Header Missing or Invalid` (`90004`).
- Ambas se reportaron en `swagger/v1/swagger.json` y
  `api/Auth/recuperar`. ZAP las clasificó como `WARN`, no como `FAIL`.

**Prueba manual reproducible**

```bash
curl -i http://localhost:5110/api/LogsActividad
```

Resultado observado: `HTTP 401`. La evidencia guardada está en
[dast-401.txt](evidencias/dast-401.txt). La ruta está protegida para
administradores en
[`LogsActividadController.cs`](../../SecureCampus.API/Controllers/LogsActividadController.cs#L10).
Abre el TXT y captura el comando junto con el estado HTTP.

---

## Diapositiva 8 — Cobertura, límites y siguientes pruebas

**Texto para Canva**

> El escaneo DAST en modo seguro revisa respuestas accesibles, pero no sustituye
> pruebas autenticadas por rol ni una evaluación activa. Los casos con token de
> estudiante y acceso a recursos ajenos deben ejecutarse por separado en datos
> ficticios.

**Guion breve**

> No probamos roles con credenciales en esta ejecución porque la base temporal
> estaba vacía. Si repetimos esa prueba, usamos usuarios ficticios, ocultamos
> los tokens y registramos el resultado real.

**Pruebas adicionales si tienes usuarios de demostración**

1. Inicia sesión en `POST /api/Auth/login` con una cuenta ficticia local.
2. Usa el token como `Authorization: Bearer <token>` para consultar
   `GET /api/LogsActividad` con rol estudiante; resultado esperado: `403`.
3. Con ese mismo token, solicita el kardex de otro estudiante en
   `GET /api/Documentos/estudiante/{id}/kardex`; resultado esperado: `403`.
4. Captura petición y respuesta, ocultando token y datos personales. Si no
   ejecutas una prueba, márcala como pendiente, no como aprobada.

**Cierre:** el escaneo ZAP reportó los dos encabezados ausentes indicados en la
diapositiva 7. Pueden evaluarse como mejora posterior; esta guía no cambia la
configuración de seguridad del proyecto.

---

## Referencias

- SAST Semgrep CLI: https://docs.semgrep.dev/getting-started/cli
- Semgrep Community Edition: https://docs.semgrep.dev/getting-started/quickstart-ce
- ZAP API Scan y opciones de modo seguro: https://www.zaproxy.org/docs/docker/api-scan/
- Autenticación JWT: [`Program.cs`](../../SecureCampus.API/Program.cs)
- Hash de contraseñas: [`PasswordService.cs`](../../SecureCampus.API/Services/PasswordService.cs)
- Control por rol/propiedad: [`CalificacionesController.cs`](../../SecureCampus.API/Controllers/CalificacionesController.cs)
- Endpoint administrativo usado en la prueba: [`LogsActividadController.cs`](../../SecureCampus.API/Controllers/LogsActividadController.cs)
