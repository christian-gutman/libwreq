# libwreq usage examples

Ready-to-run samples of the C library `libwreq.dll` (a WinHTTP wrapper) from
**.NET (C#)** and **FoxPro (Visual FoxPro 9)**.

- English: this file. Español: [README.md](README.md)

## Contents

```
examples/
├── csharp/                     .NET (C#) samples
│   ├── EjemplosLibwreq.csproj  Console project (net8.0, x86)
│   ├── Libwreq.cs              Full P/Invoke layer (core_request/core_rest/core_req_file)
│   └── Program.cs              12 example groups, each with [OK]/[MAL] checks
├── foxpro/                     FoxPro samples
│   ├── libwreq_foxpro.prg      Interop layer: DECLARE statements + wq* functions
│   ├── libwreq_ejemplos.prg    Demo program (DO libwreq_ejemplos)
│   └── request_stdcall.def     Reference copy of request.def (already applied in core/)
└── README.md / README.en.md    This document
```

## Requirements

| | .NET | FoxPro |
|---|---|---|
| Runtime | .NET 8 SDK (or newer) | Visual FoxPro 9 (32-bit) |
| DLL | `libwreq.dll` built **Win32 (x86)** with `__stdcall` exports and undecorated names | same |
| Network | Outbound Internet (uses jsonplaceholder.typicode.com and httpbin.org) | same |

> **Important — architecture:** the DLL is **32-bit**. The C# project must build
> with `PlatformTarget = x86` (already set in the `.csproj`). A 64-bit process
> cannot load it.

## Building the DLL: `__stdcall` with undecorated names

The repository is **already configured** that way (`CORE_API <type> CORE_CALL
<name>` in headers and definitions, plus the 19 plain names in
`core/request.def`), so `cmp_dll.bat` is enough. These are the rules to respect
if that area is touched:

```c
/* core_request.h */          CORE_API BOOL CORE_CALL WConnect(...);
/* core_request.c */          BOOL   CORE_CALL WConnect(...) { ... }
```

Facts verified by building the library:

- Do **not** use `CORE_EXPORT` as a prefix: it expands to
  `__declspec(dllexport) __stdcall BOOL WConnect(...)` and MSVC reports
  **error C2059**. The valid order is `CORE_API <type> CORE_CALL <name>`.
- `CORE_CALL` must be present **in the headers and in the `.c` definitions**
  (missing in the definitions gives **C2373**).
- The callback typedef (`FnProgressCallback`) is **duplicated**, in
  `core_req_file.h` and in `core_req_file.c`. Change **both** if you change its
  convention.
- `.def` entries must match the exported names exactly, with no `_` and no
  `@n`: an empty `EXPORTS` section would produce decorated names
  (`_WConnect@16`).
- Verified build result: the 19 `W*` functions exported **undecorated**, plus
  `FreeBufferC` (from `libio`), which is what the samples use to free the
  memory the DLL returns.

## C# samples

```bat
cd src\request\examples\csharp
dotnet run -c Release
```

The project automatically copies `libwreq.dll` from `bin/x32-AMD64/Release/`
when present (see the `ItemGroup` in the `.csproj`); if you built the DLL
elsewhere, copy it next to the executable by hand.

`Program.cs` coverage:

1. `WParseUrl` — parse a URL (host, port, https) and free its memory
2. `WConnect` + `WRestGet` — HTTPS GET with headers
3. `WRestPost` — create a resource with a JSON body
4. `WRestPut` / `WRestPatch` / `WRestDelete`
5. `WRestOptions`
6. `WRestFormPost` — `x-www-form-urlencoded`
7. `WRestMultipartPost` — upload a file
8. `WDownloadToFile` — download straight to disk
9. `WRequestToFile` — upload a file and save the response
10. `WRequestToStream` — download with a progress callback
11. `WRequest` + `WCloseRequest` — full control of the request
12. **Persistent connection** — 9 requests to the same site with a single
    `WConnect`/`WDisconnect`

Status: run against a DLL built with these sources → **43/43 checks green**.

Conventions used by the samples:

- Input strings are **UTF-8** (`LPUTF8Str`); responses are read with
  `Marshal.PtrToStringUTF8`.
- Buffers returned by the DLL (responses, `WParseUrl`) are released with
  `FreeBufferC` (helper `Libwreq.Free`).
- The progress callback is `__stdcall` because the C typedef is declared with
  `CORE_CALL`; if that typedef stays `__cdecl`, change the delegate's
  `UnmanagedFunctionPointer` to `CallingConvention.Cdecl`.
- `WRequest` leaves the request handle open: close it with `WCloseRequest`
  (the `WRest*` helpers close it internally).

## Persistent connection (the library's strength)

A single `WConnect` opens a **WinHTTP session** that is reused by every
following request: it does not reconnect per request. Example 12 in `Program.cs`
(and section 12 of `libwreq_ejemplos.prg`) issues 9 requests to the same site
over one connection and closes it at the end:

- with the `WRest*` helpers each request opens and closes its own request
  handle while sharing the same connection (nothing special to do);
- with the low-level `WRequest` the request handle stays open: close it with
  `WCloseRequest`;
- the DLL keeps the session alive with an `OPTIONS` heartbeat every 180 seconds
  and reconnects automatically if the socket drops. So connect once and only
  disconnect when you are done, not per request.

## FoxPro samples

```bat
cd src\request\examples\foxpro
DO libwreq_ejemplos
```

`libwreq_foxpro.prg` is a procedure library (load it with
`SET PROCEDURE TO libwreq_foxpro ADDITIVE`). It exposes:

| Function | C equivalent | Notes |
|---|---|---|
| `wqConectar(agent, host, port, proxy)` | `WConnect` | stores the global handle |
| `wqDesconectar()` | `WDisconnect` | |
| `wqGetJson(path, headers)` | `WRestGet` | |
| `wqPostJson(path, body, headers)` | `WRestPost` | |
| `wqPutJson` / `wqPatchJson` | `WRestPut` / `WRestPatch` | |
| `wqDeleteJson(path, headers)` | `WRestDelete` | |
| `wqOptionsJson(path, headers, params)` | `WRestOptions` | |
| `wqFormPost(path, token, form)` | `WRestFormPost` | |
| `wqMultipart(path, boundary, file, headers)` | `WRestMultipartPost` | |
| `wqBajar(verb, path, file)` | `WDownloadToFile` | ANSI path |
| `wqRequestToFile(verb, path, ct, input, output, boundary)` | `WRequestToFile` | ANSI paths |
| `wqStream(verb, path, postdata)` | `WRequestToStream` | returns text; no callback |
| `wqRequest(verb, path, headers, ct, boundary, body, file)` | `WRequest` | |
| `wqCerrarRequest()` | `WCloseRequest` | |
| `wqPtrToStr(pointer)` / `wqLiberar(pointer)` | — | `char*` → VFP string / `FreeBufferC` |

Per-call state is exposed through the public variables `gnWqOk`, `gnWqStatus`
(HTTP status code) and `gnWqError`.

FoxPro sample notes:

- `char**` outputs are received as `INTEGER @` and read with `lstrlenA` +
  `RtlMoveMemory` (`wqPtrToStr`). **Text responses only**: the read stops at
  the first NUL byte; for binary data use `wqBajar` or `wqRequestToFile`.
- Input strings are passed as **UTF-8** using `STRCONV(text, 9)`.
- `WRequestToStream`'s progress callback cannot be passed from `DECLARE`
  (0 is sent). Its `wSaveFilePath` parameter is also a `wchar_t*` (UTF-16),
  which cannot be passed as a string from `DECLARE`, so `wqStream` sends `NULL`
  and returns the response as text. To download **binary** data to disk use
  `wqBajar` (`WDownloadToFile`) or `wqRequestToFile`, which take ANSI paths.
- The `DECLARE` statements use the undecorated names from `request.def`: if the
  DLL ever exports decorated names, use `AS "_WConnect@16"` instead.

## Troubleshooting

| Symptom | Cause |
|---|---|
| `System.BadImageFormatException` loading the DLL | the process is not x86 |
| `System.EntryPointNotFoundException` | decorated export names / wrong convention; check with `dumpbin /exports` |
| Crash or erratic results when called from FoxPro | the DLL is `__cdecl`; rebuild with `CORE_CALL` |
| Truncated or corrupted FoxPro responses | binary response read with `wqPtrToStr`; use `wqBajar` |
| LNK2019 (`RegOpenKeyExA`, `SHGetKnownFolderPath`, `CoTaskMemFree`) when building | missing link libraries (`advapi32`, `shell32`, `ole32`); see **"Binary dependencies"** in the project `README.md` for the detail of every symbol |
| C2373 on `WConnect`, `FnProgressCallback`… | missing `CORE_CALL` in the `.c` **definitions** or in the duplicated typedef |
| C2059 when using `CORE_EXPORT` as a prefix | use `CORE_API <type> CORE_CALL <name>` |
| Garbage in the last line of the log | it was the self-referential `snprintf` in `DllMain`; already fixed |

---

# Resumen en español

*Versión en español al inicio de este archivo.*

- DLL de 32 bits con exports `__stdcall` y nombres planos: el repo ya está
  configurado así (`CORE_API <tipo> CORE_CALL <nombre>` en cabeceras **y**
  definiciones, y los 19 nombres planos en `core/request.def`), así que con
  `cmp_dll.bat` alcanza. `request_stdcall.def` es una copia de referencia.
- .NET 8 SDK para C# (`dotnet run -c Release`), Visual FoxPro 9 para FoxPro
  (`DO libwreq_ejemplos`).
- El ejemplo C# usa UTF-8, libera los buffers con `FreeBufferC` y cierra los
  handles de request: ejecutado contra la DLL compilada con estos fuentes →
  **43/43 verificaciones en verde**.
- FoxPro lee los `char**` con `lstrlenA` + `RtlMoveMemory`; para binario usar
  `wqBajar` (`WDownloadToFile`), porque el `wSaveFilePath` de `WRequestToStream`
  es `wchar_t*` y no se puede pasar como cadena desde `DECLARE`.