// Modified by hamedsh82 for Orbit, based on BrimDeck 1.4.3.
// Solar Extras 2 · Media Foundation activity reports and Core Audio recording sessions.
// This code observes activity, it never creates a media capture stream.
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace BrimDeck;

[ComVisible(true), Guid("DE5072EE-DBE3-46DC-8A87-B6F631194751"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ISolarSensorCallback {
    [PreserveSig] int OnActivitiesReport(ISolarActivities reports);
}
[ComImport,Guid("683F7A5E-4A19-43CD-B1A9-DBF4AB3F7777"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ISolarActivities {
    void GetCount(out uint count);
    void GetActivityReport(uint index,out ISolarActivity item);
}
[ComImport,Guid("3E8C4BE1-A8C2-4528-90DE-2851BDE5FEAD"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ISolarActivity {
    void GetFriendlyName(IntPtr buffer,uint count,out uint written);
    void GetSymbolicLink(IntPtr buffer,uint count,out uint written);
    void GetProcessCount(out uint count);
    void GetProcessActivity(uint index,out ISolarProcess item);
}
[ComImport,Guid("39DC7F4A-B141-4719-813C-A7F46162A2B8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ISolarProcess {
    void GetProcessId(out uint pid);
    void GetStreamingState(out int streaming);
}
[ComImport,Guid("D0CEF145-B3F4-4340-A2E5-7A5080CA05CB"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ISolarMonitor { void Start();void Stop(); }

[ComVisible(true),ClassInterface(ClassInterfaceType.None)]
public sealed class SolarCamera : ISolarSensorCallback, IDisposable
{
    [DllImport("mfsensorgroup.dll")] private static extern int MFCreateSensorActivityMonitor(ISolarSensorCallback callback,out ISolarMonitor result);
    [DllImport("mfplat.dll")] private static extern int MFStartup(uint version,uint flags);
    [DllImport("mfplat.dll")] private static extern int MFShutdown();
    private ISolarMonitor? monitor;
    private bool mf;
    private volatile int state=-1;
    public bool? Active => state switch {1=>true,0=>false,_=>null};
    internal void Start(){
        try{
            mf=MFStartup(0x00020070,1)>=0;
            if(mf && MFCreateSensorActivityMonitor(this,out var m)>=0){monitor=m;m.Start();}
        }catch{Dispose();}
    }
    public int OnActivitiesReport(ISolarActivities reports){
        try{
            reports.GetCount(out uint count);
            bool active=false;
            for(uint i=0;i<count && !active;i++){
                reports.GetActivityReport(i,out var device);
                try{
                    device.GetProcessCount(out uint n);
                    for(uint j=0;j<n;j++){
                        device.GetProcessActivity(j,out var item);
                        try{item.GetStreamingState(out int live); if(live!=0){active=true;break;}}
                        finally{Marshal.ReleaseComObject(item);}
                    }
                }finally{Marshal.ReleaseComObject(device);}
            }
            state=active?1:0;
        }catch{state=-1;}
        return 0;
    }
    public void Dispose(){
        try{monitor?.Stop();}catch{}
        if(monitor!=null){Marshal.ReleaseComObject(monitor);monitor=null;}
        if(mf){MFShutdown();mf=false;}
    }
    internal static bool MicActive(){
        try{
            using var api=new MMDeviceEnumerator();
            var devices=api.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active);
            for(int i=0;i<devices.Count;i++){
                using var device=devices[i];
                try{
                    var sessions=device.AudioSessionManager.Sessions;
                    for(int j=0;j<sessions.Count;j++){
                        using var session=sessions[j];
                        if((int)session.State==1)return true;
                    }
                }catch(COMException){}
            }
        }catch{}
        return false;
    }
}
