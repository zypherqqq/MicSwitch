using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// Listen only for physical right Shift. The hook handles other bindings.
sealed class RawShift : NativeWindow, IDisposable {
    [StructLayout(LayoutKind.Sequential)]
    struct DeviceInfo { public ushort page, usage; public uint flags; public IntPtr target; }
    [StructLayout(LayoutKind.Sequential)]
    struct Packet {
        public uint type, size;
        public IntPtr device, param;
        public ushort scan, flags, reserved, vk;
        public uint message, extra;
    }
    [DllImport("user32.dll")]
    static extern bool RegisterRawInputDevices(DeviceInfo[] devices,uint count,uint size);
    [DllImport("user32.dll")]
    static extern uint GetRawInputData(IntPtr input,uint command,out Packet data,ref uint size,uint header);
    readonly Action<bool> callback;
    public readonly bool Active;
    public RawShift(Action<bool> action){
        callback=action;
        CreateHandle(new CreateParams{Parent=new IntPtr(-3)});
        Active=Register(0x100,Handle);
    }
    static bool Register(uint flags,IntPtr target){
        var info=new DeviceInfo{page=1,usage=6,flags=flags,target=target};
        return RegisterRawInputDevices(new[]{info},1,(uint)Marshal.SizeOf(info));
    }
    internal static bool IsRightShift(ushort scan,ushort flags,ushort vk){
        return scan==0x36 && (flags&6)==0 && (vk==16||vk==161);
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0xff){
            Packet p;
            uint size=(uint)Marshal.SizeOf(typeof(Packet));
            uint read=GetRawInputData(m.LParam,0x10000003,out p,ref size,(uint)(8+2*IntPtr.Size));
            if(read==(uint)Marshal.SizeOf(typeof(Packet)) && p.type==1 && IsRightShift(p.scan,p.flags,p.vk))
                callback((p.flags&1)==0);
        }
        base.WndProc(ref m);
    }
    public void Dispose(){if(Active)Register(1,IntPtr.Zero);DestroyHandle();}
}
