// The game was called Prehistoric Survival up to 0.3.1. This tiny PrehistoricSurvival.exe sits beside PrimalLegacy.exe so that an installed 0.3.1 launcher,
// or an old shortcut, still starts the game: it passes everything on (a request to close too), waits, and answers with the game's own exit code.
#include <windows.h>
#include <string>
#pragma comment(lib,"user32.lib")
static DWORD game=0;
static BOOL CALLBACK Close(HWND h,LPARAM){DWORD p;GetWindowThreadProcessId(h,&p);if(p==game)PostMessageW(h,WM_CLOSE,0,0);return TRUE;}
static LRESULT CALLBACK Proc(HWND h,UINT m,WPARAM w,LPARAM l){if(m==WM_CLOSE){EnumWindows(Close,0);return 0;}return DefWindowProcW(h,m,w,l);}
int WINAPI wWinMain(HINSTANCE instance,HINSTANCE,PWSTR args,int){
 wchar_t p[32768];GetModuleFileNameW(nullptr,p,32768);std::wstring dir(p);dir.resize(dir.find_last_of(L'\\'));std::wstring exe=dir+L"\\PrimalLegacy.exe",cmd=L"\""+exe+L"\" "+args;
 STARTUPINFOW si;GetStartupInfoW(&si);PROCESS_INFORMATION pi{};si.lpReserved=nullptr;si.cbReserved2=0;si.lpReserved2=nullptr;
 if(!CreateProcessW(exe.c_str(),cmd.data(),nullptr,nullptr,FALSE,0,nullptr,dir.c_str(),&si,&pi)){MessageBoxW(nullptr,L"Some of the game's files are missing from this folder.\n\nExtract the downloaded ZIP again, the whole folder, and start PrimalLegacyLauncher.exe from there. Your saves are safe.",L"Primal Legacy",MB_OK|MB_ICONERROR);return 1;}
 game=pi.dwProcessId;AllowSetForegroundWindow(game);CloseHandle(pi.hThread);
 WNDCLASSW wc{};wc.hInstance=instance;wc.lpfnWndProc=Proc;wc.lpszClassName=L"PrimalLegacyOldName";RegisterClassW(&wc);CreateWindowW(wc.lpszClassName,L"",0,0,0,0,0,nullptr,nullptr,instance,nullptr);   // never shown
 while(MsgWaitForMultipleObjects(1,&pi.hProcess,FALSE,INFINITE,QS_ALLINPUT)==WAIT_OBJECT_0+1){MSG m;while(PeekMessageW(&m,nullptr,0,0,PM_REMOVE))DispatchMessageW(&m);}
 DWORD code=0;GetExitCodeProcess(pi.hProcess,&code);CloseHandle(pi.hProcess);return (int)code;}
