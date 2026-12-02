// TSF text service - build skeleton.
// Stage 1 (this file): prove the toolchain can compile a COM in-proc server
// against msctf.h for both x64 and x86.
// Stage 2: add CUgIMETip (ITfTextInputProcessor / ITfKeyEventSink / ...) and
//          the class factory, then wire DllGetClassObject to it.
#include <windows.h>
#include <msctf.h>

HINSTANCE g_hInst = nullptr;
static LONG g_objectCount = 0;

// {C1D1E5A0-9B32-4D77-9C5E-1A2B3C4D5E6F}
const CLSID CLSID_UgIMETip =
    { 0xC1D1E5A0, 0x9B32, 0x4D77, { 0x9C, 0x5E, 0x1A, 0x2B, 0x3C, 0x4D, 0x5E, 0x6F } };

BOOL WINAPI DllMain(HINSTANCE hInst, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
    {
        g_hInst = hInst;
        DisableThreadLibraryCalls(hInst);
    }
    return TRUE;
}

STDAPI DllCanUnloadNow()
{
    return g_objectCount > 0 ? S_FALSE : S_OK;
}

STDAPI DllGetClassObject(REFCLSID rclsid, REFIID riid, void** ppv)
{
    UNREFERENCED_PARAMETER(riid);
    if (ppv == nullptr) return E_INVALIDARG;
    *ppv = nullptr;
    if (!IsEqualCLSID(rclsid, CLSID_UgIMETip)) return CLASS_E_CLASSNOTAVAILABLE;

    // Stage 2 replaces this with CUgIMETipClassFactory.
    return CLASS_E_CLASSNOTAVAILABLE;
}

STDAPI DllRegisterServer()   { return S_OK; }
STDAPI DllUnregisterServer() { return S_OK; }
