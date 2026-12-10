* ---------------------------------------------------------------------------
*  libwreq_ejemplos.prg - Ejemplos de uso de libwreq.dll desde FoxPro
*
*  Requisitos
*    - libwreq.dll (32 bits, exports __stdcall con nombres planos) junto al
*      ejecutable de VFP o en el PATH. Ver README de examples.
*    - Libwreq_foxpro.prg en el mismo directorio (SET DEFAULT TO aqui).
*    - Conexion a Internet (usa jsonplaceholder.typicode.com y httpbin.org).
*
*  Ejecutar:  DO libwreq_ejemplos
*
*  Estado de cada operacion: gnWqOk (.T./.F.), gnWqStatus (codigo HTTP),
*  gnWqError (mensaje).
* ---------------------------------------------------------------------------

LOCAL lcJson, lcTmp, lcArchivo, lcAdjunto, lcEntrada, lcSalida
LOCAL lnI, lnOkTotal, lnT0, lnSeg, laInfo[1]

SET PROCEDURE TO libwreq_foxpro ADDITIVE

CLEAR
? "======================================================"
? " libwreq.dll - ejemplos FoxPro (Visual FoxPro 9)"
? "======================================================"
? ""

* --- Carpeta de trabajo para los archivos de ejemplo -----------------------
lcTmp = Addbs(SYS(2023)) + "libwreq-ejemplos\"
IF NOT DIRECTORY(lcTmp)
    MD (lcTmp)
ENDIF

* ===========================================================================
*  1) Conexion
* ===========================================================================
? "-- 1) wqConectar --------------------------------------"
LOCAL lnHandle
lnHandle = wqConectar("libwreq-ejemplo/1.0", "jsonplaceholder.typicode.com", 443, "")
IF gnWqOk
    ? "    [OK]   handle = " + TRANSFORM(lnHandle)
ELSE
    ? "    [MAL]  " + gnWqError
ENDIF

* ===========================================================================
*  2) GET
* ===========================================================================
? ""
? "-- 2) wqPedirREST (GET) -------------------------------"
lcJson = wqPedirREST("GET", "/posts/1", "Accept: application/json" + CRLF, "", "", "", "")
IF gnWqOk .AND. gnWqStatus = 200
    ? "    [OK]   status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  " + gnWqError
ENDIF
? "    -> " + LEFT(lcJson, 160)

* ===========================================================================
*  3) POST JSON
* ===========================================================================
? ""
? "-- 3) wqPedirREST (POST con cuerpo JSON) ---------------"
lcJson = wqPedirREST("POST", "/posts", "Accept: application/json" + CRLF, ;
                     '{"title":"libwreq","body":"ejemplo FoxPro","userId":1}', "", "", "")
IF gnWqOk .AND. gnWqStatus = 201
    ? "    [OK]   status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  status=" + TRANSFORM(gnWqStatus)
ENDIF
? "    -> " + LEFT(lcJson, 160)

* ===========================================================================
*  4) PUT / PATCH / DELETE
* ===========================================================================
? ""
? "-- 4) wqPedirREST (PUT / PATCH / DELETE) ---------------"
lcJson = wqPedirREST("PUT", "/posts/1", "Accept: application/json" + CRLF, ;
                     '{"id":1,"title":"reemplazo"}', "", "", "")
? "    PUT     status=" + TRANSFORM(gnWqStatus)
lcJson = wqPedirREST("PATCH", "/posts/1", "Accept: application/json" + CRLF, ;
                     '{"title":"parche"}', "", "", "")
? "    PATCH   status=" + TRANSFORM(gnWqStatus)
lcJson = wqPedirREST("DELETE", "/posts/1", "Accept: application/json" + CRLF, "", "", "", "")
IF gnWqOk .AND. gnWqStatus = 200
    ? "    [OK]   DELETE status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  DELETE status=" + TRANSFORM(gnWqStatus)
ENDIF

* ===========================================================================
*  5) OPTIONS  (httpbin.org)
* ===========================================================================
? ""
? "-- 5) wqPedirREST (OPTIONS) ---------------------------"
= wqDesconectar()
= wqConectar("libwreq-ejemplo/1.0", "httpbin.org", 443, "")
lcJson = wqPedirREST("OPTIONS", "/get", "Accept: application/json" + CRLF, "", "", "", "")
IF gnWqOk .AND. gnWqStatus = 200
    ? "    [OK]   status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  status=" + TRANSFORM(gnWqStatus)
ENDIF
? "    -> " + LEFT(lcJson, 160)

* ===========================================================================
*  6) Form POST (application/x-www-form-urlencoded)
* ===========================================================================
? ""
? "-- 6) wqPedirREST (form urlencoded) --------------------"
lcJson = wqPedirREST("POST", "/post", "Accept: application/json" + CRLF, ;
                     "usuario=chris&clave=secreta&recordar=1", ;
                     "application/x-www-form-urlencoded", "", "")
IF gnWqOk .AND. gnWqStatus = 200
    ? "    [OK]   status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  status=" + TRANSFORM(gnWqStatus)
ENDIF
? "    -> " + LEFT(lcJson, 200)

* ===========================================================================
*  7) Multipart: subir un archivo
* ===========================================================================
? ""
? "-- 7) wqPedirREST (multipart, subir archivo) -----------"
lcAdjunto = lcTmp + "adjunto.txt"
= STRTOFILE("Contenido de prueba desde libwreq." + CRLF + "Segunda linea." + CRLF, lcAdjunto)
lcJson = wqPedirREST("POST", "/post", "Accept: application/json" + CRLF, ;
                     "", "multipart/form-data", "----libwreqEjemplo0001", lcAdjunto)
IF gnWqOk .AND. gnWqStatus = 200
    ? "    [OK]   status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  status=" + TRANSFORM(gnWqStatus) + " " + gnWqError
ENDIF
? "    -> " + LEFT(lcJson, 200)

* ===========================================================================
*  8) Descarga a disco
* ===========================================================================
? ""
? "-- 8) wqBajar (descargar a archivo) --------------------"
lcArchivo = lcTmp + "descarga.bin"
IF wqBajar("GET", "/bytes/2048", lcArchivo)
    IF ADIR(laInfo, lcArchivo) > 0
        ? "    [OK]   bytes=" + TRANSFORM(laInfo[1,2]) + " en " + lcArchivo
    ENDIF
ELSE
    ? "    [MAL]  " + gnWqError
ENDIF

* ===========================================================================
*  9) Request a archivo: sube un archivo y guarda la respuesta
* ===========================================================================
? ""
? "-- 9) wqRequestToFile ---------------------------------"
lcEntrada = lcTmp + "entrada.txt"
lcSalida  = lcTmp + "salida.json"
= STRTOFILE("hola httpbin", lcEntrada)
IF wqRequestToFile("POST", "/post", "text/plain; charset=utf-8", lcEntrada, lcSalida)
    IF ADIR(laInfo, lcSalida) > 0
        ? "    [OK]   status=" + TRANSFORM(gnWqStatus) + " bytes=" + TRANSFORM(laInfo[1,2])
        ? "    -> " + LEFT(FILETOSTR(lcSalida), 160)
    ENDIF
ELSE
    ? "    [MAL]  " + gnWqError
ENDIF

* ===========================================================================
* 10) Stream: respuesta de texto (sin callback de progreso)
* ===========================================================================
? ""
? "-- 10) wqStream (respuesta de texto) ------------------"
lcJson = wqStream("GET", "/get", "")
IF gnWqOk .AND. gnWqStatus = 200
    ? "    [OK]   status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  " + gnWqError
ENDIF
? "    -> " + LEFT(lcJson, 160)

* ===========================================================================
* 11) Bajo nivel: WRequest + WCloseRequest
* ===========================================================================
? ""
? "-- 11) wqPedir / wqCerrarRequest (bajo nivel) ---------"
= wqDesconectar()
= wqConectar("libwreq-ejemplo/1.0", "jsonplaceholder.typicode.com", 443, "")
lcJson = wqPedir("GET", "/posts/1", ;
                 "Accept: application/json" + CRLF + "X-Cliente: libwreq-ejemplo" + CRLF, ;
                 "application/json", "", "")
IF gnWqOk .AND. gnWqStatus = 200
    ? "    [OK]   status=" + TRANSFORM(gnWqStatus)
ELSE
    ? "    [MAL]  status=" + TRANSFORM(gnWqStatus)
ENDIF
? "    -> " + LEFT(lcJson, 160)
IF wqCerrarRequest()
    ? "    [OK]   request cerrado"
ELSE
    ? "    [MAL]  request no cerrado"
ENDIF

lcJson = wqPedir("POST", "/posts", "Accept: application/json" + CRLF, ;
                 "application/json", '{"title":"bajo nivel","userId":1}', "")
? "    POST   status=" + TRANSFORM(gnWqStatus)
? "    -> " + LEFT(lcJson, 160)
= wqCerrarRequest()

* ===========================================================================
* 12) Conexion persistente: varios pedidos al mismo sitio
* ===========================================================================
? ""
? "-- 12) Conexion persistente (mismo sitio, 1 sola conexion) --"
lnT0 = SECONDS()
lnOkTotal = 0

* a) REST: cada pedido abre y cierra su propio request, pero todos comparten
*    la misma conexion.
FOR lnI = 1 TO 5
    lcJson = wqPedirREST("GET", "/posts/" + TRANSFORM(lnI), ;
                         "Accept: application/json" + CRLF, "", "", "", "")
    IF gnWqOk .AND. gnWqStatus = 200
        lnOkTotal = lnOkTotal + 1
    ENDIF
ENDFOR

lcJson = wqPedirREST("POST", "/posts", "Accept: application/json" + CRLF, ;
                     '{"title":"conexion reutilizada","userId":1}', "", "", "")
IF gnWqOk .AND. gnWqStatus = 201
    lnOkTotal = lnOkTotal + 1
ENDIF

* b) Bajo nivel: wqPedir deja el handle abierto -> cerrar a mano
FOR lnI = 1 TO 3
    lcJson = wqPedir("GET", "/posts/" + TRANSFORM(lnI), ;
                     "Accept: application/json" + CRLF, "application/json", "", "")
    IF gnWqOk .AND. gnWqStatus = 200
        lnOkTotal = lnOkTotal + 1
    ENDIF
    = wqCerrarRequest()
ENDFOR

lnSeg = SECONDS() - lnT0
IF lnSeg < 0          && paso de medianoche
    lnSeg = lnSeg + 86400
ENDIF
? "    " + TRANSFORM(lnOkTotal) + " de 9 pedidos OK sobre 1 sola conexion (" + ;
    TRANSFORM(lnSeg, "999.99") + " seg)"
? "    (la DLL mantiene viva la sesion: heartbeat OPTIONS cada 180 s"
? "     y reconexion automatica si el socket se cae)"

* ===========================================================================
* 13) Desconexion
* ===========================================================================
? ""
? "-- 13) wqDesconectar ----------------------------------"
IF wqDesconectar()
    ? "    [OK]   conexion cerrada"
ELSE
    ? "    [MAL]  no se pudo cerrar"
ENDIF

? ""
? "======================================================"
? " Fin de los ejemplos"
? "======================================================"
RELEASE PROCEDURE libwreq_foxpro
RETURN