# libwreq

**Librería C de peticiones HTTP/HTTPS para Windows** — envoltura delgada sobre
WinHTTP, exportada como `libwreq.dll`, pensada para consumirse desde
**.NET (C#)**, **FoxPro (Visual FoxPro)** o cualquier lenguaje que pueda llamar
a una DLL de Windows.

- English: [README.en.md](README.en.md)
- Ejemplos de uso: [`src/request/examples/`](src/request/examples/README.md)

## Características

- **Conexión persistente real**: un `WConnect` abre una sesión de WinHTTP que se
  reutiliza en todos los pedidos siguientes (no reconecta por request).
- **Keep-alive y reconexión automática**: hilo de heartbeat que envía `OPTIONS`
  cada 180 s y, si el socket se cae, vuelve a conectar sin intervención del
  llamador (callback de estado de WinHTTP).
- **Limpieza automática**: los handles de conexión quedan registrados y se
  cierran solos al descargarse la DLL (`DLL_PROCESS_DETACH`); si el proceso
  está terminando (`ExitProcess`), la purga se omite a propósito (el SO reclama
  todo y no se toca el CRT desde el loader lock).
- **API REST de alto nivel**: `WRestGet/Post/Put/Patch/Delete/Options`,
  `WRestForm*` (urlencoded) y `WRestMultipartPost` (subida de archivos).
- **Descargas**: `WDownloadToFile` y `WRequestToFile` (sube un archivo y guarda
  la respuesta) y `WRequestToStream` con **callback de progreso**.
- **Bajo nivel**: `WRequest` con control total (verbo, path, headers,
  content-type, boundary, certificado de cliente, TLS) más `WCloseRequest`.
- **TLS configurable** (1.0/1.1/1.2/1.3), opción de ignorar errores de
  certificado y **certificado de cliente** por subject.
- **Proxy** configurable, registro de eventos en `libwreq.log` junto a la DLL.

## Estructura del proyecto

```
libwreq/
├── src/request/
│   ├── CMakeLists.txt            Build (CMake, MSVC)
│   ├── readme.md                 Comandos de compilación
│   ├── core/
│   │   ├── core_request.h/.c     Conexión, WRequest, WParseUrl, WCloseRequest, DllMain
│   │   ├── core_rest.h/.c        Helpers REST (GET/POST/PUT/PATCH/DELETE/…)
│   │   ├── core_req_file.h/.c    Descarga/stream a archivo + callback progreso
│   │   ├── request.def           Exports de la DLL (19 funciones, nombres planos)
│   │   └── request.rc            Información de versión
│   └── examples/                 Ejemplos .NET y FoxPro (ver su README)
├── bin/x32-AMD64/Release/        libwreq.dll compilada (32 bits)
└── README.md / README.en.md      Este documento
```

## Requisitos

- Windows (la librería usa WinHTTP; no compila en otras plataformas).
- MSVC (Visual Studio 2022/2026 con las herramientas C/C++)
- CMake ≥ 3.15
- Acceso a GitHub para la primera compilación (las dependencias se bajan con
  `FetchContent`): `core-c-sdk`, `libstring`, `libio`, `libcrypto` (tag
  `v2.6.0.0`).

## Compilación

```bat
rmdir /s /q build
cmake -S src/request -B build -A Win32
cmake --build build --config Release
```

(o ejecutar `cmp_dll.bat`, que hace lo mismo y borra el `build` al terminar).

Salida: `bin/x32-AMD64/Release/libwreq.dll` (32 bits, con `.exp` y `.lib`).
El build además copia el contenido de `src/request/examples/` junto a la DLL.

## Dependencias del binario

Verificado con `dumpbin /imports` sobre la DLL compilada. Nada de esto se
*exporta*: son **importaciones**, y cada una viene de un punto concreto del
código.

| DLL | Funciones | Origen en el código | ¿Necesaria? |
|---|---|---|---|
| `WINHTTP` (14) | `WinHttpOpen`, `WinHttpConnect`, `WinHttpOpenRequest`, `WinHttpSendRequest`, `WinHttpReadData`, … | toda la API `W*` | **Sí** — es el núcleo |
| `CRYPT32` (4) | `CertOpenSystemStoreW`, `CertFindCertificateInStore`, `CertFreeCertificateContext`, `CertCloseStore` | `WConfigureSslSecurity`: certificado de cliente por *subject* | Sí al linkear; se **ejecuta** solo si pasás `wClientCertSubject` |
| `ADVAPI32` (3) | `RegOpenKeyExA`, `RegQueryValueExA`, `RegCloseKey` | `GetMimeTypeFromExtension`: lee `HKCR\.ext → Content Type` | Sí al linkear; se **ejecuta** solo en la subida multipart |
| `bcrypt` (13) | `BCryptEncrypt`, `BCryptCreateHash`, `BCryptGenRandom`, … | **`libcrypto`** (`core_crypto.c`: SHA/HMAC/AES) | La API `W*` no lo usa, pero el archivo se compila dentro de la DLL |
| `SHELL32` (1) | `SHGetKnownFolderPath` | `GetPathInAppData` de **`libio`** | No la llama `libwreq`; entra porque `core_io.c` se compila dentro |
| `ole32` (1) | `CoTaskMemFree` | compañero de `SHGetKnownFolderPath` | No, misma razón |
| `ncrypt` | — | — | **No**: no queda importado, se puede quitar del `target_link_libraries` |
| `shlwapi` | — | — | **No**: lo resuelve el `#pragma comment(lib, "Shlwapi.lib")` de `core_io.h` si hiciera falta |

Conclusión práctica: `winhttp` es obligatoria. `crypt32` y `advapi32` hacen falta
al linkear porque esas funciones están compiladas en el binario (aunque solo se
ejecuten con certificado de cliente o en la subida multipart). `bcrypt`,
`shell32` y `ole32` entran por el código de los SDK que se compila dentro de la
DLL (`libcrypto`, `libio`), no por la API `W*`. `ncrypt` y `shlwapi` no se usan.
Todas son DLL estándar de Windows, así que el costo de deployment es cero: si en
algún build aparecen `LNK2019` de `RegOpenKeyExA`, `SHGetKnownFolderPath` o
`CoTaskMemFree`, hay que agregarlas al link.

## API público

Cabeceras en `src/request/core/`. Todas devuelven `BOOL` (`TRUE`/`FALSE`)
salvo `WConnect` (handle) y `WParseUrl` (estructura). Las 19 funciones están
listadas en `request.def`, con nombres planos.

| Función | Grupo | Para qué |
|---|---|---|
| `WConnect(agente, host, puerto, proxy)` | core_request | Abre la sesión/conexión (guardar el handle) |
| `WDisconnect(&hConnect)` | core_request | Cierra conexión y sesión |
| `WParseUrl(url)` | core_request | Host, path, puerto y esquema de una URL |
| `WRequest(...)` | core_request | Petición de bajo nivel (16 parámetros) |
| `WCloseRequest(&hRequest)` | core_request | Cierra el handle que deja `WRequest` |
| `WRestGet(h, path, headers)` | core_rest | GET JSON |
| `WRestPost(h, path, headers, body)` | core_rest | POST JSON |
| `WRestPut` / `WRestPatch` / `WRestDelete` | core_rest | PUT / PATCH / DELETE |
| `WRestOptions(h, path, headers, params)` | core_rest | OPTIONS |
| `WRestFormPost/Put/Patch(h, path, token, body)` | core_rest | `x-www-form-urlencoded` (+ Bearer) |
| `WRestMultipartPost(h, path, headers, boundary, archivo)` | core_rest | Subida multipart |
| `WDownloadToFile(...)` | core_req_file | Descarga directo a disco |
| `WRequestToFile(...)` | core_req_file | Sube archivo + guarda la respuesta |
| `WRequestToStream(...)` | core_req_file | Stream con callback de progreso |
| `FreeBufferC(ptr)` *(de libio)* | — | Libera la memoria que devuelve la DLL |

Los helpers `WRest*` fijan HTTPS con TLS 1.2/1.3 y cierran el request
internamente. Para HTTP simple o control fino, usar `WRequest` con
`isSecure = FALSE`.

## Notas de interoperabilidad (importante)

Verificado compilando y ejecutando la librería:

- **Convención de llamada: `__stdcall` con nombres planos.** El build aplica
  `/Gz` (stdcall por defecto) en las opciones del compilador y `CORE_BUILD_DLL`
  para que `CORE_API` sea `__declspec(dllexport)`; `request.def` exporta los 19
  nombres sin decorar. Así FoxPro (`DECLARE`) y .NET (`DllImport`) los
  encuentran tal cual, sin alias ni decorados.

  Trampas verificadas (por si alguien toca esta parte):
  - **No** usar `CORE_EXPORT` como prefijo (`CORE_EXPORT BOOL WConnect(...)`):
    expande a `__declspec(dllexport) __stdcall BOOL ...` y MSVC da
    **error C2059**. Si se escribe a mano, el orden válido es
    `CORE_API BOOL CORE_CALL WConnect(...)`.
  - Si se declara `CORE_CALL` a mano, debe ir **en las cabeceras y en las
    definiciones** de los `.c` (si no: **C2373**). Con `/Gz` no hace falta
    tocar ninguna declaración.
  - El typedef `FnProgressCallback` está **duplicado** (`core_req_file.h` y
    `core_req_file.c`): con `/Gz` ya queda `__stdcall` en los dos sin cambios.
  - Con la sección `EXPORTS` vacía en `request.def` saldrían nombres
    **decorados** (`_WConnect@16`); con la lista actual salen planos.
  - Con `/Gz`, lo que **no** está en el `.def` se exporta decorado (`_StrLeft@8`,
    `_FreeBufferC@4`, …): por eso `FreeBufferC` está en la lista — es la
    función que consumen los ejemplos para liberar la memoria de la DLL.
- **Arquitectura**: la DLL es de 32 bits; el proceso que la carga debe ser x86.
- **Codificación**: verb/path/headers/body se interpretan como **UTF-8**;
  host/agente se auto-detectan (aceptan ANSI o UTF-8). Las respuestas se
  devuelven en UTF-8.
- **Memoria**: los buffers que devuelve la DLL (respuestas, `WParseUrl`) se
  liberan con `FreeBufferC(...)`.
- **Log**: los eventos se anotan en `libwreq.log` junto a la DLL
  (`GetPathInLibraryFolder` + `WriteTextLogWithDate`). El archivo queda en
  **UTF-16LE**, así que para leerlo con herramientas hay que abrirlo como
  UTF-16 (Notepad lo hace solo).

## Correcciones recientes (DllMain)

- El resumen de limpieza usaba `snprintf(buff, …, "%s%d", buff, n)` con `buff`
  sin inicializar → salía basura en el log. Ahora arma el texto con el formato
  literal.
- La purga se salta cuando `lpvReserved != NULL` (terminación del proceso):
  evita llamar WinHTTP/CRT/escribir archivos dentro del loader lock.
- Se hace `SetLastError(ERROR_SUCCESS)` antes de loguear el purge: el
  `GetLastError` del log ya no muestra 126/183 sin relación.
- Se eliminó `WGlobalCleanup()` (código muerto que duplicaba la lógica).

Verificado con un host nativo (`LoadLibrary` → `WConnect` → `FreeLibrary`):
el log registra la purga completa y `[AUTO-CLEAN SUCCESS] - Clean Ram & Handle
- 1` cerrando conexión y sesión.

## Uso rápido

C#:

```csharp
var h = Libwreq.WConnect("mi-app/1.0", "api.midominio.com", 443, null);
Libwreq.WRestGet(h, "/recurso", "Accept: application/json\r\n", out var resp, out var status);
string json = Libwreq.Utf8(resp);
Libwreq.Free(resp);
Libwreq.WDisconnect(ref h);
```

FoxPro:

```foxpro
SET PROCEDURE TO libwreq_foxpro ADDITIVE
lnH = wqConectar("mi-app/1.0", "api.midominio.com", 443, "")
lcJson = wqGetJson("/recurso", "Accept: application/json" + CRLF)
? gnWqStatus, lcJson
= wqDesconectar()
```

Ejemplos completos y ejecutables: [`src/request/examples/README.md`](src/request/examples/README.md)
(español) · [`src/request/examples/README.en.md`](src/request/examples/README.en.md) (English).

## Autor y licencia

© 2026 Christian Gutman — EasyFast. Todos los derechos reservados.
Uso interno: estos ejemplos y la librería forman parte del ecosistema
C de EasyFast (`core-c-sdk`, `libstring`, `libio`, `libcrypto`, `libwreq`).