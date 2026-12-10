* ---------------------------------------------------------------------------
*  libwreq_foxpro.prg - Capa de interoperabilidad FoxPro (Visual FoxPro 9)
*  Libreria C (WinHTTP) - Christian Gutman / EasyFast
*
*  REQUISITOS
*    - DLL de 32 bits con exports __stdcall y nombres planos (ver README).
*      El DECLARE de FoxPro solo soporta __stdcall: si la DLL exporta
*      __cdecl la pila se corrompe.
*    - Copiar libwreq.dll junto al ejecutable de VFP (o en el PATH).
*
*  USO
*    SET PROCEDURE TO libwreq_foxpro ADDITIVE
*    wqConectar("mi-app/1.0", "api.midominio.com", 443, "")
*    lcJson = wqGetJson("/recurso")
*    ? gnWqStatus, lcJson
*
*  CODIFICACION: las cadenas se pasan a la DLL como UTF-8 (STRCONV(...,9)).
*  Las respuestas de texto (JSON/XML) se leen como UTF-8 con wqPtrToStr;
*  para binario usar wqBajar / wqRequestToFile (guardan a disco).
* ---------------------------------------------------------------------------

* --- Estado global ---------------------------------------------------------
PUBLIC gnWqHandle      && Handle de conexion (0 = sin conexion)
PUBLIC gnWqStatus      && Codigo HTTP de la ultima operacion
PUBLIC gnWqOk          && .T./.F. resultado de la ultima operacion
PUBLIC gnWqError       && Mensaje de error de la ultima operacion

STORE 0    TO gnWqHandle
STORE 0    TO gnWqStatus
STORE .F.  TO gnWqOk
STORE ""   TO gnWqError

* --- Declaraciones: API de libwreq.dll (nombres planos, __stdcall) ----------
DECLARE INTEGER WConnect IN libwreq.dll STRING, STRING, INTEGER, STRING
DECLARE INTEGER WDisconnect IN libwreq.dll INTEGER @
DECLARE INTEGER WCloseRequest IN libwreq.dll INTEGER @
DECLARE INTEGER WRestRequest IN libwreq.dll ;
    INTEGER, STRING, STRING, STRING, STRING, STRING, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestGet IN libwreq.dll ;
    INTEGER, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestPost IN libwreq.dll ;
    INTEGER, STRING, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestPut IN libwreq.dll ;
    INTEGER, STRING, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestPatch IN libwreq.dll ;
    INTEGER, STRING, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestDelete IN libwreq.dll ;
    INTEGER, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestOptions IN libwreq.dll ;
    INTEGER, STRING, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestFormPost IN libwreq.dll ;
    INTEGER, STRING, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRestMultipartPost IN libwreq.dll ;
    INTEGER, STRING, STRING, STRING, STRING, INTEGER @, INTEGER @
DECLARE INTEGER WRequest IN libwreq.dll ;
    INTEGER, STRING, STRING, INTEGER, INTEGER, INTEGER, STRING, STRING, ;
    STRING, STRING, STRING, STRING, INTEGER @, INTEGER @, INTEGER @
DECLARE INTEGER WDownloadToFile IN libwreq.dll ;
    INTEGER, STRING, STRING, INTEGER, INTEGER, INTEGER, STRING, STRING, STRING, STRING, INTEGER @
DECLARE INTEGER WRequestToFile IN libwreq.dll ;
    INTEGER, STRING, STRING, INTEGER, INTEGER, INTEGER, STRING, STRING, STRING, ;
    STRING, STRING, STRING, INTEGER @
DECLARE INTEGER WRequestToStream IN libwreq.dll ;
    INTEGER, STRING, STRING, INTEGER, INTEGER, INTEGER, STRING, STRING, STRING, ;
    INTEGER, INTEGER, INTEGER, INTEGER @, INTEGER, INTEGER @, INTEGER, INTEGER
    && Nota: el parametro 12 (wSaveFilePath) es wchar_t* (UTF-16) en C. Desde
    && DECLARE no se puede pasar una cadena ancha, por eso se declara INTEGER
    && y se envia 0 (NULL). El resto (rutas ANSI) va en los CHAR* normales.

* --- Funciones auxiliares de Windows (kernel32, tambien __stdcall) ---------
DECLARE INTEGER lstrlenA IN kernel32 INTEGER
DECLARE RtlMoveMemory IN kernel32 STRING @, INTEGER, INTEGER
DECLARE FreeBufferC IN libwreq.dll INTEGER

* ===========================================================================
*  Conexion
* ===========================================================================
FUNCTION wqConectar(tcAgente, tcHost, tnPuerto, tcProxy)
    IF EMPTY(tcHost)
        gnWqOk = .F.
        gnWqError = "host vacio"
        RETURN 0
    ENDIF
    gnWqHandle = WConnect(tcAgente, STRCONV(tcHost, 9), tnPuerto, ;
                          IIF(EMPTY(tcProxy), "", STRCONV(tcProxy, 9)))
    gnWqOk = (gnWqHandle <> 0)
    gnWqError = IIF(gnWqOk, "", "WConnect devolvio 0")
    RETURN gnWqHandle
ENDFUNC

FUNCTION wqDesconectar()
    LOCAL lnOk
    IF gnWqHandle = 0
        RETURN .T.
    ENDIF
    lnOk = WDisconnect(@gnWqHandle)
    gnWqHandle = 0            && la DLL ademas pone el handle a NULL
    gnWqOk = (lnOk <> 0)
    RETURN gnWqOk
ENDFUNC

* ===========================================================================
*  Conversion de punteros char* devueltos por la DLL
* ===========================================================================
FUNCTION wqPtrToStr(tnPtr)
    * Convierte un char* (UTF-8 terminado en NUL) a cadena VFP.
    * Solo para respuestas de TEXTO: se detiene en el primer NUL.
    LOCAL lnLen, lcDestino
    IF TYPE("tnPtr") <> "N" OR EMPTY(tnPtr) OR tnPtr <= 0
        RETURN ""
    ENDIF
    lnLen = lstrlenA(tnPtr)
    IF lnLen <= 0
        RETURN ""
    ENDIF
    lcDestino = REPLICATE(CHR(0), lnLen)
    = RtlMoveMemory(@lcDestino, tnPtr, lnLen)
    RETURN LEFT(lcDestino, lnLen)
ENDFUNC

FUNCTION wqLiberar(tnPtr)
    IF TYPE("tnPtr") = "N" AND tnPtr > 0
        FreeBufferC(tnPtr)
    ENDIF
    RETURN .T.
ENDFUNC

* ===========================================================================
*  REST (HTTPS: WRest* fija TLS 1.2/1.3)
* ===========================================================================
FUNCTION wqGetJson(tcRuta, tcHeaders)
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestGet(gnWqHandle, STRCONV(tcRuta, 9), STRCONV(tcHeaders, 9), ;
                       @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    gnWqError = IIF(gnWqOk, "", "GET " + tcRuta + " status " + TRANSFORM(gnWqStatus))
    RETURN lcJson
ENDFUNC

FUNCTION wqPostJson(tcRuta, tcCuerpo, tcHeaders)
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestPost(gnWqHandle, STRCONV(tcRuta, 9), STRCONV(tcHeaders, 9), ;
                        STRCONV(tcCuerpo, 9), @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    RETURN lcJson
ENDFUNC

FUNCTION wqPutJson(tcRuta, tcCuerpo, tcHeaders)
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestPut(gnWqHandle, STRCONV(tcRuta, 9), STRCONV(tcHeaders, 9), ;
                       STRCONV(tcCuerpo, 9), @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    RETURN lcJson
ENDFUNC

FUNCTION wqPatchJson(tcRuta, tcCuerpo, tcHeaders)
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestPatch(gnWqHandle, STRCONV(tcRuta, 9), STRCONV(tcHeaders, 9), ;
                         STRCONV(tcCuerpo, 9), @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    RETURN lcJson
ENDFUNC

FUNCTION wqDeleteJson(tcRuta, tcHeaders)
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestDelete(gnWqHandle, STRCONV(tcRuta, 9), STRCONV(tcHeaders, 9), ;
                          @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    RETURN lcJson
ENDFUNC

FUNCTION wqOptionsJson(tcRuta, tcHeaders, tcParams)
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestOptions(gnWqHandle, STRCONV(tcRuta, 9), STRCONV(tcHeaders, 9), ;
                           STRCONV(tcParams, 9), @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    RETURN lcJson
ENDFUNC

FUNCTION wqFormPost(tcRuta, tcToken, tcForm)
    * Body tipo application/x-www-form-urlencoded.
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestFormPost(gnWqHandle, STRCONV(tcRuta, 9), STRCONV(tcToken, 9), ;
                            STRCONV(tcForm, 9), @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    RETURN lcJson
ENDFUNC

FUNCTION wqMultipart(tcRuta, tcBoundary, tcArchivo, tcHeaders)
    * Sube un archivo como multipart/form-data (campo "file").
    LOCAL lnPtr, lcJson
    lnPtr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRestMultipartPost(gnWqHandle, STRCONV(tcRuta, 9), ;
                                 STRCONV(tcHeaders, 9), STRCONV(tcBoundary, 9), ;
                                 STRCONV(tcArchivo, 9), @lnPtr, @gnWqStatus) <> 0)
    lcJson = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    RETURN lcJson
ENDFUNC

* ===========================================================================
*  Archivos y stream (no necesitan punteros de salida)
* ===========================================================================
FUNCTION wqBajar(tcVerbo, tcRuta, tcArchivoSalida)
    LOCAL lnOk
    STORE 0 TO gnWqStatus
    lnOk = WDownloadToFile(gnWqHandle, STRCONV(tcVerbo, 9), STRCONV(tcRuta, 9), ;
                           5, 1, 0, "", "", "", STRCONV(tcArchivoSalida, 9), @gnWqStatus)
    gnWqOk = (lnOk <> 0)
    gnWqError = IIF(gnWqOk, "", "WDownloadToFile status " + TRANSFORM(gnWqStatus))
    RETURN gnWqOk
ENDFUNC

FUNCTION wqRequestToFile(tcVerbo, tcRuta, tcContentType, tcEntrada, tcSalida, tcBoundary)
    LOCAL lnOk
    STORE 0 TO gnWqStatus
    lnOk = WRequestToFile(gnWqHandle, STRCONV(tcVerbo, 9), STRCONV(tcRuta, 9), ;
                          5, 1, 0, "", "", STRCONV(tcContentType, 9), ;
                          STRCONV(tcBoundary, 9), STRCONV(tcEntrada, 9), ;
                          STRCONV(tcSalida, 9), @gnWqStatus)
    gnWqOk = (lnOk <> 0)
    gnWqError = IIF(gnWqOk, "", "WRequestToFile status " + TRANSFORM(gnWqStatus))
    RETURN gnWqOk
ENDFUNC

FUNCTION wqStream(tcVerbo, tcRuta, tcPostData)
    * WRequestToStream sin callback: devuelve la respuesta como TEXTO.
    * El callback de progreso no se puede pasar desde DECLARE (se envia 0) y
    * wSaveFilePath es wchar_t* en C, asi que tambien se envia 0 (NULL) y se
    * lee el buffer de texto. Para descargar BINARIO a disco usar wqBajar.
    LOCAL lnPtr, lnErr, lcTxt
    lnPtr = 0
    lnErr = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRequestToStream(gnWqHandle, STRCONV(tcVerbo, 9), STRCONV(tcRuta, 9), ;
                               5, 1, 0, "", "", "", STRCONV(tcPostData, 9), ;
                               LEN(tcPostData), 0, ;
                               @lnPtr, @lnErr, @gnWqStatus, 0, 0) <> 0)
    lcTxt = wqPtrToStr(lnPtr)
    IF NOT gnWqOk
        gnWqError = "WRequestToStream status " + TRANSFORM(gnWqStatus)
    ELSE
        gnWqError = ""
    ENDIF
    wqLiberar(lnPtr)
    RETURN lcTxt
ENDFUNC

* ===========================================================================
*  Bajo nivel: WRequest (control total, igual que el WRest* pero manual)
* ===========================================================================
FUNCTION wqRequest(tcVerbo, tcRuta, tcHeaders, tcContentType, tcBoundary, ;
                   tcCuerpo, tcArchivo)
    * Devuelve la respuesta; deja el handle del request en gnWqRequest
    * (cerrar con wqCerrarRequest).
    LOCAL lnPtr, lnReq, lcResp
    PUBLIC gnWqRequest
    lnPtr = 0
    lnReq = 0
    STORE 0 TO gnWqStatus
    gnWqOk = (WRequest(gnWqHandle, STRCONV(tcVerbo, 9), STRCONV(tcRuta, 9), ;
                       5, 1, 0, "", STRCONV(tcHeaders, 9), ;
                       STRCONV(tcContentType, 9), STRCONV(tcBoundary, 9), ;
                       STRCONV(tcCuerpo, 9), STRCONV(tcArchivo, 9), ;
                       @lnPtr, @lnReq, @gnWqStatus) <> 0)
    lcResp = wqPtrToStr(lnPtr)
    wqLiberar(lnPtr)
    gnWqRequest = lnReq
    RETURN lcResp
ENDFUNC

FUNCTION wqCerrarRequest()
    LOCAL lnOk
    IF TYPE("gnWqRequest") <> "N" .OR. gnWqRequest = 0
        RETURN .T.          && no hay request abierto
    ENDIF
    lnOk = WCloseRequest(@gnWqRequest)
    gnWqRequest = 0
    RETURN (lnOk <> 0)
ENDFUNC