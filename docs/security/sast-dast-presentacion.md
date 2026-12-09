# Presentación Canva: SAST y DAST en SecureCampus

Guion listo para copiar. Cada diapositiva indica **texto para pegar**, una nota
breve para exponer y **la evidencia exacta que debes abrir/capturar**.

## Resultados que sí se ejecutaron

Ejecuciones locales del 9 de diciembre de 2026:

- **Semgrep frontend:** 76 archivos, 23 reglas ejecutadas, 0 hallazgos.
- **Semgrep API C#:** 105 archivos, 27 reglas ejecutadas, 0 hallazgos.
- **OWASP ZAP Safe Mode:** 85 URLs importadas, 117 PASS, 2 WARN, 0 FAIL.
- **Prueba HTTP sin token:** `GET /api/LogsActividad` respondió `401 Unauthorized`.

“Cero hallazgos” significa que esas reglas no encontraron coincidencias; no
demuestra que el sistema no tenga vulnerabilidades. ZAP se ejecutó en Safe Mode
(`-S`), sin active scan. No se ejecutó la prueba autenticada de rol/IDOR descrita
en la diapositiva 8.

## Abre aquí los resultados reales

- [Salida Semgrep frontend](evidencias/semgrep-frontend.txt)
- [Salida Semgrep API C#](evidencias/semgrep-api-csharp.txt)
- [Reporte visual OWASP ZAP — HTML](evidencias/zap-report.html)
- [Salida completa ZAP — TXT](evidencias/zap-console.txt)
- [Datos del reporte ZAP — JSON](evidencias/zap-report.json)
- [Respuesta real de la prueba sin token — TXT](evidencias/dast-401.txt)

## Antes de ejecutar comandos: ¿para qué sirve Docker?

Docker ejecuta **Semgrep o ZAP en un contenedor temporal**; no arranca SecureCampus
ni instala paquetes dentro del proyecto. La API se arranca aparte con `dotnet`.
Semgrep usa la imagen `semgrep/semgrep` y ZAP usa
`ghcr.io/zaproxy/zaproxy:stable`; Docker descarga cada imagen la primera vez y
después la reutiliza. **Si solo vas a abrir los reportes ya guardados, no
necesitas Docker.**

1. **Windows/macOS:** abre Docker Desktop y espera a que indique que el motor
   está ejecutándose.
2. **Linux:** si usas Docker Engine y el servicio no está iniciado, ejecuta:

   ```bash
   sudo systemctl start docker
   ```

3. En una terminal, comprueba que Docker está listo:

   ```bash
   docker info
   ```

   Si aparece información de `Server Version`, ya está activo. Si dice que no
   puede conectarse al daemon, inicia Docker Desktop o el servicio de Docker y
   repite `docker info`.

En los comandos de Semgrep, `-v "$PWD:/src:ro"` comparte el código con el
contenedor en modo **solo lectura**. `--rm` elimina el contenedor al terminar;
no borra el código ni los reportes guardados.

### Comandos rápidos de SAST

Estos comandos repiten el análisis y muestran el resumen en la terminal. Se
ejecutan desde la raíz del repositorio; no modifican el código:

```bash
docker run --rm -e SEMGREP_SEND_METRICS=off -v "$PWD:/src:ro" semgrep/semgrep semgrep scan --config=p/security-audit /src/securecampus-ui
```

```bash
docker run --rm -e SEMGREP_SEND_METRICS=off -v "$PWD:/src:ro" semgrep/semgrep semgrep scan --config=p/csharp /src/SecureCampus.API
```

**Alternativa sin Docker:** instala Semgrep CLI una sola vez:

```bash
pipx install semgrep
```

Después ejecuta estos comandos cortos:

```bash
semgrep scan --config=p/security-audit securecampus-ui
semgrep scan --config=p/csharp SecureCampus.API
```

Docker se necesita para las versiones `docker run`; **no** es requisito si usas
la alternativa de Semgrep CLI.

---

# SAST — análisis estático del código

## Diapositiva 1 — Qué es SAST y qué analizamos

**Pega en Canva**

> **SAST analiza el código fuente sin ejecutar la aplicación.** En SecureCampus
> usamos Semgrep para revisar el frontend TypeScript/JavaScript y la API C# con
> reglas de seguridad. El análisis se hace antes de poner la aplicación en
> funcionamiento.

**Guion breve**

> Semgrep busca patrones de código que sus reglas consideran riesgosos. Revisamos
> el frontend y el backend por separado porque usan lenguajes distintos.

**Evidencia exacta**

- Para mostrar el alcance, abre [semgrep-frontend.txt](evidencias/semgrep-frontend.txt)
  y captura la parte superior donde dice `Scanning 76 files` y muestra los
  lenguajes.
- Abre [semgrep-api-csharp.txt](evidencias/semgrep-api-csharp.txt) y captura
  `Scanning 105 files with 27 csharp rules`.
- En Canva puedes representar el proceso como:
  `Código fuente (UI + API) → Semgrep → resultados`.

---

## Diapositiva 2 — SAST del frontend

**Pega en Canva**

> **Frontend — Semgrep `p/security-audit`**
> 76 archivos revisados · 23 reglas ejecutadas · 100 % de líneas parseadas ·
> **0 hallazgos**

**Guion breve**

> Este resultado corresponde al frontend. No significa que sea imposible tener
> errores: significa que esta ejecución de estas reglas no encontró coincidencias.

**Evidencia exacta para la captura**

1. Abre [semgrep-frontend.txt](evidencias/semgrep-frontend.txt).
2. Captura juntas estas líneas:
   - `Scanning 76 files tracked by git`
   - `Scan completed successfully`
   - `Findings: 0`
   - `Rules run: 23`
   - `Targets scanned: 76`
   - `Parsed lines: ~100.0%`
3. La salida completa está guardada en ese TXT; no tienes que volver a ejecutar
   Semgrep para copiar el resultado.

**Comando real para repetir y guardar la salida** — terminal en la raíz del
repo, con Docker activo:

```bash
set -o pipefail; docker run --rm -e SEMGREP_SEND_METRICS=off -v "$PWD:/src:ro" semgrep/semgrep semgrep scan --config=p/security-audit /src/securecampus-ui 2>&1 | tee docs/security/evidencias/semgrep-frontend.txt
```

`tee` muestra la salida y la vuelve a guardar en el TXT de evidencia.

---

## Diapositiva 3 — SAST de la API C#

**Pega en Canva**

> **Backend — Semgrep `p/csharp`**
> 105 archivos C# revisados · 27 reglas ejecutadas · 100 % de líneas parseadas ·
> **0 hallazgos**

**Guion breve**

> El backend se escaneó con reglas C# específicas; no usamos el resultado del
> frontend como si cubriera también la API.

**Evidencia exacta para la captura**

1. Abre [semgrep-api-csharp.txt](evidencias/semgrep-api-csharp.txt).
2. Captura `Scanning 105 files with 27 csharp rules` y, debajo, el bloque
   `Scan Summary` con `Findings: 0`, `Rules run: 27` y `Targets scanned: 105`.
3. Si quieres mostrar dónde están los archivos, abre VS Code en
   `SecureCampus.API/Controllers/`; no presentes un archivo como “hallazgo”,
   porque Semgrep no reportó hallazgos.

**Comando real para repetir y guardar la salida**

```bash
set -o pipefail; docker run --rm -e SEMGREP_SEND_METRICS=off -v "$PWD:/src:ro" semgrep/semgrep semgrep scan --config=p/csharp /src/SecureCampus.API 2>&1 | tee docs/security/evidencias/semgrep-api-csharp.txt
```

`tee` muestra la salida y la vuelve a guardar en el TXT de evidencia.

---

## Diapositiva 4 — Qué controles se revisan en el código

**Pega en Canva**

> Además del escaneo, revisamos controles que protegen autenticación y datos:
> validación del JWT, contraseñas con hash y autorización por rol y propiedad
> del recurso. Estos son controles del código, **no hallazgos de Semgrep**.

**Guion breve**

> Semgrep dio cero hallazgos con las reglas usadas. Estos fragmentos sirven para
> enseñar qué controles inspeccionamos manualmente y dónde viven.

**Fragmentos exactos para pegar o capturar**

**1. Validación del token** — [`Program.cs`, líneas 78–83](../../SecureCampus.API/Program.cs#L78)

```csharp
ValidateIssuer = true,
ValidateAudience = true,
ValidateLifetime = true,
ValidateIssuerSigningKey = true,
```

**2. Hash de contraseña** — [`PasswordService.cs`, líneas 18–44](../../SecureCampus.API/Services/PasswordService.cs#L18)

```csharp
return _hasher.HashPassword(usuario, password);
```

```csharp
var resultado = _hasher.VerifyHashedPassword(
    usuario, usuario.Password, password);
```

**3. El profesor solo modifica sus cursos** — [`CalificacionesController.cs`, líneas 43–61](../../SecureCampus.API/Controllers/CalificacionesController.cs#L43)

```csharp
[Authorize(Roles = RolProfesor)]
...
if (curso.ProfesorId != UsuarioActualId)
{
    return Prohibido("Solo puedes registrar calificaciones en tus propios grupos.");
}
```

**Cómo sacar la captura:** abre el archivo enlazado y presiona `Ctrl+G` en VS
Code; escribe el número de línea indicado. Captura el nombre del archivo y el
bloque completo. Usa 2 o 3 capturas si no cabe todo legible en una sola.

---

# DAST — análisis dinámico de la aplicación

## Diapositiva 5 — Qué se probó en ejecución

**Pega en Canva**

> **DAST envía peticiones a una aplicación en funcionamiento.** Probamos la API
> local de SecureCampus a través de su definición Swagger/OpenAPI. ZAP importó
> **85 URLs** para revisar las respuestas HTTP.

**Guion breve**

> El análisis fue contra localhost, no contra producción. Se usó una base
> SQLite temporal con las migraciones aplicadas para no tocar datos del proyecto.

**Evidencia exacta para la captura**

- Abre [zap-console.txt](evidencias/zap-console.txt).
- Captura las primeras dos líneas:
  `Number of Imported URLs: 85` y `Total of 85 URLs`.
- Esa salida es evidencia de que ZAP cargó la definición OpenAPI del backend.

**Preparación reproducible — Linux**

Desde la raíz, crea el esquema en una base desechable y arranca la API con esa
misma base:

```bash
ConnectionStrings__DefaultConnection='Data Source=/tmp/securecampus-dast-test.db' \
  dotnet ef database update --project SecureCampus.API
```

```bash
ASPNETCORE_ENVIRONMENT=Development \
ConnectionStrings__DefaultConnection='Data Source=/tmp/securecampus-dast-test.db' \
  dotnet run --project SecureCampus.API --launch-profile http
```

Deja la API ejecutándose en una terminal. **Docker no inicia la API**; solo se
usa después para ejecutar ZAP. Swagger debe responder en
`http://localhost:5110/swagger/v1/swagger.json`. No uses una base con datos
reales: el inicio de la API puede actualizar contraseñas existentes.

Comprobación rápida desde otra terminal:

```bash
curl -I http://localhost:5110/swagger/v1/swagger.json
```

Debe responder con un estado HTTP `200`.

---

## Diapositiva 6 — Resultado del escaneo DAST con ZAP

**Pega en Canva**

> **OWASP ZAP Safe Mode (`-S`)**
> 85 URLs importadas · 117 PASS · **2 WARN** · 0 FAIL
> Los avisos detectan encabezados HTTP ausentes.

**Guion breve**

> ZAP no ejecutó active scan. Los WARN son señales para revisar configuración;
> no equivalen a una vulnerabilidad explotada.

**Evidencia exacta para la captura**

1. Abre [zap-report.html](evidencias/zap-report.html) en un navegador.
2. Captura el resumen que muestra `117 PASS`, `2 WARN` y `0 FAIL`.
3. En el mismo reporte, captura la tabla con:
   - `X-Content-Type-Options Header Missing` — alerta `10021`.
   - `Cross-Origin-Resource-Policy Header Missing or Invalid` — alerta `90004`.
   Ambas alertas aparecieron en `swagger/v1/swagger.json` y
   `api/Auth/recuperar`; ZAP las clasificó como `WARN`, no como `FAIL`.
4. La salida de consola equivalente está en [zap-console.txt](evidencias/zap-console.txt),
   líneas 120–126.

**Comando real que produjo el reporte** — ejecútalo en otra terminal mientras
la API sigue ejecutándose:

Versión corta: muestra los resultados en la terminal, pero no crea un reporte
HTML/JSON:

```bash
docker run --rm --network host ghcr.io/zaproxy/zaproxy:stable zap-api-scan.py -t http://127.0.0.1:5110/swagger/v1/swagger.json -f openapi -S
```

Versión completa: crea el reporte que puedes abrir en el navegador:

```bash
docker run --rm --network host \
  -v "$PWD/docs/security/evidencias:/zap/wrk:rw" \
  -t ghcr.io/zaproxy/zaproxy:stable zap-api-scan.py \
  -t http://127.0.0.1:5110/swagger/v1/swagger.json \
  -f openapi -S \
  -r /zap/wrk/zap-report.html \
  -J /zap/wrk/zap-report.json
```

Este comando escribe el HTML/JSON en `docs/security/evidencias/` y reemplaza
los reportes con el mismo nombre. `--network host` conecta el contenedor a
`localhost` en Linux; `-v ...:rw` permite guardar los reportes; `-f openapi`
indica el formato de Swagger y `-S` activa Safe Mode. ZAP puede terminar con
código `2` cuando hay WARN y ningún FAIL; en este caso el análisis sí se completó.
Estos comandos de ZAP están escritos para Linux. En Windows con Docker Desktop,
quita `--network host` y usa `host.docker.internal` en la URL de destino.

---

## Diapositiva 7 — Prueba real de autenticación

**Pega en Canva**

> **Prueba sin token:** `GET /api/LogsActividad`
> Resultado observado: **401 Unauthorized**
> La bitácora no se entrega a una petición anónima.

**Guion breve**

> Repetimos una petición HTTP real contra la API local sin enviar el encabezado
> Bearer. El servidor respondió 401, como corresponde a un usuario no autenticado.

**Evidencia exacta para la captura**

- Abre [dast-401.txt](evidencias/dast-401.txt).
- Captura la primera línea `HTTP/1.1 401 Unauthorized`; también aparece
  `WWW-Authenticate: Bearer`.
- Para capturar el origen del permiso, abre [`LogsActividadController.cs`, línea 15](../../SecureCampus.API/Controllers/LogsActividadController.cs#L15)
  y muestra el atributo de autorización.

**Fragmento exacto de código**

```csharp
[Authorize(Roles = nameof(RolUsuario.Administrador))]
public class LogsActividadController : ControllerBase
```

**Petición que se probó**

```bash
curl -i http://localhost:5110/api/LogsActividad
```

---

## Diapositiva 8 — Control de acceso a recursos y límite de la prueba

**Pega en Canva**

> SecureCampus también comprueba que el usuario solo acceda a recursos propios.
> El código compara el ID del JWT con el ID del estudiante solicitado. **Ese caso
> está documentado en el código, pero no se ejecutó con un usuario autenticado
> en esta corrida de DAST.**

**Guion breve**

> Este es el siguiente caso dinámico recomendado: iniciar sesión con un estudiante
> de prueba y pedir el kardex de otro. No lo reportamos como aprobado porque no
> se ejecutó con credenciales de demostración.

**Fragmento exacto para mostrar**

[`DocumentosController.cs`, método `DescargarKardex`, líneas 154–174](../../SecureCampus.API/Controllers/DocumentosController.cs#L154)

```csharp
if (usuarioId != estudianteId)
{
    return Forbid();
}
```

También se valida la propiedad del curso en
[`CalificacionesController.cs`, líneas 53–61](../../SecureCampus.API/Controllers/CalificacionesController.cs#L53):

```csharp
if (curso.ProfesorId != UsuarioActualId)
{
    return Prohibido("Solo puedes registrar calificaciones en tus propios grupos.");
}
```

**Captura:** usa VS Code con `Ctrl+G` y las líneas indicadas. Etiquétala como
**control de autorización en el código**, no como resultado de la prueba DAST.
Para afirmar que el caso IDOR pasó, habría que probarlo aparte con dos cuentas
ficticias y guardar la respuesta `403`.

---

## Lista rápida para terminar las capturas

1. **SAST frontend:** [semgrep-frontend.txt](evidencias/semgrep-frontend.txt),
   captura resumen `76 / 23 / 0`.
2. **SAST API:** [semgrep-api-csharp.txt](evidencias/semgrep-api-csharp.txt),
   captura resumen `105 / 27 / 0`.
3. **Controles de código:** usa los enlaces y líneas de la diapositiva 4.
4. **DAST ZAP:** [zap-report.html](evidencias/zap-report.html), captura
   `117 PASS / 2 WARN / 0 FAIL` y los dos encabezados.
5. **HTTP 401:** [dast-401.txt](evidencias/dast-401.txt), captura el status y
   acompáñalo con el atributo de `LogsActividadController.cs`.
6. No marques el caso de kardex/IDOR como ejecutado; en esta guía aparece como
   control del código y prueba pendiente.
