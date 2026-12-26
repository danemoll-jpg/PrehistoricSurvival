// Prehistoric Survival, Round 0 (Dan's testing rules): every test process runs
//   - on a separate, never-shown Windows desktop ("PrehistoricTests"): no window, no taskbar button, never the focus;
//   - at Below Normal priority (BELOW_NORMAL_PRIORITY_CLASS at creation, so from its first instruction);
//   - with its audio measured: the peak of every Windows audio session the process opens, polled every 20 ms
//     (IAudioMeterInformation per session). A muted run must report 0.
// Adapted from Tee'd Off's Tools/NoActivate.cs (Dan's own code). Used by Tools/run_unity.ps1 and Tools/run_exe.ps1 (Add-Type).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

public static class HeRun
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct STARTUPINFO
    {
        public int cb; public string lpReserved, lpDesktop, lpTitle;
        public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
        public short wShowWindow, cbReserved2; public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct PROCESS_INFORMATION { public IntPtr hProcess, hThread; public int dwProcessId, dwThreadId; }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool CreateProcessW(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags,
        IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
    [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr h, uint ms);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out uint code);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr h, uint code);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktopW(string name, IntPtr dev, IntPtr dm, uint flags, uint access, IntPtr sa);
    [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);

    public const uint CREATE_NO_WINDOW = 0x08000000, BELOW_NORMAL_PRIORITY_CLASS = 0x00004000;
    public const short SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;
    public const string TestDesktop = "PrehistoricTests";

    static IntPtr _desk;
    public static string OpenTestDesktop()
    {
        if (_desk == IntPtr.Zero) _desk = CreateDesktopW(TestDesktop, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000 /* GENERIC_ALL */, IntPtr.Zero);
        if (_desk == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        return "WinSta0\\" + TestDesktop;
    }
    public static void CloseTestDesktop() { if (_desk != IntPtr.Zero) { CloseDesktop(_desk); _desk = IntPtr.Zero; } }

    /// <summary>Starts exe on the test desktop at Below Normal priority. Returns the process handle; pid is its id.</summary>
    public static IntPtr Start(string exe, string args, bool console, out int pid)
    {
        var si = new STARTUPINFO();
        si.lpDesktop = OpenTestDesktop();
        si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
        si.dwFlags = 1; // STARTF_USESHOWWINDOW
        si.wShowWindow = console ? SW_HIDE : SW_SHOWNOACTIVATE;
        uint flags = BELOW_NORMAL_PRIORITY_CLASS | (console ? CREATE_NO_WINDOW : 0);
        PROCESS_INFORMATION pi;
        var cmd = new StringBuilder("\"" + exe + "\" " + args);
        if (!CreateProcessW(exe, cmd, IntPtr.Zero, IntPtr.Zero, false, flags, IntPtr.Zero, System.IO.Path.GetDirectoryName(exe), ref si, out pi))
            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        CloseHandle(pi.hThread);
        pid = pi.dwProcessId;
        return pi.hProcess;
    }

    /// <summary>Waits up to ms; returns the exit code, or -1 on a timeout (the process is then killed).</summary>
    public static int Wait(IntPtr h, uint ms)
    {
        int code = -1;
        if (WaitForSingleObject(h, ms) == 0) { uint c; GetExitCodeProcess(h, out c); code = (int)c; }
        else { TerminateProcess(h, 124); WaitForSingleObject(h, 5000); }
        CloseHandle(h);
        return code;
    }

    // ---- focus watch: counts any moment the test's process owns the foreground window (it never should: other desktop)
    static Thread _focus; static volatile bool _watching;
    public static int FocusTaken;
    public static void StartFocusWatch(int pid)
    {
        _watching = true; FocusTaken = 0;
        _focus = new Thread(() =>
        {
            bool had = false;
            while (_watching)
            {
                uint p; GetWindowThreadProcessId(GetForegroundWindow(), out p);
                bool now = p == (uint)pid && p != 0;
                if (now && !had) FocusTaken++;
                had = now;
                Thread.Sleep(5);
            }
        });
        _focus.IsBackground = true; _focus.Start();
    }
    public static void StopFocusWatch() { _watching = false; if (_focus != null) _focus.Join(200); }

    // ---- audio meter (Core Audio) --------------------------------------------------------------------------------
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
    }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr ctl);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr vol);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
    }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session);
    }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(string name, IntPtr ctx);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(string path, IntPtr ctx);
        [PreserveSig] int GetGroupingParam(out Guid g);
        [PreserveSig] int SetGroupingParam(ref Guid g, IntPtr ctx);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
        [PreserveSig] int GetSessionIdentifier(out IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, IntPtr ctx); [PreserveSig] int GetMasterVolume(out float level); [PreserveSig] int SetMute(int mute, IntPtr ctx); [PreserveSig] int GetMute(out int mute);
    }
    /// <summary>Second lock on silence: Windows itself mutes the sound of the test program (and of no other), so even a crash cannot be heard.</summary>
    public static bool MuteSessions = false;
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioMeterInformation
    {
        [PreserveSig] int GetPeakValue(out float peak);
    }

    static Thread _meter; static volatile bool _metering;
    /// <summary>Loudest peak (0..1) any audio session of the process reached while metered.</summary>
    public static float AudioPeak; /* when it was loud, and whether Windows had it muted then */ public static string AudioLoud = "";
    /// <summary>How many of the process's audio sessions were found, and how many meter readings were taken.</summary>
    public static int AudioSessions, AudioReadings;
    public static string AudioError = "";

    public static void StartAudioMeter(int pid)
    {
        _metering = true; AudioPeak = 0; AudioLoud = ""; AudioSessions = 0; AudioReadings = 0; AudioError = "";
        _meter = new Thread(() =>
        {
            try
            {
                var en = (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
                var meters = new Dictionary<string, IAudioMeterInformation>();
                var seen = new HashSet<string>(); var began = DateTime.Now;
                int tick = 0;
                while (_metering)
                {
                    if (tick++ % 25 == 0) // look for new sessions every 0.5 s, on every active output device
                    {
                        IMMDeviceCollection devs;
                        if (en.EnumAudioEndpoints(0 /* render */, 1 /* active */, out devs) == 0)
                        {
                            int n; devs.GetCount(out n);
                            for (int d = 0; d < n; d++)
                            {
                                IMMDevice dev; if (devs.Item(d, out dev) != 0) continue;
                                Guid iid = typeof(IAudioSessionManager2).GUID; object o;
                                if (dev.Activate(ref iid, 23 /* CLSCTX_ALL */, IntPtr.Zero, out o) != 0) continue;
                                IAudioSessionEnumerator se; if (((IAudioSessionManager2)o).GetSessionEnumerator(out se) != 0) continue;
                                int c; se.GetCount(out c);
                                for (int i = 0; i < c; i++)
                                {
                                    IAudioSessionControl2 s; if (se.GetSession(i, out s) != 0) continue;
                                    uint spid = 0; s.GetProcessId(out spid);
                                    if (spid != (uint)pid) continue;
                                    IntPtr idp; s.GetSessionInstanceIdentifier(out idp);
                                    string id = d + ":" + Marshal.PtrToStringUni(idp); Marshal.FreeCoTaskMem(idp);
                                    if (seen.Add(id)) { meters[id] = (IAudioMeterInformation)s; AudioSessions++; if (MuteSessions) ((ISimpleAudioVolume)s).SetMute(1, IntPtr.Zero); }
                                }
                            }
                        }
                    }
                    foreach (var m in meters.Values)
                    {
                        float p; if (m.GetPeakValue(out p) == 0) { AudioReadings++; if (p > .0005f && AudioLoud.Split(';').Length < 12) { int mu = -1; float mv = -1; try { ((ISimpleAudioVolume)m).GetMute(out mu); ((ISimpleAudioVolume)m).GetMasterVolume(out mv); } catch { } AudioLoud += string.Format("{0:HH:mm:ss.fff} ({1:0.0} s in) {2:0.000}, muted by Windows {3}, volume {4:0.00}; ", DateTime.Now, (DateTime.Now - began).TotalSeconds, p, mu, mv); } if (p > AudioPeak) AudioPeak = p; }
                    }
                    Thread.Sleep(20);
                }
            }
            catch (Exception e) { AudioError = e.GetType().Name + ": " + e.Message; }
        });
        _meter.SetApartmentState(ApartmentState.MTA);
        _meter.IsBackground = true; _meter.Start();
    }
    public static void StopAudioMeter() { _metering = false; if (_meter != null) _meter.Join(1000); }

    /// <summary>Self-check of the meter: every audio session on every active output device now, as "pid peak".
    /// Reads only (no sound is played); proves the meter sees real sessions and real levels.</summary>
    public static string ListSessions()
    {
        var sb = new StringBuilder();
        var t = new Thread(() =>
        {
            try
            {
                var en = (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
                IMMDeviceCollection devs; en.EnumAudioEndpoints(0, 1, out devs);
                int n; devs.GetCount(out n);
                for (int d = 0; d < n; d++)
                {
                    IMMDevice dev; devs.Item(d, out dev);
                    Guid iid = typeof(IAudioSessionManager2).GUID; object o;
                    dev.Activate(ref iid, 23, IntPtr.Zero, out o);
                    IAudioSessionEnumerator se; ((IAudioSessionManager2)o).GetSessionEnumerator(out se);
                    int c; se.GetCount(out c);
                    for (int i = 0; i < c; i++)
                    {
                        IAudioSessionControl2 s; se.GetSession(i, out s);
                        uint spid = 0; s.GetProcessId(out spid);
                        float p; ((IAudioMeterInformation)s).GetPeakValue(out p);
                        sb.AppendLine("device " + d + " pid " + spid + " peak " + p.ToString("0.0000"));
                    }
                }
            }
            catch (Exception e) { sb.AppendLine("error " + e.Message); }
        });
        t.SetApartmentState(ApartmentState.MTA); t.Start(); t.Join();
        return sb.ToString();
    }
}
