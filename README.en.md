# libwreq

**C library for HTTP/HTTPS requests on Windows** — a thin wrapper over WinHTTP,
exported as `libwreq.dll`, designed to be consumed from **.NET (C#)**,
**FoxPro (Visual FoxPro)** or any language that can call a Windows DLL.

- English: this file. Español: [README.md](README.md)
- Usage samples: [`src/request/examples/`](src/request/examples/README.en.md)

## Features

- **Real persistent connection**: a single `WConnect` opens a WinHTTP session
  reused by every following request (it does not reconnect per request).
- **Keep-alive and auto-reconnect**: a heartbeat thread sends `OPTIONS` every
  180 s and, if the socket drops, reconnects without the caller noticing
  (WinHTTP status callback).
- **Automatic cleanup**: connection handles are registered and closed by the
  DLL itself on detach (`DLL_PROCESS_DETACH`); when the process is terminating
  (`ExitProcess`), the purge is deliberately skipped (the OS reclaims
  everything and there is no CRT/WinHTTP work under the loader lock).
- **High-level REST API**: `WRestGet/Post/Put/Patch/Delete/Options`,
  `WRestForm*` (urlencoded) and `WRestMultipartPost` (file upload).
- **Downloads**: `WDownloadToFile` and `WRequestToFile` (upload a file and
  save the response) plus `WRequestToStream` with a **progress callback**.
- **Low level**: `WRequest` with full control (verb, path, headers,
  content-type, boundary, client certificate, TLS) plus `WCloseRequest`.
- **Configurable TLS** (1.0/1.1/1.2/1.3), an option to ignore certificate
  errors and **client certificate** by subject.
- **Proxy** support, event logging to `libwreq.log` next to the DLL.

## Project layout

```
libwreq/
├── src/request/
│   ├── CMakeLists.txt            Build (CMake, MSVC)
│   ├── readme.md                 Build commands
│   ├── core/
│   │   ├── core_request.h/.c     Connection, WRequest, WParseUrl, WCloseRequest, DllMain
│   │   ├── core_rest.h/.c        REST helpers (GET/POST/PUT/PATCH/DELETE/…)
│   │   ├── core_req_file.h/.c    Download/stream to file + progress callback
│   │   ├── request.def           DLL exports (19 functions, undecorated)
│   │   └── request.rc            Version info
│   └── examples/                 .NET and FoxPro samples (see their README)
├── bin/x32-AMD64/Release/        Built libwreq.dll (32-bit)
└── README.md / README.en.md      This document
```

## Requirements

- Windows (the library is built on WinHTTP; it does not build elsewhere).
- MSVC (Visual Studio 2022/2026 with the C/C++ toolset)
- CMake ≥ 3.15
- GitHub access for the first build (dependencies are pulled with
  `FetchContent`): `core-c-sdk`, `libstring`, `libio`, `libcrypto` (tag
  `v2.6.0.0`).

## Building

```bat
rmdir /s /q build
cmake -S src/request -B build -A Win32
cmake --build build --config Release
```

(or run `cmp_dll.bat`, which does the same and deletes `build` afterwards).

Output: `bin/x32-AMD64/Release/libwreq.dll` (32-bit, plus `.exp` and `.lib`).
The build also copies the contents of `src/request/examples/` next to the DLL.

## Binary dependencies

Verified with `dumpbin /imports` on the built DLL. None of this is *exported*:
these are **imports**, and each one comes from a specific place in the code.

| DLL | Functions | Origin in the code | Needed? |
|---|---|---|---|
| `WINHTTP` (14) | `WinHttpOpen`, `WinHttpConnect`, `WinHttpOpenRequest`, `WinHttpSendRequest`, `WinHttpReadData`, … | the whole `W*` API | **Yes** — the core |
| `CRYPT32` (4) | `CertOpenSystemStoreW`, `CertFindCertificateInStore`, `CertFreeCertificateContext`, `CertCloseStore` | `WConfigureSslSecurity`: client certificate by *subject* | Yes at link time; **executed** only if you pass `wClientCertSubject` |
| `ADVAPI32` (3) | `RegOpenKeyExA`, `RegQueryValueExA`, `RegCloseKey` | `GetMimeTypeFromExtension`: reads `HKCR\.ext → Content Type` | Yes at link time; **executed** only on multipart upload |
| `bcrypt` (13) | `BCryptEncrypt`, `BCryptCreateHash`, `BCryptGenRandom`, … | **`libcrypto`** (`core_crypto.c`: SHA/HMAC/AES) | Not used by the `W*` API, but the file is compiled into the DLL |
| `SHELL32` (1) | `SHGetKnownFolderPath` | `GetPathInAppData` from **`libio`** | Not called by `libwreq`; pulled in because `core_io.c` is compiled in |
| `ole32` (1) | `CoTaskMemFree` | companion of `SHGetKnownFolderPath` | No, same reason |
| `ncrypt` | — | — | **No**: not imported; can be dropped from `target_link_libraries` |
| `shlwapi` | — | — | **No**: resolved by the `#pragma comment(lib, "Shlwapi.lib")` in `core_io.h` if ever needed |

Practical conclusion: `winhttp` is mandatory. `crypt32` and `advapi32` are needed
at link time because those functions are compiled into the binary (even though
they only run with a client certificate or on multipart upload). `bcrypt`,
`shell32` and `ole32` come from the SDK code compiled into the DLL
(`libcrypto`, `libio`), not from the `W*` API. `ncrypt` and `shlwapi` are not
used. All of them are standard Windows DLLs, so the deployment cost is zero; if
a build ever reports `LNK2019` for `RegOpenKeyExA`, `SHGetKnownFolderPath` or
`CoTaskMemFree`, add them to the link.

## Public API

Headers live in `src/request/core/`. Every function returns `BOOL`
(`TRUE`/`FALSE`) except `WConnect` (handle) and `WParseUrl` (struct). All 19
functions are listed in `request.def`, with undecorated names.

| Function | Module | Purpose |
|---|---|---|
| `WConnect(agent, host, port, proxy)` | core_request | Opens the session/connection (keep the handle) |
| `WDisconnect(&hConnect)` | core_request | Closes connection and session |
| `WParseUrl(url)` | core_request | Host, path, port and scheme of a URL |
| `WRequest(...)` | core_request | Low-level request (16 parameters) |
| `WCloseRequest(&hRequest)` | core_request | Closes the handle left by `WRequest` |
| `WRestGet(h, path, headers)` | core_rest | JSON GET |
| `WRestPost(h, path, headers, body)` | core_rest | JSON POST |
| `WRestPut` / `WRestPatch` / `WRestDelete` | core_rest | PUT / PATCH / DELETE |
| `WRestOptions(h, path, headers, params)` | core_rest | OPTIONS |
| `WRestFormPost/Put/Patch(h, path, token, body)` | core_rest | `x-www-form-urlencoded` (+ Bearer) |
| `WRestMultipartPost(h, path, headers, boundary, file)` | core_rest | Multipart upload |
| `WDownloadToFile(...)` | core_req_file | Download straight to disk |
| `WRequestToFile(...)` | core_req_file | Upload a file and save the response |
| `WRequestToStream(...)` | core_req_file | Streaming with a progress callback |
| `FreeBufferC(ptr)` *(from libio)* | — | Frees memory returned by the DLL |

The `WRest*` helpers force HTTPS with TLS 1.2/1.3 and close the request
internally. For plain HTTP or fine-grained control, use `WRequest` with
`isSecure = FALSE`.

## Interop notes (important)

Verified by building and running the library:

- **Calling convention: `__stdcall` with undecorated names.** The build applies
  `/Gz` (stdcall by default) in the compiler options and `CORE_BUILD_DLL` so
  that `CORE_API` means `__declspec(dllexport)`; `request.def` exports the 19
  names without decoration. That way FoxPro (`DECLARE`) and .NET (`DllImport`)
  find them as-is, with no aliases or decoration.

  Verified pitfalls (in case this area is touched):
  - Do **not** use `CORE_EXPORT` as a prefix (`CORE_EXPORT BOOL WConnect(...)`):
    it expands to `__declspec(dllexport) __stdcall BOOL ...` and MSVC reports
    **error C2059**. If written by hand, the valid order is
    `CORE_API BOOL CORE_CALL WConnect(...)`.
  - If `CORE_CALL` is declared by hand it must be present **in the headers and
    in the `.c` definitions** (otherwise **C2373**). With `/Gz` no declaration
    needs to be touched.
  - The `FnProgressCallback` typedef is **duplicated** (`core_req_file.h` and
    `core_req_file.c`): with `/Gz` it is already `__stdcall` in both.
  - With an empty `EXPORTS` section in `request.def` the names would be
    **decorated** (`_WConnect@16`); with the current list they are undecorated.
  - With `/Gz`, whatever is **not** in the `.def` is exported decorated
    (`_StrLeft@8`, `_FreeBufferC@4`, …): that is why `FreeBufferC` is in the
    list — it is the function the samples use to free the memory returned by
    the DLL.
- **Architecture**: the DLL is 32-bit; the loading process must be x86.
- **Encoding**: verb/path/headers/body are interpreted as **UTF-8**;
  host/agent are auto-detected (ANSI or UTF-8 are both accepted). Responses are
  returned in UTF-8.
- **Memory**: buffers returned by the DLL (responses, `WParseUrl`) are released
  with `FreeBufferC(...)`.
- **Log**: events are appended to `libwreq.log` next to the DLL
  (`GetPathInLibraryFolder` + `WriteTextLogWithDate`). The file is **UTF-16LE**,
  so tools must open it as UTF-16 (Notepad does it automatically).

## Recent fixes (DllMain)

- The cleanup summary used `snprintf(buff, …, "%s%d", buff, n)` with an
  uninitialized `buff` → garbage in the log. It now builds the text from the
  literal format.
- The purge is skipped when `lpvReserved != NULL` (process termination): no
  WinHTTP/CRT/file calls under the loader lock.
- `SetLastError(ERROR_SUCCESS)` before logging the purge: the log no longer
  shows unrelated 126/183 errors after `GetLastError`.
- Removed `WGlobalCleanup()` (dead code duplicating the logic).

Verified with a native host (`LoadLibrary` → `WConnect` → `FreeLibrary`): the
log records the full purge and `[AUTO-CLEAN SUCCESS] - Clean Ram & Handle - 1`,
closing connection and session.

## Quick usage

C#:

```csharp
var h = Libwreq.WConnect("my-app/1.0", "api.example.com", 443, null);
Libwreq.WRestGet(h, "/resource", "Accept: application/json\r\n", out var resp, out var status);
string json = Libwreq.Utf8(resp);
Libwreq.Free(resp);
Libwreq.WDisconnect(ref h);
```

FoxPro:

```foxpro
SET PROCEDURE TO libwreq_foxpro ADDITIVE
lnH = wqConectar("my-app/1.0", "api.example.com", 443, "")
lcJson = wqGetJson("/resource", "Accept: application/json" + CRLF)
? gnWqStatus, lcJson
= wqDesconectar()
```

Complete runnable samples: [`src/request/examples/README.en.md`](src/request/examples/README.en.md).

## Author and license

© 2026 Christian Gutman — EasyFast. All rights reserved.
Internal use: this library and its samples are part of the EasyFast C
ecosystem (`core-c-sdk`, `libstring`, `libio`, `libcrypto`, `libwreq`).