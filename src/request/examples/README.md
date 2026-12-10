# Ejemplos de uso de libwreq

Ejemplos listos para usar de la librería C `libwreq.dll` (envoltura de WinHTTP)
desde **.NET (C#)** y **FoxPro (Visual FoxPro 9)**.

- Español: este archivo. English: [README.en.md](README.en.md)

## Contenido

```
examples/
├── csharp/                     Ejemplos .NET (C#)
│   ├── EjemplosLibwreq.csproj  Proyecto de consola (net8.0, x86)
│   ├── Libwreq.cs              Capa P/Invoke completa de la API (core_request/core_rest/core_req_file)
│   └── Program.cs              12 grupos de ejemplos, cada uno con verificación [OK]/[MAL]
├── foxpro/                     Ejemplos FoxPro
│   ├── libwreq_foxpro.prg      Capa de interoperabilidad: DECLARE + funciones wq*
│   ├── libwreq_ejemplos.prg    Programa de demostración (DO libwreq_ejemplos)
│   └── request_stdcall.def     Copia de referencia del request.def (ya aplicado en core/)
└── README.md / README.en.md    Este documento
```

## Requisitos

| | .NET | FoxPro |
|---|---|---|
| Runtime | .NET 8 SDK (o superior) | Visual FoxPro 9 (32 bits) |
| DLL | `libwreq.dll` compilada **Win32 (x86)** con exports `__stdcall` y nombres planos | igual |
| Red | Salida a Internet (usa jsonplaceholder.typicode.com y httpbin.org) | igual |

> **Importante — arquitectura:** la DLL es de **32 bits**. El proyecto C# debe
> compilar con `PlatformTarget = x86` (ya está en el `.csproj`). Un proceso de
> 64 bits no puede cargarla.

## Compilar la DLL: `__stdcall` con nombres planos

El repo **ya está configurado** para exportar así (`CORE_API <tipo> CORE_CALL
<nombre>` en cabeceras y definiciones, y los 19 nombres planos en
`core/request.def`), así que con `cmp_dll.bat` alcanza. Estas son las reglas que
hay que respetar si se toca esa parte:

```c
/* core_request.h */          CORE_API BOOL CORE_CALL WConnect(...);
/* core_request.c */          BOOL   CORE_CALL WConnect(...) { ... }
```

Notas verificadas compilando la librería:

- **No usar `CORE_EXPORT` como prefijo**: expande a `__declspec(dllexport)
  __stdcall BOOL WConnect(...)` y MSVC da **error C2059**. El orden válido es
  `CORE_API <tipo> CORE_CALL <nombre>`.
- `CORE_CALL` debe ir **en las cabeceras y en las definiciones** de los `.c`
  (si falta en las definiciones: **C2373**).
- El typedef del callback (`FnProgressCallback`) está **duplicado**: en
  `core_req_file.h` y en `core_req_file.c`. Si se le cambia la convención, hay
  que hacerlo en **los dos**.
- Los nombres del `.def` van **tal cual se exportan**, sin `_` ni `@n`: con la
  sección `EXPORTS` vacía saldrían decorados (`_WConnect@16`).
- Resultado verificado de la build: los 19 `W*` exportados **planos** más
  `FreeBufferC` (viene de `libio`), que es con la que los ejemplos liberan la
  memoria que devuelve la DLL.

## Ejemplos C#

```bat
cd src\request\examples\csharp
dotnet run -c Release
```

El proyecto copia automáticamente `libwreq.dll` desde `bin/x32-AMD64/Release/`
si existe (ver el `ItemGroup` del `.csproj`); si compilaste la DLL en otro lado,
copiala a mano junto al ejecutable.

Cobertura de `Program.cs`:

1. `WParseUrl` — analizar URL (host, puerto, https) y liberar memoria
2. `WConnect` + `WRestGet` — GET HTTPS con headers
3. `WRestPost` — crear recurso con cuerpo JSON
4. `WRestPut` / `WRestPatch` / `WRestDelete`
5. `WRestOptions`
6. `WRestFormPost` — `x-www-form-urlencoded`
7. `WRestMultipartPost` — subir un archivo
8. `WDownloadToFile` — descargar directo a disco
9. `WRequestToFile` — subir archivo y guardar la respuesta
10. `WRequestToStream` — descarga con callback de progreso
11. `WRequest` + `WCloseRequest` — control total de la petición
12. **Conexión persistente** — 9 pedidos al mismo sitio con un solo
    `WConnect`/`WDisconnect`

Estado: ejecutados contra la DLL compilada con estos fuentes → **43/43
verificaciones en verde**.

Convenciones usadas en los ejemplos:

- Cadenas de entrada en **UTF-8** (`LPUTF8Str`); respuestas leídas con
  `Marshal.PtrToStringUTF8`.
- Los buffers que devuelve la DLL (respuestas, `WParseUrl`) se liberan con
  `FreeBufferC` (helper `Libwreq.Free`).
- El callback de progreso es `__stdcall` porque el typedef de C se declara con
  `CORE_CALL`; si ese typedef queda `__cdecl`, cambiar el
  `UnmanagedFunctionPointer` del delegado a `CallingConvention.Cdecl`.
- `WRequest` deja abierto el handle del request: hay que cerrarlo con
  `WCloseRequest` (los helpers `WRest*` lo cierran por dentro).

## Conexión persistente (el punto fuerte de la librería)

Un `WConnect` abre una **sesión** de WinHTTP que se reutiliza en todos los
pedidos siguientes: no se vuelve a conectar en cada request. El ejemplo 12 de
`Program.cs` (y la sección 12 de `libwreq_ejemplos.prg`) hace 9 pedidos al mismo
sitio sobre una sola conexión y la cierra al final:

- con los helpers `WRest*` cada pedido abre y cierra su propio request, y todos
  comparten la misma conexión (no hay que hacer nada especial);
- con `WRequest` de bajo nivel el handle del request queda abierto: hay que
  cerrarlo con `WCloseRequest`;
- la DLL mantiene viva la sesión con un heartbeat `OPTIONS` cada 180 segundos y
  reconecta automáticamente si el socket se cae. Por eso conviene conectar una
  vez y reconectar solo al terminar, no en cada pedido.

## Ejemplos FoxPro

```bat
cd src\request\examples\foxpro
DO libwreq_ejemplos
```

`libwreq_foxpro.prg` es una librería de procedimientos (cargar con
`SET PROCEDURE TO libwreq_foxpro ADDITIVE`). Expone:

| Función | Equivalente C | Notas |
|---|---|---|
| `wqConectar(agente, host, puerto, proxy)` | `WConnect` | guarda el handle global |
| `wqDesconectar()` | `WDisconnect` | |
| `wqGetJson(ruta, headers)` | `WRestGet` | |
| `wqPostJson(ruta, cuerpo, headers)` | `WRestPost` | |
| `wqPutJson` / `wqPatchJson` | `WRestPut` / `WRestPatch` | |
| `wqDeleteJson(ruta, headers)` | `WRestDelete` | |
| `wqOptionsJson(ruta, headers, params)` | `WRestOptions` | |
| `wqFormPost(ruta, token, form)` | `WRestFormPost` | |
| `wqMultipart(ruta, boundary, archivo, headers)` | `WRestMultipartPost` | |
| `wqBajar(verbo, ruta, archivo)` | `WDownloadToFile` | ruta ANSI |
| `wqRequestToFile(verbo, ruta, ct, entrada, salida, boundary)` | `WRequestToFile` | rutas ANSI |
| `wqStream(verbo, ruta, postdata)` | `WRequestToStream` | devuelve texto; sin callback |
| `wqRequest(verbo, ruta, headers, ct, boundary, cuerpo, archivo)` | `WRequest` | |
| `wqCerrarRequest()` | `WCloseRequest` | |
| `wqPtrToStr(puntero)` / `wqLiberar(puntero)` | — | `char*` → cadena VFP / `FreeBufferC` |

Estado de cada operación en las variables públicas `gnWqOk`, `gnWqStatus`
(código HTTP) y `gnWqError`.

Detalles de los ejemplos FoxPro:

- Los `char**` de salida se recuperan como `INTEGER @` y se leen con
  `lstrlenA` + `RtlMoveMemory` (`wqPtrToStr`). **Solo para respuestas de texto**:
  la lectura se detiene en el primer byte NUL; para binario usá `wqBajar` o
  `wqRequestToFile`.
- Las cadenas se pasan a la DLL como **UTF-8** con `STRCONV(texto, 9)`.
- El callback de progreso de `WRequestToStream` no se puede pasar desde
  `DECLARE` (se envía 0). Además, el parámetro `wSaveFilePath` de esa función
  es `wchar_t*` (UTF-16): desde `DECLARE` no se puede pasar una cadena ancha,
  por eso `wqStream` envía `NULL` y devuelve la respuesta como texto. Para
  bajar **binario** a disco usar `wqBajar` (`WDownloadToFile`) o
  `wqRequestToFile`, que reciben rutas ANSI.
- Los `DECLARE` usan los nombres planos de `request.def`: si alguna vez la DLL
  exportara nombres decorados, habría que usar `AS "_WConnect@16"`.

## Problemas frecuentes

| Síntoma | Causa |
|---|---|
| `System.BadImageFormatException` al cargar la DLL | el proceso no es x86 |
| `System.EntryPointNotFoundException` | la DLL exporta nombres decorados/otra convención; revisar `dumpbin /exports` |
| Crash o resultados erráticos al llamar desde FoxPro | la DLL está en `__cdecl`; recompilar con `CORE_CALL` |
| Respuestas truncadas o corruptas en FoxPro | respuesta binaria leída con `wqPtrToStr`; usar `wqBajar` |
| Error LNK2019 (`RegOpenKeyExA`, `SHGetKnownFolderPath`, `CoTaskMemFree`) al compilar | faltan libs en el link (`advapi32`, `shell32`, `ole32`); ver **"Dependencias del binario"** en el `README.md` del proyecto, donde está el detalle de cada símbolo |
| Error C2373 en `WConnect`, `FnProgressCallback`… | falta `CORE_CALL` en las **definiciones** de los `.c` o en el typedef duplicado |
| Error C2059 al usar `CORE_EXPORT` como prefijo | usar `CORE_API <tipo> CORE_CALL <nombre>` |
| Basura en la última línea del log | era el `snprintf` auto-referencial de `DllMain`; ya corregido |

---

# Ejemplos en inglés

*English version below.*

## Requirements (brief)

- 32-bit `libwreq.dll` with `__stdcall` exports and undecorated names. The
  repository is already set up that way (`CORE_API <type> CORE_CALL <name>` in
  headers **and** definitions, plus the 19 plain names in `core/request.def`),
  so `cmp_dll.bat` is enough. `request_stdcall.def` in this folder is a
  reference copy of that file.
- .NET 8 SDK for the C# sample (`dotnet run -c Release`), Visual FoxPro 9 for
  the FoxPro sample (`DO libwreq_ejemplos`).
- Internet access (the samples call jsonplaceholder.typicode.com and
  httpbin.org).

The C# sample uses UTF-8 strings, frees the DLL-allocated response buffers with
`FreeBufferC`, and closes request handles with `WCloseRequest`. It has been run
against a DLL built with these sources: **43/43 checks green**. The FoxPro
sample reads `char**` outputs via `lstrlenA` + `RtlMoveMemory` and converts
input strings with `STRCONV(text, 9)`; use `wqBajar` for binary downloads
(`WRequestToStream`'s `wSaveFilePath` is a `wchar_t*` and cannot be passed as a
string from `DECLARE`).