#include <windows.h>
#include <dwmapi.h>
#include <cstdio>
#include <cctype>

// Test CloakComWindow path: cloak/uncloak a window via IApplicationView.
int main(int argc, char** argv) {
    if (argc < 3) { fprintf(stderr, "usage: cloaktest <hwnd> <cloak|uncloak|state>\n"); return 2; }
    HWND hwnd = reinterpret_cast<HWND>(strtoll(argv[1], nullptr, 10));
    const bool cloak = strcmp(argv[2], "cloak") == 0;
    const bool uncloak = strcmp(argv[2], "uncloak") == 0;
    fprintf(stderr, "hwnd=%p cmd=%s visible=%d\n", (void*)hwnd, argv[2], IsWindowVisible(hwnd));

    const CLSID cidImmersiveShell = {0xC2F03A33, 0x21F5, 0x47FA,
        {0xB4, 0xBB, 0x15, 0x63, 0x62, 0xA2, 0xF2, 0x39}};
    const IID iidServiceProvider = {0x6D5140C1, 0x7436, 0x11CE,
        {0x80, 0x34, 0x00, 0xAA, 0x00, 0x60, 0x09, 0xFA}};
    const IID iidViewCollection = {0x1841C6D7, 0x4F9D, 0x42C0,
        {0xAF, 0x41, 0x87, 0x47, 0x53, 0x8F, 0x10, 0xE5}};

    using QueryService_t = HRESULT(STDMETHODCALLTYPE*)(IUnknown*, REFGUID, REFGUID, void**);
    using GetViewForHwnd_t = HRESULT(STDMETHODCALLTYPE*)(IUnknown*, HWND, IUnknown**);
    using SetCloak_t = HRESULT(STDMETHODCALLTYPE*)(IUnknown*, DWORD, INT);

    CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);

    // A COM object pointer addresses an array of function pointers, so slot N is
    // (*obj)[N]. Reading obj[N] instead walks the vtable's own contents and calls
    // an arbitrary address.
    auto slot = [](void* obj, int n) -> void* {
        return reinterpret_cast<void**>(reinterpret_cast<void**>(obj)[0])[n];
    };

    IUnknown* shell = nullptr;
    HRESULT hr = CoCreateInstance(cidImmersiveShell, nullptr, CLSCTX_ALL,
                                  iidServiceProvider, reinterpret_cast<void**>(&shell));
    fprintf(stderr, "cocreate hr=%08lx shell=%p\n", (unsigned long)hr, (void*)shell);
    if (FAILED(hr) || !shell) return 1;

    auto queryService = reinterpret_cast<QueryService_t>(slot(shell, 3));
    IUnknown* coll = nullptr;
    hr = queryService(shell, iidViewCollection, iidViewCollection, (void**)&coll);
    fprintf(stderr, "queryservice hr=%08lx coll=%p\n", (unsigned long)hr, (void*)coll);
    if (FAILED(hr) || !coll) { shell->Release(); return 1; }

    auto getViewForHwnd = reinterpret_cast<GetViewForHwnd_t>(slot(coll, 6));
    IUnknown* view = nullptr;
    hr = getViewForHwnd(coll, hwnd, &view);
    fprintf(stderr, "getview hr=%08lx view=%p\n", (unsigned long)hr, (void*)view);
    if (FAILED(hr) || !view) { coll->Release(); shell->Release(); return 1; }

    if (cloak || uncloak) {
        auto setCloak = reinterpret_cast<SetCloak_t>(slot(view, 12));
        hr = setCloak(view, 1, cloak ? 2 : 0);
        fprintf(stderr, "setcloak hr=%08lx\n", (unsigned long)hr);
    }

    DWORD cloaked = 0xDEAD;
    DwmGetWindowAttribute(hwnd, (DWMWINDOWATTRIBUTE)14, &cloaked, sizeof(cloaked));
    fprintf(stderr, "DWMWA_CLOAKED=%lu visible=%d\n", cloaked, IsWindowVisible(hwnd));

    view->Release();
    coll->Release();
    shell->Release();
    CoUninitialize();
    return 0;
}
