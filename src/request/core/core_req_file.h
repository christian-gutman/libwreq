#ifndef CORE_REQ_FILE_H
#define CORE_REQ_FILE_H

#include "core_request.h"

#ifdef __cplusplus
extern "C"
{
#endif
 
CORE_API BOOL  WDownloadToFile(
    HINTERNET hConnect, const char *szVerb, const char *szPath, int tlsVersion,
    BOOL isSecure, BOOL bIgnoreSslErrors, const char *szClientCertSubject,
    const char *szHeaders, const char *szContentType, const char *szSaveFilePath,
    DWORD *pStatusCode);

  
CORE_API BOOL  WRequestToFile(
    HINTERNET hConnect, const char *szVerb, const char *szPath, int tlsVersion,
    BOOL isSecure, BOOL bIgnoreSslErrors, const char *szClientCertSubject,
    const char *szHeaders, const char *szContentType, const char *szBoundary,
    const char *szInputFilePath, const char *szOutputFilePath, DWORD *pStatusCode);

   
typedef void (CORE_CALL *FnProgressCallback)(int nTarea, ULONGLONG nProgreso, ULONGLONG nTotal, void *pParam);

//typedef void (CORE_CALL *FnProgressCallback)(int nTarea, ULONGLONG nProgreso, ULONGLONG nTotal, void *pParam);
//CORE_API BOOL CORE_CALL WGetProgress(HINTERNET hHandle, DWORD *pnTarea, DWORD *pnProgreso, DWORD *pnTotal);


CORE_API BOOL  WRequestToStream(
    HINTERNET hConnect, const char *szVerb, const char *szPath, int tlsVersion,
    BOOL isSecure, BOOL bIgnoreSslErrors, const char *szClientCertSubject,
    const char *szHeaders, const char *szContentType,
    const char *szPostData, DWORD dwPostDataLen,             // Payload desde memoria
    const wchar_t *wSaveFilePath,                             // Destino en disco (Opcional)
    char **ppOutErrorBuffer, DWORD *pdwOutErrorLen,           // Captura de errores (XML/Texto)
    DWORD *pStatusCode,
    FnProgressCallback fnCallback, void *pParamUser);

#ifdef __cplusplus
}
#endif

#endif // CORE_REQ_FILE_H