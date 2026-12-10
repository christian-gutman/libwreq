// ---------------------------------------------------------------------------
//  Libwreq.cs - Capa de interoperabilidad .NET (C#) para libwreq.dll
//  Libreria C (WinHTTP) - Christian Gutman / EasyFast
//
//  Declara la API completa (19 funciones + FreeBufferC). Convencion de llamada:
//  __stdcall con nombres planos (CORE_CALL en codigo C + request.def).
//  Si alguna vez se usa una DLL __cdecl, cambiar aqui CallingConvention.StdCall
//  por CallingConvention.Cdecl (una sola palabra).
//
//  Codificacion: las cadenas se pasan como UTF-8 (LPUTF8Str) y las respuestas
//  se leen como UTF-8. Host y agente tambien aceptan ANSI (auto-deteccion).
// ---------------------------------------------------------------------------
using System.Runtime.InteropServices;
using System.Text;

namespace Ejemplos.Libwreq;

/// <summary>API C de libwreq.dll (declaraciones P/Invoke).</summary>
internal static class Libwreq
{
    private const string Lib = "libwreq.dll";

    // ---- Tipos --------------------------------------------------------------

    /// <summary>Estructura WUrl devuelta por WParseUrl (retorno por valor).</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct WUrl
    {
        public IntPtr Host;      // char*  (memoria de la DLL: liberar con Free)
        public IntPtr Path;      // char*  (memoria de la DLL: liberar con Free)
        public ushort Port;      // INTERNET_PORT
        public int IsSecure;     // BOOL
        public int IsValid;      // BOOL
    }

    /// <summary>
    /// Callback de progreso: (nTarea, nProgreso, nTotal, pParam).
    /// Debe coincidir con la convencion del typedef de C:
    /// si esta declarado con CORE_CALL (__stdcall) usar StdCall; si quedo sin
    /// CORE_CALL (__cdecl) usar Cdecl.
    /// </summary>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    internal delegate void ProgressDelegate(int nTarea, ulong nProgreso, ulong nTotal, IntPtr pParam);

    // ---- Bajo nivel: core_request -------------------------------------------

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    internal static extern WUrl WParseUrl([MarshalAs(UnmanagedType.LPUTF8Str)] string szUrl);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    internal static extern IntPtr WConnect(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string wAgent,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string wHost,
        ushort port,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string wProxyUrl);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WDisconnect(ref IntPtr phHandle);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WCloseRequest(ref IntPtr pHandleRequest);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRequest(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string wVerb,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string wPath,
        int tlsVersion,
        [MarshalAs(UnmanagedType.Bool)] bool isSecure,
        [MarshalAs(UnmanagedType.Bool)] bool bIgnoreSslErrors,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? wClientCertSubject,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? headers,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? contentType,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? boundary,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? textBody,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? filePath,
        out IntPtr ppOutResponseBuffer,
        out IntPtr phOutRequest,
        out uint pStatusCode);

    // ---- REST: core_rest ----------------------------------------------------

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestRequest(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szVerb,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szContentType,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szBoundary,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szTextBody,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szFilePath,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestGet(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestPost(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szTextBody,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestPut(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szTextBody,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestPatch(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szTextBody,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestDelete(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestOptions(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szParams,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestFormPost(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szToken,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szTextBody,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestFormPut(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szToken,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szTextBody,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestFormPatch(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szToken,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szTextBody,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRestMultipartPost(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szBoundary,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szFilePath,
        out IntPtr ppOutResponseBuffer,
        out uint pStatusCode);

    // ---- Archivos / stream: core_req_file ------------------------------------

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WDownloadToFile(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szVerb,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        int tlsVersion,
        [MarshalAs(UnmanagedType.Bool)] bool isSecure,
        [MarshalAs(UnmanagedType.Bool)] bool bIgnoreSslErrors,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szClientCertSubject,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szContentType,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szSaveFilePath,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRequestToFile(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szVerb,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        int tlsVersion,
        [MarshalAs(UnmanagedType.Bool)] bool isSecure,
        [MarshalAs(UnmanagedType.Bool)] bool bIgnoreSslErrors,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szClientCertSubject,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szContentType,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szBoundary,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szInputFilePath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szOutputFilePath,
        out uint pStatusCode);

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WRequestToStream(
        IntPtr hConnect,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szVerb,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string szPath,
        int tlsVersion,
        [MarshalAs(UnmanagedType.Bool)] bool isSecure,
        [MarshalAs(UnmanagedType.Bool)] bool bIgnoreSslErrors,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szClientCertSubject,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szHeaders,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szContentType,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string? szPostData,
        uint dwPostDataLen,
        [MarshalAs(UnmanagedType.LPWStr)] string? wSaveFilePath,
        out IntPtr ppOutErrorBuffer,
        out uint pdwOutErrorLen,
        out uint pStatusCode,
        ProgressDelegate? fnCallback,
        IntPtr pParamUser);

    // ---- Memoria: los buffers que devuelve la DLL se liberan con FreeBufferC --

    [DllImport(Lib, CallingConvention = CallingConvention.StdCall)]
    internal static extern void FreeBufferC(IntPtr buffer);

    // ---- Helpers -------------------------------------------------------------

    /// <summary>Convierte un char* UTF-8 (terminado en NUL) devuelto por la DLL.</summary>
    internal static string Utf8(IntPtr p) =>
        p == IntPtr.Zero ? string.Empty : (Marshal.PtrToStringUTF8(p) ?? string.Empty);

    /// <summary>Libera memoria reservada por la DLL (WParseUrl, respuestas, etc.).</summary>
    internal static void Free(IntPtr p)
    {
        if (p != IntPtr.Zero) FreeBufferC(p);
    }
}