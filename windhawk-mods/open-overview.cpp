// CLI helper for the dynamic-island-edge Windhawk mod: broadcasts the
// registered window message that toggles the workspace overview, so a
// komorebi/whkd keybind can open the overview without touching the bar.
// GUI subsystem on purpose: no console window flashes when a WM spawns it.
//
// Rebuild (Git Bash):
//   cd ~/.config/Windhawk/Compiler
//   ./bin/clang++.exe -std=c++23 -O2 -mwindows -DUNICODE -D_UNICODE \
//     -target x86_64-w64-mingw32 ../../windhawk-mods/open-overview.cpp \
//     -o ../../scripts/open-overview.exe
#define WIN32_LEAN_AND_MEAN
#include <windows.h>

int WINAPI WinMain(HINSTANCE, HINSTANCE, LPSTR, int) {
    const UINT msg = RegisterWindowMessageW(L"Windhawk.DynamicIslandEdge.ToggleOverview");
    if (msg == 0 || !PostMessageW(HWND_BROADCAST, msg, 0, 0)) {
        return 1;
    }
    return 0;
}
