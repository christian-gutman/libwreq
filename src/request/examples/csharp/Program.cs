// ---------------------------------------------------------------------------
//  Program.cs - Ejemplos de uso de libwreq.dll desde C# (.NET)
//
//  Ejecuta todos los ejemplos contra servicios publicos de prueba:
//    * jsonplaceholder.typicode.com  -> CRUD REST
//    * httpbin.org                  -> echo, subida multipart, descarga
//  Requiere conexion a Internet. Cada ejemplo es independiente y los fallos
//  se informan sin abortar el resto.
// ---------------------------------------------------------------------------
using System.Diagnostics;
using System.Text;
using Ejemplos.Libwreq;

internal static class Program
{
    // Endpoints de prueba (cambialos por los de tu servicio)
    private const string ApiUrl = "https://jsonplaceholder.typicode.com";
    private const string EchoUrl = "https://httpbin.org";

    // Archivo temporal que se usa para los ejemplos de subida/descarga
    private static readonly string DirTrabajo =
        Path.Combine(Path.GetTempPath(), "libwreq-ejemplos");

    private static int _ok;
    private static int _mal;

    private static void Check(string nombre, bool cond)
    {
        if (cond) { _ok++; Console.WriteLine($"    [OK]   {nombre}"); }
        else { _mal++; Console.WriteLine($"    [MAL]  {nombre}"); }
    }

    private static int Main()
    {
        Directory.CreateDirectory(DirTrabajo);
        Console.OutputEncoding = Encoding.UTF8;

        Console.WriteLine("======================================================");
        Console.WriteLine(" libwreq.dll - ejemplos C# (.NET)");
        Console.WriteLine("======================================================\n");

        try
        {
            EjemploParseUrl();
            EjemploGet();
            EjemploPostJson();
            EjemploPutPatchDelete();
            EjemploOptions();
            EjemploFormPost();
            EjemploMultipart();
            EjemploDownload();
            EjemploRequestToFile();
            EjemploStream();
            EjemploBajoNivel();
            EjemploConexionPersistente();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\nError inesperado: {ex.Message}");
            _mal++;
        }

        Console.WriteLine("\n======================================================");
        Console.WriteLine($" Resumen: {_ok} OK / {_mal} con problemas");
        Console.WriteLine("======================================================");
        return _mal == 0 ? 0 : 1;
    }

    // ---------------------------------------------------------------- 1
    private static void EjemploParseUrl()
    {
        Console.WriteLine("-- 1) WParseUrl: analizar una URL --------------------");
        Libwreq.WUrl u = Libwreq.WParseUrl(ApiUrl + "/posts/1");
        Check("URL valida", u.IsValid == 1);
        Check("host = jsonplaceholder.typicode.com", Libwreq.Utf8(u.Host) == "jsonplaceholder.typicode.com");
        Check("puerto 443", u.Port == 443);
        Check("segura (https)", u.IsSecure == 1);
        Console.WriteLine($"    -> host={Libwreq.Utf8(u.Host)} path={Libwreq.Utf8(u.Path)} puerto={u.Port}");
        // Los char* que devuelve WParseUrl son memoria de la DLL: liberarlos.
        Libwreq.Free(u.Host);
        Libwreq.Free(u.Path);
    }

    // ---------------------------------------------------------------- 2
    private static IntPtr EjemploConnect()
    {
        IntPtr h = Libwreq.WConnect("libwreq-ejemplo/1.0", "jsonplaceholder.typicode.com", 443, null);
        Check("WConnect devuelve handle", h != IntPtr.Zero);
        return h;
    }

    private static void EjemploGet()
    {
        Console.WriteLine("\n-- 2) WConnect + WRestGet (HTTPS, JSON) ---------------");
        IntPtr h = EjemploConnect();
        if (h == IntPtr.Zero) return;

        string headers = "Accept: application/json\r\n";
        bool ok = Libwreq.WRestGet(h, "/posts/1", headers, out IntPtr resp, out uint status);
        Check("WRestGet", ok && status == 200);
        string cuerpo = Libwreq.Utf8(resp);
        Check("respuesta no vacia", cuerpo.Length > 20);
        Console.WriteLine($"    -> status={status} len={cuerpo.Length}");
        Console.WriteLine($"    -> {Trunc(cuerpo, 120)}");
        Libwreq.Free(resp);

        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 3
    private static void EjemploPostJson()
    {
        Console.WriteLine("\n-- 3) WRestPost: crear un recurso (JSON) --------------");
        IntPtr h = EjemploConnect();
        if (h == IntPtr.Zero) return;

        string json = "{\"title\":\"libwreq\",\"body\":\"ejemplo C#\",\"userId\":1}";
        bool ok = Libwreq.WRestPost(h, "/posts", null, json, out IntPtr resp, out uint status);
        Check("WRestPost", ok && status == 201);
        string cuerpo = Libwreq.Utf8(resp);
        Check("devuelve id", cuerpo.Contains("\"id\""));
        Console.WriteLine($"    -> status={status} {Trunc(cuerpo, 120)}");
        Libwreq.Free(resp);

        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 4
    private static void EjemploPutPatchDelete()
    {
        Console.WriteLine("\n-- 4) WRestPut / WRestPatch / WRestDelete -------------");
        IntPtr h = EjemploConnect();
        if (h == IntPtr.Zero) return;

        bool okPut = Libwreq.WRestPut(h, "/posts/1", null,
            "{\"id\":1,\"title\":\"reemplazo\"}", out IntPtr r1, out uint s1);
        Check("WRestPut", okPut && s1 == 200);
        Console.WriteLine($"    -> PUT status={s1} {Trunc(Libwreq.Utf8(r1), 100)}");
        Libwreq.Free(r1);

        bool okPatch = Libwreq.WRestPatch(h, "/posts/1", null,
            "{\"title\":\"parche\"}", out IntPtr r2, out uint s2);
        Check("WRestPatch", okPatch && s2 == 200);
        Console.WriteLine($"    -> PATCH status={s2} {Trunc(Libwreq.Utf8(r2), 100)}");
        Libwreq.Free(r2);

        bool okDel = Libwreq.WRestDelete(h, "/posts/1", null, out IntPtr r3, out uint s3);
        Check("WRestDelete", okDel && s3 == 200);
        Console.WriteLine($"    -> DELETE status={s3}");
        Libwreq.Free(r3);

        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 5
    private static void EjemploOptions()
    {
        Console.WriteLine("\n-- 5) WRestOptions ------------------------------------");
        IntPtr h = Ejw(EchoUrl);
        if (h == IntPtr.Zero) return;
        Reconnect(EchoUrl, ref h);

        bool ok = Libwreq.WRestOptions(h, "/get", null, null, out IntPtr resp, out uint status);
        Check("WRestOptions", ok && status == 200);
        Console.WriteLine($"    -> status={status} {Trunc(Libwreq.Utf8(resp), 100)}");
        Libwreq.Free(resp);
        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 6
    private static void EjemploFormPost()
    {
        Console.WriteLine("\n-- 6) WRestFormPost (application/x-www-form-urlencoded)");
        IntPtr h = Ejw(EchoUrl);
        Reconnect(EchoUrl, ref h);

        string form = "usuario=chris&clave=secreta&recordar=1";
        bool ok = Libwreq.WRestFormPost(h, "/post", null, form, out IntPtr resp, out uint status);
        Check("WRestFormPost", ok && status == 200);
        string cuerpo = Libwreq.Utf8(resp);
        Check("el echo contiene usuario=chris", cuerpo.Contains("usuario"));
        Console.WriteLine($"    -> status={status} {Trunc(cuerpo, 140)}");
        Libwreq.Free(resp);
        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 7
    private static void EjemploMultipart()
    {
        Console.WriteLine("\n-- 7) WRestMultipartPost: subir un archivo ------------");
        string archivo = Path.Combine(DirTrabajo, "adjunto.txt");
        File.WriteAllText(archivo, "Contenido de prueba desde libwreq.\r\nSegunda linea.\r\n");

        IntPtr h = Ejw(EchoUrl);
        Reconnect(EchoUrl, ref h);

        string boundary = "----libwreqEjemplo0001";
        bool ok = Libwreq.WRestMultipartPost(h, "/post", "Accept: application/json\r\n",
            boundary, archivo, out IntPtr resp, out uint status);
        Check("WRestMultipartPost", ok && status == 200);
        string cuerpo = Libwreq.Utf8(resp);
        Check("el eco del servidor trae el archivo", cuerpo.Contains("\"files\"") && cuerpo.Contains("Contenido"));
        Console.WriteLine($"    -> archivo={archivo}");
        Console.WriteLine($"    -> status={status} {Trunc(cuerpo, 140)}");
        Libwreq.Free(resp);
        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 8
    private static void EjemploDownload()
    {
        Console.WriteLine("\n-- 8) WDownloadToFile: descargar a disco --------------");
        string destino = Path.Combine(DirTrabajo, "descarga.bin");

        IntPtr h = Ejw(EchoUrl);
        Reconnect(EchoUrl, ref h);

        bool ok = Libwreq.WDownloadToFile(h, "GET", "/bytes/2048", 5, true, false, null,
            null, null, destino, out uint status);
        long bytes = File.Exists(destino) ? new FileInfo(destino).Length : -1;
        Check("WDownloadToFile", ok && bytes == 2048);
        Console.WriteLine($"    -> status={status} bytes={bytes} en {destino}");
        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 9
    private static void EjemploRequestToFile()
    {
        Console.WriteLine("\n-- 9) WRequestToFile: subir archivo + guardar respuesta");
        string entrada = Path.Combine(DirTrabajo, "entrada.txt");
        string salida = Path.Combine(DirTrabajo, "salida.json");
        File.WriteAllText(entrada, "hola httpbin");

        IntPtr h = Ejw(EchoUrl);
        Reconnect(EchoUrl, ref h);

        bool ok = Libwreq.WRequestToFile(h, "POST", "/post", 5, true, false, null,
            "Accept: application/json\r\n", "text/plain; charset=utf-8", null,
            entrada, salida, out uint status);
        Check("WRequestToFile", ok && status == 200 && File.Exists(salida));
        if (File.Exists(salida))
            Console.WriteLine($"    -> status={status} respuesta={Trunc(File.ReadAllText(salida), 120)}");
        else
            Console.WriteLine($"    -> status={status} (sin archivo de respuesta)");
        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 10
    private static void EjemploStream()
    {
        Console.WriteLine("\n-- 10) WRequestToStream: descarga con progreso ---------");
        string destino = Path.Combine(DirTrabajo, "stream.bin");

        IntPtr h = Ejw(EchoUrl);
        Reconnect(EchoUrl, ref h);

        // El callback debe mantenerse vivo durante la llamada.
        Libwreq.ProgressDelegate progreso = (tarea, actual, total, _) =>
        {
            if (total > 0) Console.WriteLine($"    progreso: {actual / 1024} KB / {total / 1024} KB");
        };
        GC.KeepAlive(progreso);

        bool ok = Libwreq.WRequestToStream(h, "GET", "/bytes/8192", 5, true, false, null,
            "Accept: */*\r\n", null, null, 0, destino,
            out IntPtr errBuf, out uint errLen, out uint status, progreso, IntPtr.Zero);
        long bytes = File.Exists(destino) ? new FileInfo(destino).Length : -1;
        Check("WRequestToStream", ok && bytes == 8192);
        Console.WriteLine($"    -> status={status} bytes={bytes}");
        if (errBuf != IntPtr.Zero) Libwreq.Free(errBuf);
        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 11
    private static void EjemploBajoNivel()
    {
        Console.WriteLine("\n-- 11) WRequest/WCloseRequest: control total ----------");
        IntPtr h = EjemploConnect();
        if (h == IntPtr.Zero) return;

        string headers = "Accept: application/json\r\nX-Cliente: libwreq-ejemplo\r\n";
        bool ok = Libwreq.WRequest(h, "GET", "/posts/1", 5, true, false, null,
            headers, "application/json", null, null, null,
            out IntPtr resp, out IntPtr hRequest, out uint status);
        Check("WRequest", ok && status == 200);
        Console.WriteLine($"    -> status={status} {Trunc(Libwreq.Utf8(resp), 120)}");
        Libwreq.Free(resp);

        // WRequest deja el handle del request abierto: hay que cerrarlo.
        Check("WCloseRequest", Libwreq.WCloseRequest(ref hRequest));

        // Con cuerpo texto se usa el mismo WRequest (p.e. POST)
        ok = Libwreq.WRequest(h, "POST", "/posts", 5, true, false, null,
            "Accept: application/json\r\n", "application/json", null,
            "{\"title\":\"bajo nivel\",\"userId\":1}", null,
            out resp, out hRequest, out status);
        Check("WRequest con cuerpo", ok && status == 201);
        Console.WriteLine($"    -> POST status={status} {Trunc(Libwreq.Utf8(resp), 120)}");
        Libwreq.Free(resp);
        Libwreq.WCloseRequest(ref hRequest);

        Libwreq.WDisconnect(ref h);
    }

    // ---------------------------------------------------------------- 12
    private static void EjemploConexionPersistente()
    {
        Console.WriteLine("\n-- 12) Conexion persistente: varios pedidos al mismo sitio -");
        Console.WriteLine("    (un solo WConnect para todos los pedidos: la conexion se reutiliza)");

        IntPtr h = EjemploConnect();
        if (h == IntPtr.Zero) return;

        var reloj = Stopwatch.StartNew();
        var pedidos = 0;

        // a) Helpers REST: cada uno abre y cierra su propio request,
        //    pero todos comparten la misma conexion (misma sesion WinHTTP).
        for (int i = 1; i <= 5; i++)
        {
            string ruta = $"/posts/{i}";
            bool ok = Libwreq.WRestGet(h, ruta, "Accept: application/json\r\n",
                                       out IntPtr resp, out uint status);
            Check($"GET {ruta}", ok && status == 200);
            Libwreq.Free(resp);
            pedidos++;
        }

        bool okPost = Libwreq.WRestPost(h, "/posts", null,
            "{\"title\":\"conexion reutilizada\",\"userId\":1}", out IntPtr rp, out uint sp);
        Check("POST sobre la misma conexion", okPost && sp == 201);
        Libwreq.Free(rp);
        pedidos++;

        // b) Baja nivel: WRequest deja el handle abierto -> se cierra a mano.
        for (int i = 1; i <= 3; i++)
        {
            bool ok = Libwreq.WRequest(h, "GET", $"/posts/{i}", 5, true, false, null,
                "Accept: application/json\r\n", "application/json", null, null, null,
                out IntPtr resp, out IntPtr hRequest, out uint status);
            bool cerrado = Libwreq.WCloseRequest(ref hRequest);
            Check($"WRequest #{i} + WCloseRequest", ok && status == 200 && cerrado);
            Libwreq.Free(resp);
            pedidos++;
        }

        reloj.Stop();
        Check("WDisconnect", Libwreq.WDisconnect(ref h));
        Console.WriteLine($"    -> {pedidos} pedidos en {reloj.ElapsedMilliseconds} ms " +
                          "con un solo WConnect/WDisconnect");
        Console.WriteLine("    (la DLL mantiene viva la sesion: heartbeat OPTIONS cada 180 s");
        Console.WriteLine("     y reconexion automatica si el socket se cae)");
    }

    // ------------------------------------------------------------ utilidades
    private static string Trunc(string s, int max) =>
        s.Length <= max ? s : s[..max] + "...";

    private static string Host(string url) => new Uri(url).Host;

    // Conecta al host indicado (utilidad para no repetir)
    private static IntPtr Ejw(string url)
    {
        var uri = new Uri(url);
        var h = Libwreq.WConnect("libwreq-ejemplo/1.0", uri.Host, (ushort)uri.Port, null);
        Check($"WConnect a {uri.Host}:{uri.Port}", h != IntPtr.Zero);
        return h;
    }

    private static void Reconnect(string url, ref IntPtr h)
    {
        if (h == IntPtr.Zero) h = Ejw(url);
    }
}