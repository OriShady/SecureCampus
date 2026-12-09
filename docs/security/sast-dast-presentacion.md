# Guion para Canva: SAST y DAST en SecureCampus

Guía lista para copiar y pegar en una presentación. Incluye cuatro diapositivas
de SAST y cuatro de DAST, con texto breve, guion oral, ubicación de evidencia
y pasos para obtener capturas.

## Antes de presentar: alcance real

En el repositorio hay controles de seguridad implementados en el código, pero
no se encontró configuración de un escáner automático SAST/DAST ni de una
integración de estos análisis en CI. Por eso:

- Presenta los fragmentos de código como **controles que se pueden inspeccionar
  estáticamente**, no como el resultado de un escáner SAST.
- Presenta las pruebas HTTP de las diapositivas DAST como **pruebas dinámicas
  que tú ejecutarás localmente**. No digas que ya se ejecutó OWASP ZAP si no lo
  ejecutaste.
- `dotnet build` y `npm run lint` sirven para compilar y revisar estilo/errores
  del frontend; **no equivalen a un análisis SAST**.
- Usa solo la instancia local y datos ficticios. No escanees sistemas ajenos,
  producción ni cuentas reales sin autorización.

---

# SAST — análisis estático del código

## Diapositiva 1 — ¿Qué revisa SAST?

**Texto para la diapositiva**

> SAST analiza el código fuente sin ejecutar la aplicación. En SecureCampus,
> el análisis se enfoca en la API ASP.NET Core y busca errores en autenticación,
> autorización, manejo de datos y exposición de información.

**Para explicar**

> Revisamos el código antes de que la aplicación atienda peticiones. El objetivo
> es detectar patrones inseguros temprano: por ejemplo, rutas sin protección,
> validaciones incompletas o secretos escritos directamente en el código. En
> este repositorio podemos mostrar controles implementados, aunque todavía no
> hay un escáner SAST automatizado configurado.

**Evidencia para mostrar**

- Captura del explorador de VS Code mostrando `SecureCampus.API/Program.cs`,
  `Controllers/` y `Services/`.
- Como segunda evidencia, muestra el bloque de autenticación de
  [`Program.cs`](../../SecureCampus.API/Program.cs#L75).

**Cómo sacar la captura**

1. Abre el repositorio en VS Code.
2. Expande `SecureCampus.API` y muestra `Controllers` y `Services`.
3. Abre `Program.cs` en la sección **Configuración JWT**.
4. Toma una captura donde se vean el archivo y el código, sin mostrar valores
   de secretos o configuración local.

---

## Diapositiva 2 — Autenticación y contraseñas

**Texto para la diapositiva**

> La API valida firma, emisor, audiencia y vigencia del JWT. Además, por
> defecto requiere un usuario autenticado; el login es una excepción explícita.
> Las contraseñas se verifican con el `PasswordHasher` de ASP.NET Core.

**Para explicar**

> Estos controles protegen la identidad y reducen el riesgo de aceptar tokens
> manipulados o contraseñas almacenadas directamente. En la revisión estática
> buscamos que la validación del token esté activa y que el código compare
> contraseñas usando un hash, no una comparación de texto plano.

**Fragmento de evidencia — `SecureCampus.API/Program.cs`**

```csharp
ValidateIssuer = true,
ValidateAudience = true,
ValidateLifetime = true,
ValidateIssuerSigningKey = true,
```

La política general de autenticación también está en
[`Program.cs`](../../SecureCampus.API/Program.cs#L128), y el verificador de
contraseñas en [`PasswordService.cs`](../../SecureCampus.API/Services/PasswordService.cs#L8).

**Cómo sacar la captura**

1. En `Program.cs`, muestra las cuatro opciones `Validate...` y la política
   `FallbackPolicy` que exige autenticación.
2. En `PasswordService.cs`, muestra el uso de `VerifyHashedPassword`.
3. Usa dos capturas si el código no cabe legiblemente en una sola.

---

## Diapositiva 3 — Autorización y acceso a recursos

**Texto para la diapositiva**

> No basta con tener un token: el rol y la propiedad del recurso también se
> comprueban en el servidor. Por ejemplo, solo el profesor asignado puede
> registrar calificaciones en su curso.

**Para explicar**

> En SAST se revisa si los identificadores que llegan desde una petición se
> aceptan sin comprobar permisos. En este caso, el controlador compara el
> profesor del curso con el usuario identificado en el JWT. El controlador de
> documentos también compara el estudiante solicitado con el usuario autenticado
> antes de entregar su kardex.

**Fragmento de evidencia — `SecureCampus.API/Controllers/CalificacionesController.cs`**

```csharp
[Authorize(Roles = RolProfesor)]
...
if (curso.ProfesorId != UsuarioActualId)
{
    return Prohibido("Solo puedes registrar calificaciones en tus propios grupos.");
}
```

Consulta también [`ApiBaseController.cs`](../../SecureCampus.API/Controllers/ApiBaseController.cs#L10)
y el método `DescargarKardex` en
[`DocumentosController.cs`](../../SecureCampus.API/Controllers/DocumentosController.cs#L154).

**Cómo sacar la captura**

1. Abre `CalificacionesController.cs` y muestra el atributo `[Authorize]` y la
   comparación con `UsuarioActualId`.
2. Para la evidencia adicional de IDOR, abre `DocumentosController.cs` en
   `DescargarKardex` y muestra la comparación del ID del token con el ID
   solicitado.
3. En Canva, agrega una flecha o resaltado entre la identidad del token y la
   comprobación del recurso.

---

## Diapositiva 4 — Evidencia, límites y siguiente paso

**Texto para la diapositiva**

> La revisión del código muestra controles de seguridad concretos. Para
> automatizar SAST, falta integrar un escáner y guardar su reporte en el flujo
> de desarrollo.

**Para explicar**

> La compilación ayuda a encontrar errores, pero no prueba por sí sola que el
> código sea seguro. El siguiente paso es ejecutar un escáner SAST sobre la API
> y el frontend, revisar cada hallazgo y registrar cuáles se corrigen o se
> aceptan con justificación.

**Evidencia para mostrar**

- Captura de una terminal con la compilación, si quieres demostrar que el
  proyecto se construye:

  ```bash
  dotnet build SecureCampus.API/SecureCampus.API.csproj
  ```

- Para el frontend, desde la raíz:

  ```bash
  npm run lint --prefix securecampus-ui
  ```

**Nota importante:** etiqueta estas capturas como **compilación/lint**, no como
“reporte SAST”. Si el profesor pide el resultado de una herramienta SAST, hay
que instalar/configurar un escáner (por ejemplo, Semgrep o CodeQL), ejecutarlo
contra el código y añadir su reporte real.

---

# DAST — análisis dinámico de la aplicación

## Diapositiva 5 — ¿Qué revisa DAST?

**Texto para la diapositiva**

> DAST prueba la aplicación mientras está en ejecución. En SecureCampus se
> pueden comprobar respuestas HTTP, autenticación, permisos por rol y acceso a
> recursos desde una instancia local.

**Para explicar**

> A diferencia de SAST, DAST no inspecciona el código: envía peticiones a la
> API y observa las respuestas. Para esta demostración arrancaremos SecureCampus
> en `localhost` y probaremos una ruta protegida sin token. La evidencia será
> la petición y el código HTTP que devuelve la API.

**Preparación**

1. Abre una terminal en la raíz del repositorio.
2. Inicia la API local:

   ```bash
   dotnet run --project SecureCampus.API --launch-profile http
   ```

3. Mantén esa terminal abierta. El perfil local `http` usa
   `http://localhost:5110` según `SecureCampus.API/Properties/launchSettings.json`.
4. Si la API no inicia, resuelve primero el error de configuración o de base
   de datos; no tomes una captura de un intento fallido como resultado DAST.

**Evidencia visual**

- Captura de la terminal indicando que la API está escuchando en el host local.
- No expongas credenciales, tokens ni datos personales.

---

## Diapositiva 6 — Prueba dinámica: endpoint sin token

**Texto para la diapositiva**

> Se envía una petición sin credenciales a una ruta administrativa. El resultado
> esperado es `401 Unauthorized`, señal de que la API no entrega la información
> a un usuario no autenticado.

**Petición**

```bash
curl -i http://localhost:5110/api/LogsActividad
```

**Resultado esperado**

```text
HTTP/1.1 401 Unauthorized
```

**Para explicar**

> La ruta `api/LogsActividad` está restringida a administradores. Sin token, la
> petición no debe devolver registros de auditoría. Esta prueba verifica el
> comportamiento observable de la aplicación en ejecución; no es una simulación
> de ataque contra un sistema externo.

**Cómo sacar la captura**

1. Con la API ejecutándose, abre una segunda terminal.
2. Ejecuta el comando anterior.
3. Captura el comando y la línea `401 Unauthorized`.
4. Si aparece otro código o un error de conexión, anótalo como resultado real
   y revisa la configuración antes de presentar la prueba como aprobada.

**Código relacionado:** la política general está en
[`Program.cs`](../../SecureCampus.API/Program.cs#L128) y el permiso administrativo
de la ruta en [`LogsActividadController.cs`](../../SecureCampus.API/Controllers/LogsActividadController.cs#L10).

---

## Diapositiva 7 — Prueba dinámica: rol y propiedad del recurso

**Texto para la diapositiva**

> Con un usuario autenticado, se comprueba que un rol insuficiente o un ID de
> otro estudiante no permitan consultar recursos protegidos. El resultado
> esperado en estos casos es `403 Forbidden`.

**Prueba A: rol insuficiente**

1. Usa Thunder Client o Postman contra la instancia local.
2. Envía `POST http://localhost:5110/api/Auth/login` con credenciales de una
   cuenta **ficticia de estudiante de la base local de demostración**.
3. Copia el campo `token` de la respuesta solo en el cliente REST.
4. Envía `GET http://localhost:5110/api/LogsActividad` con
   `Authorization: Bearer <token>`.
5. Resultado esperado para estudiante: `403 Forbidden`.

**Prueba B: acceso a recurso de otro estudiante**

1. Con el token del estudiante de prueba, solicita
   `GET /api/Documentos/estudiante/{id-de-otro-estudiante}/kardex`.
2. Usa un ID de otro estudiante existente en la base **local de demostración**.
3. Resultado esperado: `403 Forbidden`; no se debe descargar el kardex.

**Para explicar**

> DAST confirma el comportamiento desde el cliente. La autorización por rol
> protege la bitácora y la comparación entre el usuario del token y el ID
> solicitado evita que un estudiante consulte el recurso de otro.

**Evidencia visual**

- Captura de la petición y el estado `403`.
- Oculta el token completo y cualquier nombre, correo o dato académico.
- No uses credenciales de producción. Si no tienes una base local con datos
  ficticios, presenta solo la prueba sin token de la diapositiva anterior.

---

## Diapositiva 8 — Resultados y cierre de DAST

**Texto para la diapositiva**

> Las pruebas locales verifican autenticación y autorización desde HTTP. Para
> hacer DAST automatizado de forma repetible, se puede añadir OWASP ZAP contra
> un entorno de pruebas aislado y conservar el reporte.

**Para explicar**

> Un resultado esperado no significa que toda la aplicación esté libre de
> vulnerabilidades. Estas pruebas cubren rutas concretas. El siguiente paso es
> ampliar los casos, repetirlos después de cambios y, con autorización, correr
> un escáner dinámico como ZAP exclusivamente contra el entorno de pruebas.

**Mini-reporte para incluir en la diapositiva**

| Prueba | Resultado esperado | Resultado observado |
|---|---|---|
| `GET /api/LogsActividad` sin token | 401 | Anotar tras ejecutar |
| `GET /api/LogsActividad` con token de estudiante | 403 | Anotar tras ejecutar |
| Kardex con ID de otro estudiante | 403 | Anotar tras ejecutar |

**Evidencia visual**

- Captura del reporte completado y una captura representativa de cada estado
  HTTP.
- Si no ejecutaste alguna prueba, déjala como **pendiente**; no la marques como
  aprobada.
- El repositorio no muestra actualmente una configuración de OWASP ZAP ni otro
  escáner DAST. No afirmes que existe un reporte automatizado hasta generarlo.

---

## Referencias del proyecto

- Autenticación JWT y política general:
  [`SecureCampus.API/Program.cs`](../../SecureCampus.API/Program.cs)
- Inicio de sesión y emisión del token:
  [`SecureCampus.API/Controllers/AuthController.cs`](../../SecureCampus.API/Controllers/AuthController.cs)
- Hash de contraseñas:
  [`SecureCampus.API/Services/PasswordService.cs`](../../SecureCampus.API/Services/PasswordService.cs)
- Roles y control por usuario:
  [`SecureCampus.API/Controllers/CalificacionesController.cs`](../../SecureCampus.API/Controllers/CalificacionesController.cs)
- Descarga de kardex:
  [`SecureCampus.API/Controllers/DocumentosController.cs`](../../SecureCampus.API/Controllers/DocumentosController.cs)
- Ruta de auditoría:
  [`SecureCampus.API/Controllers/LogsActividadController.cs`](../../SecureCampus.API/Controllers/LogsActividadController.cs)
- Puerto local:
  [`SecureCampus.API/Properties/launchSettings.json`](../../SecureCampus.API/Properties/launchSettings.json)
