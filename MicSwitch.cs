using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Media;
using System.Linq;

[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator {}
[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices {
 void List(int flow,int state,out Collection list);
 void Default(int flow,int role,out Device device);
 void Get([MarshalAs(UnmanagedType.LPWStr)]string id,out Device device);
}
[ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Collection {void Count(out uint n); void Item(uint index,out Device d);}
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device {
 void Activate(ref Guid iid,int context,IntPtr args,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
 void Props(int mode,out Props props);
 void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);
 void State(out int s);
}
[StructLayout(LayoutKind.Sequential)]struct Key {public Guid id;public int pid;}
[StructLayout(LayoutKind.Explicit,Size=24)]struct Variant {[FieldOffset(0)]public short type;[FieldOffset(8)]public IntPtr ptr;}
[ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Props {void A();void B();void Value(ref Key key,out Variant v);}
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Volume {
 void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();void K();
 void Set(int mute,IntPtr guid); void Read(out int mute);
}
class Mic {
 [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variant v);
 Devices devices=(Devices)new Enumerator();
 public string selected="";
 public Device Current(){
  Device d;
  if(selected=="") devices.Default(1,1,out d);else devices.Get(selected,out d);
  return d;
 }
 public string Name(Device d){
  Props p;d.Props(0,out p);
  try{
   Key key=new Key{id=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),pid=14};
   Variant v;p.Value(ref key,out v);
   try{return v.type==31?Marshal.PtrToStringUni(v.ptr):"Микрофон";}finally{PropVariantClear(ref v);}
  }finally{Marshal.ReleaseComObject(p);}
 }
 public Dictionary<string,string> Inputs(){
  var result=new Dictionary<string,string>();
  Collection all;devices.List(1,1,out all);
  try{
   uint n;all.Count(out n);
   for(uint i=0;i<n;i++){
    Device d;all.Item(i,out d);
    try{string id;d.Id(out id);result[id]=Name(d);}finally{Marshal.ReleaseComObject(d);}
   }
  }finally{Marshal.ReleaseComObject(all);}
  return result;
 }
 public bool Status(bool toggle){
  Device d=Current();
  try{
   int state;d.State(out state);if(state!=1)throw new InvalidOperationException();
   Guid iid=typeof(Volume).GUID;object o;d.Activate(ref iid,23,IntPtr.Zero,out o);
   try{
    Volume v=(Volume)o;int value;v.Read(out value);
    if(toggle){
     int target=value==0?1:0;v.Set(target,IntPtr.Zero);v.Read(out value);
     if(value!=target)throw new InvalidOperationException();
    }
    return value!=0;
   }finally{Marshal.ReleaseComObject(o);}
  }finally{Marshal.ReleaseComObject(d);}
 }
}
class Badge:Form {
 [DllImport("user32.dll")]static extern bool SetWindowDisplayAffinity(IntPtr h,uint value);
 [DllImport("user32.dll")]static extern bool GetWindowDisplayAffinity(IntPtr h,out uint value);
 public bool IsExcluded(){uint val;return GetWindowDisplayAffinity(Handle,out val)&&val==17;}
 public bool Exclude(){return SetWindowDisplayAffinity(Handle,17)&&IsExcluded();}
 public void Dismiss(){
  if(Visible)Hide();
  if(IsHandleCreated&&IsExcluded()&&!SetWindowDisplayAffinity(Handle,0))RecreateHandle();
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x080000A0;return p;}}
 public Badge(){ink=Color.FromArgb(255,102,117);
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
  BackColor=Color.FromArgb(32,22,30);Opacity=.97;
  DoubleBuffered=true;
  using(var g=CreateGraphics())scale=g.DpiX/96f;
  SetSize(100);
 }
 float scale;
 public bool Unlocked,dragging;
 public Point? custom {get;set;}
 public Action moved;
 Point anchor;
 [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr h,int i,int value);
 public void Unlock(bool value){
  Unlocked=value;dragging=false;Capture=false;
  int flags=GetWindowLong(Handle,-20);
  SetWindowLong(Handle,-20,value?flags&~32:flags|32);
  Cursor=value?Cursors.SizeAll:Cursors.Default;Invalidate();
 }
 public void SetSize(int percent){
  float s=scale*percent/100f;
  int w=(int)Math.Round((iconOnly?42:144)*s),h=(int)Math.Round(42*s);
  Size=new Size(w,h);
  using(var path=new GraphicsPath()){
   path.AddArc(0,0,h,h,90,180);path.AddArc(w-h,0,h,h,-90,180);path.CloseFigure();
   var old=Region;Region=new Region(path);if(old!=null)old.Dispose();
  }
  Invalidate();
 }
 Point ClampToScreen(Point p){
  Rectangle r=Screen.FromRectangle(new Rectangle(p,Size)).Bounds;
  return new Point(Math.Max(r.Left,Math.Min(r.Right-Width,p.X)),Math.Max(r.Top,Math.Min(r.Bottom-Height,p.Y)));
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(Unlocked&&e.Button==MouseButtons.Left){
   anchor=e.Location;dragging=true;Capture=true;
  }
  base.OnMouseDown(e);
 }
 protected override void OnMouseMove(MouseEventArgs e){
  if(dragging){var p=Cursor.Position;Location=new Point(p.X-anchor.X,p.Y-anchor.Y);}
  base.OnMouseMove(e);
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  if(dragging&&!Capture){dragging=false;Location=ClampToScreen(Location);custom=Location;if(moved!=null)moved();}
  base.OnMouseCaptureChanged(e);
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(dragging)Capture=false;
  base.OnMouseUp(e);
 }

 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr h,int index);
 int refresh;
 public void Present(int corner){
  if(!dragging)Place(corner);
  bool first=!Visible;
  if(first)Show();
  if(first || !IsWindowVisible(Handle) || (GetWindowLong(Handle,-20)&8)==0 || ++refresh>=3){
   refresh=0;
   SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x0053);
   if(first)Refresh();
  }
 }
 public void Place(int corner){
  if(custom.HasValue){Location=ClampToScreen(custom.Value);return;}
  var r=Screen.PrimaryScreen.Bounds;
  Location=new Point(corner%2==0?r.Right-Width-6:r.Left+6,r.Bottom-6-Height);
 }
 public bool iconOnly {get;set;}
 public Color ink {get;set;}
 public int transparency {get;set;}
 public void StyleBadge(int percent){
  TransparencyKey=ink.ToArgb()==Color.FromArgb(1,2,3).ToArgb()?Color.FromArgb(2,3,4):Color.FromArgb(1,2,3);
  Opacity=(100-transparency)/100.0;
  SetSize(percent);
  Unlock(Unlocked);
 }
 static void MicShape(Graphics g,Pen p){
  p.StartCap=p.EndCap=LineCap.Round;
  g.DrawArc(p,16,5,10,10,180,180);
  g.DrawLine(p,26,10,26,19);
  g.DrawLine(p,16,10,16,19);
  g.DrawArc(p,16,14,10,10,0,180);
  g.DrawArc(p,10,9,22,22,0,180);
  g.DrawLine(p,21,31,21,36);
  g.DrawLine(p,15,36,27,36);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;
  bool bare=iconOnly&&!Unlocked;
  g.Clear(bare?TransparencyKey:BackColor);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  g.ScaleTransform(Width/(iconOnly?42f:144f),Height/42f);
  if(Unlocked)using(var edge=new Pen(Color.FromArgb(136,166,255),1.5f))g.DrawEllipse(edge,1,1,40,40);
  var saved=g.Save();
  if(!iconOnly){g.TranslateTransform(6,5);g.ScaleTransform(.76f,.76f);}
  Color outline=bare?Color.FromArgb(16,18,22):BackColor;
  using(var p=new Pen(ink,3.2f))using(var border=new Pen(outline,5.6f)){
   MicShape(g,border);MicShape(g,p);
   border.Width=6.6f;g.DrawLine(border,7,7,35,35);g.DrawLine(p,7,7,35,35);
  }
  g.Restore(saved);
  if(!iconOnly)using(var f=new Font("Segoe UI",13,FontStyle.Bold,GraphicsUnit.Pixel)){
   using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
    g.DrawString("МИКР. ВЫКЛ",f,Brushes.White,new RectangleF(38,0,98,42),fmt);
  }
 }
}

class Ui {
 public static Color bg=Color.FromArgb(18,21,29),panel=Color.FromArgb(30,35,47),soft=Color.FromArgb(47,54,71),muted=Color.FromArgb(170,181,201),accent=Color.FromArgb(79,99,222),green=Color.FromArgb(95,224,177),red=Color.FromArgb(255,121,139);
 public static Font F(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 public static void Round(Graphics g,Color c,int x,int y,int w,int h,int r){
  using(var path=new GraphicsPath())using(var brush=new SolidBrush(c)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   int d=r*2;
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);
   path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();g.FillPath(brush,path);
  }
 }
 public class Btn:Button {
  public Color fill=soft,dot=Color.Empty;
  bool hover;
  public Btn(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;ForeColor=Color.White;Font=F(14,true);DoubleBuffered=true;}
  protected override void OnMouseEnter(EventArgs e){hover=true;base.OnMouseEnter(e);Invalidate();}
  protected override void OnMouseLeave(EventArgs e){hover=false;base.OnMouseLeave(e);Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.Clear(bg);
   Round(e.Graphics,hover?ControlPaint.Light(fill,.18f):fill,0,0,Width-1,Height-1,8);
   if(!dot.IsEmpty)using(var brush=new SolidBrush(dot))e.Graphics.FillEllipse(brush,14,Height/2-8,16,16);
   TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Enabled?ForeColor:muted,TextFormatFlags.HorizontalCenter|(Text.Contains("\n")?TextFormatFlags.WordBreak:TextFormatFlags.SingleLine)|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,Rectangle.Inflate(ClientRectangle,-4,-4));
  }
 }
 public class Switch:CheckBox {
  public Switch(){Cursor=Cursors.Hand;ForeColor=Color.White;Font=F(15);DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.Clear(bg);
   int y=(Height-24)/2;
   Round(e.Graphics,Checked?accent:soft,Width-44,y,44,24,12);
   e.Graphics.FillEllipse(Brushes.White,Width-(Checked?21:41),y+3,18,18);
   TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextFormatFlags.Left|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter);
   if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(e.Graphics,ClientRectangle);
  }
  protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
 }
 public class Slider:Control {
  public int percent=100,min=50,max=300;
  public Action changed;
  public Slider(){Cursor=Cursors.Hand;DoubleBuffered=true;TabStop=true;AccessibleName="Размер индикатора";}
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.Clear(bg);
   int x=10+(Width-20)*(percent-min)/(max-min),y=Height/2;
   Round(e.Graphics,soft,6,y-3,Width-12,6,3);
   Round(e.Graphics,accent,4,y-3,x-4,6,3);
   e.Graphics.FillEllipse(Focused?Brushes.LightSteelBlue:Brushes.White,x-9,y-9,18,18);
  }
  public void Set(int v){percent=Math.Max(min,Math.Min(max,v));Invalidate();if(changed!=null)changed();}
  void Slide(int x){Set(min+5*(int)Math.Round((max-min)/5.0*(x-10)/(Width-20)));}
  protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;Slide(e.X);}}
  protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)Slide(e.X);}
  protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
  protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||base.IsInputKey(k);}
  protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)Set(percent+(e.KeyCode==Keys.Left?-5:5));}
 }
}
partial class App:ApplicationContext {
 RawShift raw;
 [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
 delegate IntPtr Hook(int code,IntPtr msg,IntPtr data);
 [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int type,Hook proc,IntPtr mod,uint thread);
 [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr h,int code,IntPtr msg,IntPtr data);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("kernel32.dll")]static extern IntPtr GetModuleHandle(string name);
 Hook keyboard,mouse;
 IntPtr kh,mh;
 Form picker;
 bool choosing;
 class Binding {
  public bool held,alone;
  public void Reset(){held=alone=false;}
  public static Keys Mod(Keys k){
   switch(k){
    case Keys.LShiftKey:case Keys.RShiftKey:return Keys.Shift;
    case Keys.LControlKey:case Keys.RControlKey:return Keys.Control;
    case Keys.LMenu:case Keys.RMenu:return Keys.Alt;
    case Keys.LWin:case Keys.RWin:return Keys.LWin;
    default:return Keys.None;
   }
  }
  public bool Match(Keys target,Keys k,bool down,Keys mods){
   Keys main=target&Keys.KeyCode;
   if(main!=k){if(down)alone=false;return false;}
   if(main==Keys.RShiftKey){
    bool fireNow=down&&!held;
    held=down;
    return fireNow;
   }
   bool modifier=Mod(k)!=Keys.None;
   if(!down){
    bool fire=held&&alone&&modifier;
    Reset();return fire;
   }
   if(held)return false;
   held=true;alone=mods==Keys.None;
   return !modifier && (target&Keys.Modifiers)==mods;
  }
 }
 Binding binding=new Binding();
 Keys pending;
 static Keys Mods(){
  Keys m=Keys.None;
  if(GetAsyncKeyState(16)<0)m|=Keys.Shift;
  if(GetAsyncKeyState(17)<0)m|=Keys.Control;
  if(GetAsyncKeyState(18)<0)m|=Keys.Alt;
  return m;
 }
 void Input(Keys k,bool down){
  if(editing){
   if(choosing||picker==null||Form.ActiveForm!=picker)return;
   if(Binding.Mod(k)!=Keys.None){
    if(down){pending=k;return;}
    if(pending!=k)return;
   }else{
    if(!down)return;
    k|=Mods();
   }
   choosing=true;
   picker.BeginInvoke(new Action(delegate{
    if(picker!=null&&!picker.IsDisposed){key=k;Save();picker.Close();}
   }));
   return;
  }
  if(binding.Match(key,k,down,down&&k==(key&Keys.KeyCode)?Mods():Keys.None))
   badge.BeginInvoke(new Action(delegate{if(!editing)RefreshState(true);}));
 }
 IntPtr Keyboard(int code,IntPtr msg,IntPtr data){
  if(code==0){
   Keys k=(Keys)Marshal.ReadInt32(data);
   bool down=(msg.ToInt32()&1)==0;
   bool handledByRaw=!editing&&raw!=null&&raw.Active&&key==Keys.RShiftKey&&k==Keys.RShiftKey;
   if(!handledByRaw&&(editing||k==(key&Keys.KeyCode)||binding.alone))Input(k,down);
  }
  return CallNextHookEx(IntPtr.Zero,code,msg,data);
 }
 IntPtr Mouse(int code,IntPtr msg,IntPtr data){
  if(code==0){
   int m=msg.ToInt32();
   if(m==0x207||m==0x208)Input(Keys.MButton,m==0x207);
   else if(m==0x20b||m==0x20c)Input((Marshal.ReadInt32(data,8)>>16)==1?Keys.XButton1:Keys.XButton2,m==0x20b);
   else if(m==0x201||m==0x204)binding.alone=false;
  }
  return CallNextHookEx(IntPtr.Zero,code,msg,data);
 }
 const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static string RunValue(){
  string file=IsInstalled?(string)Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\"+Preferences,"Original",Application.ExecutablePath):Application.ExecutablePath;
  if(!File.Exists(file))file=Application.ExecutablePath;
  return "\""+file+"\" /tray";
 }
 static bool Startup(){
  if(AdminMode)return AdminStart;
  using(var r=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunPath))
   return r!=null && string.Equals(r.GetValue("MicSwitch") as string,RunValue(),StringComparison.OrdinalIgnoreCase);
 }
 static void SetStartup(bool enable){
  using(var r=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunPath)){
   if(enable)r.SetValue("MicSwitch",RunValue());else r.DeleteValue("MicSwitch",false);
  }
 }
 Mic mic=new Mic();
 Badge badge=new Badge();
 NotifyIcon tray=new NotifyIcon();
 Timer poll=new Timer{Interval=350};
 ToolStripMenuItem status=new ToolStripMenuItem();
 Keys key=Keys.RShiftKey;
 int corner=2;
 bool sound=true,registered,protect,editing;
 string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MicSwitchRU","settings.txt");
 int[] levels={70,70};
 string[] files={"",""};
 SoundPlayer[] tones={Tone(true,70),Tone(false,70)};
 System.Windows.Media.MediaPlayer[] custom=new System.Windows.Media.MediaPlayer[2];
 bool hideGames;
 HashSet<string> extraGames=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 static readonly HashSet<string> known=new HashSet<string>(("cs2 csgo dota2 valorant-win64-shipping fortniteclient-win64-shipping r5apex r5apex_dx12 overwatch leagueoflegends gta5 gta5_enhanced playgtav rdr2 cyberpunk2077 minecraft.windows robloxplayerbeta rocketleague hl2 tf_win64 deadlock pubg tslgame rainbowSix rainbowSix_dx11 rustclient escapesfromtarkov escapefromtarkov eldenring eurotrucks2 witcher3 bg3 bg3_dx11 wow wowclassic genshinimpact starrail warthunder aces warframe.x64 worldoftanks tankswot blitz factorio terraria stardewvalley osu geometrydash brawlhalla cod destiny2 helldivers2 left4dead2 pathofexile pathofexile2 diabloiv war3 dayz_x64 beamng.drive.x64 forzaHorizon5").Split(' '),StringComparer.OrdinalIgnoreCase);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr wnd,out int id);
 [DllImport("shell32.dll")]static extern int SHQueryUserNotificationState(out int state);
 IntPtr lastWindow;
 DateTime nextScan;
 bool lastGame;
 bool InGame(){
  IntPtr h=GetForegroundWindow();
  if(h==IntPtr.Zero||h==main.Handle||h==badge.Handle)return false;
  if(h==lastWindow&&DateTime.UtcNow<nextScan)return lastGame;
  lastWindow=h;nextScan=DateTime.UtcNow.AddSeconds(2);
  lastGame=false;
  try{
   int id;GetWindowThreadProcessId(h,out id);
   using(var proc=System.Diagnostics.Process.GetProcessById(id)){
    string n=proc.ProcessName;
    if(extraGames.Contains(n)||known.Contains(n.Replace(" ",""))||n.EndsWith("-Win64-Shipping",StringComparison.OrdinalIgnoreCase))return lastGame=true;
    if(n.Equals("javaw",StringComparison.OrdinalIgnoreCase)&&proc.MainWindowTitle.IndexOf("minecraft",StringComparison.OrdinalIgnoreCase)>=0)return lastGame=true;
    int state;if(SHQueryUserNotificationState(out state)==0&&state==3)return lastGame=true;
    string path=proc.MainModule.FileName;
    string dir=Path.GetDirectoryName(path);
    lastGame=path.IndexOf(@"\steamapps\common\",StringComparison.OrdinalIgnoreCase)>=0
     ||path.IndexOf(@"\XboxGames\",StringComparison.OrdinalIgnoreCase)>=0
     ||path.IndexOf(@"\GOG Games\",StringComparison.OrdinalIgnoreCase)>=0
     ||File.Exists(Path.Combine(dir,"UnityPlayer.dll"));
   }
  }catch{}
  return lastGame;
 }
 int[] source={0,0};
 string teamFolder="";
 const string MissingTeam="TeamSpeak не найден. Укажите путь к папке клиента или скачайте TeamSpeak.";
 static string ResolveTeam(string root){
  if(string.IsNullOrWhiteSpace(root))return "";
  try{
   if(File.Exists(Path.Combine(root,"ts3client_win64.exe"))||File.Exists(Path.Combine(root,"ts3client_win32.exe"))||File.Exists(Path.Combine(root,"TeamSpeak.exe"))){
    foreach(string sub in new[]{@"sound\default",@"html\client_ui\sound\default"}){
     string folder=Path.Combine(root,sub);
     if(File.Exists(Path.Combine(folder,"mic_muted.wav"))&&File.Exists(Path.Combine(folder,"mic_activated.wav")))return folder;
    }
   }
  }catch{}
  return "";
 }
 string FindTeam(){
  string path=ResolveTeam(teamFolder);
  if(path!="")return path;
  foreach(string baseDir in new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs")}){
   if(string.IsNullOrWhiteSpace(baseDir))continue;
   foreach(string name in new[]{"TeamSpeak 3 Client","TeamSpeak","TeamSpeak 3"}){
    path=ResolveTeam(Path.Combine(baseDir,name));if(path!="")return path;
   }
  }
  return "";
 }
 bool LocateTeam(Form parent){
  using(var f=new Dashboard{Text="MicSwitch  ·  TeamSpeak",Icon=main.Icon,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Ui.bg,ForeColor=Color.White,ClientSize=new Size(494,158)}){
   var msg=new Label{Text=MissingTeam,Font=Ui.F(16,true),Bounds=new Rectangle(20,18,458,72)};
   var browse=new Ui.Btn{Text="Указать путь",Bounds=new Rectangle(20,98,155,40),fill=Ui.accent};
   var get=new Ui.Btn{Text="Скачать TeamSpeak",Bounds=new Rectangle(184,98,180,40)};
   var cancel=new Ui.Btn{Text="Отмена",Bounds=new Rectangle(373,98,100,40),DialogResult=DialogResult.Cancel};
   browse.Click+=delegate{
    using(var d=new FolderBrowserDialog{Description="Выберите папку с TeamSpeak.exe или ts3client_win64.exe",ShowNewFolderButton=false}){
     if(d.ShowDialog(f)!=DialogResult.OK)return;
     if(ResolveTeam(d.SelectedPath)==""){msg.Text="В этой папке нет клиента TeamSpeak или его стандартных звуков. Выберите папку установки.";return;}
     teamFolder=d.SelectedPath;Save();
     for(int j=0;j<2;j++)if(source[j]==1)LoadClip(j);
     f.DialogResult=DialogResult.OK;
    }
   };
   get.Click+=delegate{try{System.Diagnostics.Process.Start("https://www.teamspeak.com/en/downloads/");}catch{msg.Text="https://www.teamspeak.com/en/downloads/";}};
   f.Controls.AddRange(new Control[]{msg,browse,get,cancel});f.CancelButton=cancel;
   return f.ShowDialog(parent)==DialogResult.OK;
  }
 }
 void PickProcess(){
  using(var f=new Dashboard{Text="Мои игры  ·  Запущенные процессы",Icon=main.Icon,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Ui.bg,ForeColor=Color.White,ClientSize=new Size(508,518),AutoScaleMode=AutoScaleMode.None}){
   var title=new Label{Text="Поиск по имени процесса",Font=Ui.F(15,true),Bounds=new Rectangle(20,16,430,26)};
   var search=new TextBox{Font=Ui.F(17),Bounds=new Rectangle(22,47,322,30),BackColor=Ui.soft,ForeColor=Color.White,BorderStyle=BorderStyle.FixedSingle};
   var refresh=new Ui.Btn{Text="Обновить",Bounds=new Rectangle(356,43,130,35)};
   var items=new ListBox{Bounds=new Rectangle(22,91,464,314),IntegralHeight=false,BackColor=Ui.panel,ForeColor=Color.White,BorderStyle=BorderStyle.None,Font=Ui.F(16),HorizontalScrollbar=true};
   var tip=new Label{Bounds=new Rectangle(20,415,470,30),ForeColor=Ui.muted,Font=Ui.F(14)};
   var add=new Ui.Btn{Text="Добавить",Bounds=new Rectangle(326,454,160,42),fill=Ui.accent};
   var cancel=new Ui.Btn{Text="Отмена",Bounds=new Rectangle(22,454,140,42),DialogResult=DialogResult.Cancel};
   var names=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
   Action update=delegate{
    string selected=items.SelectedItem as string;
    bool exists=selected!=null&&extraGames.Contains(Path.GetFileNameWithoutExtension(selected));
    add.Enabled=selected!=null&&!exists;
    tip.Text=exists?"Этот процесс уже добавлен.":items.Items.Count==0?"Совпадений нет.":"Сначала показаны процессы с открытым окном.";
   };
   Action filter=delegate{
    string prev=items.SelectedItem as string;
    items.BeginUpdate();items.Items.Clear();
    foreach(var p in names.OrderByDescending(x=>x.Value).ThenBy(x=>x.Key,StringComparer.OrdinalIgnoreCase)){
     string file=p.Key+".exe";
     if(file.IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0)items.Items.Add(file);
    }
    if(prev!=null&&items.Items.Contains(prev))items.SelectedItem=prev;
    else if(items.Items.Count>0)items.SelectedIndex=0;
    items.EndUpdate();update();
   };
   Action scan=delegate{
    names.Clear();
    using(var me=System.Diagnostics.Process.GetCurrentProcess()){
     foreach(var p in System.Diagnostics.Process.GetProcesses()){
      using(p)try{
       if(p.Id==me.Id||p.Id<=4)continue;
       string name=p.ProcessName;
       if(!names.ContainsKey(name))names.Add(name,false);
       if(p.MainWindowHandle!=IntPtr.Zero)names[name]=true;
      }catch{}
     }
    }
    filter();
   };
   items.SelectedIndexChanged+=delegate{update();};
   search.TextChanged+=delegate{filter();};
   refresh.Click+=delegate{scan();};
   add.Click+=delegate{
    if(items.SelectedItem==null)return;
    extraGames.Add(Path.GetFileNameWithoutExtension((string)items.SelectedItem));
    nextScan=DateTime.MinValue;Save();f.DialogResult=DialogResult.OK;
   };
   items.DoubleClick+=delegate{if(add.Enabled)add.PerformClick();};
   f.Controls.AddRange(new Control[]{title,search,refresh,items,tip,add,cancel});
   f.CancelButton=cancel;f.AcceptButton=add;
   float scale=main.ClientSize.Width/542f;
   if(Math.Abs(scale-1)>.01){f.Scale(new SizeF(scale,scale));foreach(Control c in f.Controls)c.Font=Ui.F(c.Font.Size*scale,c.Font.Bold);}
   int dark=1;DwmSetWindowAttribute(f.Handle,20,ref dark,4);
   scan();f.ShowDialog(main);
  }
 }
 void GameMenu(Control button){
  var list=new ContextMenuStrip{Font=Ui.F(15)};
  list.Items.Add("Выбрать запущенный процесс…",null,delegate{PickProcess();});
  list.Items.Add("Добавить игру (.exe)…",null,delegate{
   using(var dialog=new OpenFileDialog{Title="Выберите файл игры",Filter="Приложение Windows|*.exe"}){
    if(dialog.ShowDialog(main)!=DialogResult.OK)return;
    extraGames.Add(Path.GetFileNameWithoutExtension(dialog.FileName));nextScan=DateTime.MinValue;Save();
   }
  });
  foreach(string name in extraGames){
   string game=name;
   list.Items.Add("Убрать  ·  "+game.Replace("&","&&"),null,delegate{extraGames.Remove(game);nextScan=DateTime.MinValue;Save();});
  }
  list.Closed+=delegate{main.BeginInvoke(new Action(list.Dispose));};list.Show(button,new Point(0,button.Height));
 }
 void StopAudio(){
  foreach(var p in custom)if(p!=null)p.Stop();
  tones[0].Stop();
 }
 void LoadClip(int i){
  if(custom[i]!=null){custom[i].Close();custom[i]=null;}
  Gain(i,levels[i]);
  if(source[i]==0)return;
  string clip=files[i];
  if(source[i]==1){
   var dir=FindTeam();
   if(dir==""){Info(MissingTeam);return;}
   clip=Path.Combine(dir,i==0?"mic_muted.wav":"mic_activated.wav");
  }
  try{
   if(!File.Exists(clip))throw new IOException();
   var player=new System.Windows.Media.MediaPlayer();
   custom[i]=player;
   player.MediaFailed+=(s,e)=>{
    if(custom[i]!=player)return;
    custom[i]=null;player.Close();
    Info("Не удалось открыть "+Path.GetFileName(clip)+". Используется стандартный звук.");
   };
   player.Open(new Uri(clip,UriKind.Absolute));player.Volume=levels[i]/100.0;
  }catch{custom[i]=null;Info("Файл недоступен. Используется стандартный звук.");}
 }
 void PlayClip(int i){
  try{
   StopAudio();
   if(levels[i]==0)return;
   if(source[i]==1){
    string dir=FindTeam();
    if(dir==""){if(custom[i]!=null){custom[i].Close();custom[i]=null;Info(MissingTeam);}}
    else if(custom[i]==null)LoadClip(i);
   }
   var player=custom[i];
   if(player==null)tones[i].Play();
   else{player.Volume=levels[i]/100.0;player.Position=TimeSpan.Zero;player.Play();}
  }catch{Info("Не удалось воспроизвести звук.");}
 }
 void Gain(int i,int level){
  levels[i]=level;
  var old=tones[i];tones[i]=Tone(i==0,level);old.Dispose();
  if(custom[i]!=null)custom[i].Volume=level/100.0;
 }
 void AudioRow(Form f,int i,int y){
  var title=new Label{Text=i==0?"Мут":"Размут",Font=Ui.F(19,true),Bounds=new Rectangle(22,y,200,30)};
  var value=new Label{Text=levels[i]+" %",Font=Ui.F(15,true),Bounds=new Rectangle(440,y+34,68,36),TextAlign=ContentAlignment.MiddleCenter};
  var gain=new Ui.Slider{min=0,max=100,percent=levels[i],Bounds=new Rectangle(20,y+34,410,36),AccessibleName="Громкость · "+title.Text};
  gain.changed=delegate{Gain(i,gain.percent);value.Text=gain.percent+" %";Save();};
  var standard=new Ui.Btn{Text="1  Стандартный",Bounds=new Rectangle(22,y+76,157,38)};
  var team=new Ui.Btn{Text="2  TeamSpeak",Bounds=new Rectangle(186,y+76,157,38)};
  var own=new Ui.Btn{Text="3  Свой",Bounds=new Rectangle(350,y+76,154,38)};
  var choose=new Ui.Btn{Bounds=new Rectangle(22,y+122,482,34)};
  var buttons=new[]{standard,team,own};
  Action label=delegate{
   for(int j=0;j<3;j++){buttons[j].fill=source[i]==j?Ui.accent:Ui.soft;buttons[j].Invalidate();}
   choose.Text=files[i]==""?"Выбрать свой файл…":"Изменить файл  ·  "+Path.GetFileName(files[i]);
  };
  Action<int> set=mode=>{
   StopAudio();source[i]=mode;LoadClip(i);Save();label();
  };
  label();
  choose.Click+=delegate{
   using(var d=new OpenFileDialog{Title=title.Text+" · Выбор звука",Filter="Звуки|*.wav;*.mp3;*.m4a;*.wma;*.aac|WAV|*.wav|MP3|*.mp3"}){
    if(d.ShowDialog(f)!=DialogResult.OK)return;
    try{ImportSound(i,d.FileName,true);label();}
    catch(Exception ex){MessageBox.Show(f,"Не удалось сохранить звук. "+ex.Message,"MicSwitch");}
   }
  };
  standard.Click+=delegate{set(0);};
  team.Click+=delegate{if(FindTeam()!=""||LocateTeam(f))set(1);};
  own.Click+=delegate{if(!File.Exists(files[i]))choose.PerformClick();else set(2);};
  var preview=new Ui.Btn{Text="Прослушать",Bounds=new Rectangle(350,y-4,154,34),fill=Ui.accent};
  preview.Click+=delegate{if(source[i]==1&&FindTeam()==""&&!LocateTeam(f))return;PlayClip(i);};
  f.Controls.AddRange(new Control[]{title,value,gain,choose,standard,team,own,preview});
 }
 void AudioPanel(){
  using(var f=new Dashboard{Text="MicSwitch  ·  Звуки",Icon=main.Icon,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Ui.bg,ForeColor=Color.White,ClientSize=new Size(526,474),AutoScaleMode=AutoScaleMode.None}){
   AudioRow(f,0,24);AudioRow(f,1,208);
   var stop=new Ui.Btn{Text="Остановить",Bounds=new Rectangle(22,418,145,36)};
   stop.Click+=delegate{StopAudio();};
   var done=new Ui.Btn{Text="Готово",Bounds=new Rectangle(350,418,154,36),DialogResult=DialogResult.OK,fill=Ui.accent};
   f.Controls.AddRange(new Control[]{stop,done,new Label{Text="TeamSpeak требует установленного клиента. Свои звуки копируются.",Bounds=new Rectangle(22,379,490,28),Font=Ui.F(13),ForeColor=Ui.muted}});
   f.CancelButton=done;
   float scale=main.ClientSize.Width/542f;
   if(Math.Abs(scale-1)>.01){f.Scale(new SizeF(scale,scale));foreach(Control c in f.Controls)c.Font=Ui.F(c.Font.Size*scale,c.Font.Bold);}
   int dark=1;DwmSetWindowAttribute(f.Handle,20,ref dark,4);
   f.ShowDialog(main);StopAudio();
  }
 }

 static SoundPlayer Tone(bool down,int volume){
  var stream=new MemoryStream();var w=new BinaryWriter(stream);
  const int rate=44100,n=7938;
  w.Write(0x46464952);w.Write(36+2*n);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(2*rate);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(n*2);
  double phase=0;
  for(int i=0;i<n;i++){
   double t=(double)i/n;
   phase+=2*Math.PI*(390+430*(down?1-t:t))/rate;
   w.Write((short)(5300*volume/70.0*Math.Sin(phase)*Math.Sin(Math.PI*t)));
  }
  stream.Position=0;var player=new SoundPlayer(stream);player.Load();return player;
 }
 string SoundFolder(int i){
  return Path.Combine(Path.GetDirectoryName(config),"Sounds",i==0?"Mute":"Unmute");
 }
 bool ManagedSound(int i,string path){
  if(string.IsNullOrEmpty(path))return false;
  var parent=Path.GetDirectoryName(Path.GetFullPath(path));
  Guid id;
  return Guid.TryParseExact(Path.GetFileName(parent),"N",out id)&&
   string.Equals(Path.GetDirectoryName(parent),SoundFolder(i),StringComparison.OrdinalIgnoreCase);
 }
 void ImportSound(int i,string original,bool select){
  string previous=files[i];int mode=source[i];
  string dir=Path.Combine(SoundFolder(i),Guid.NewGuid().ToString("N"));
  string path=Path.Combine(dir,Path.GetFileName(original));
  Directory.CreateDirectory(dir);
  try{
   File.Copy(original,path,false);
   files[i]=path;
   if(select)source[i]=2;
   WriteSettings();
  }catch{
   files[i]=previous;source[i]=mode;
   try{File.Delete(path);Directory.Delete(dir);}catch{}
   throw;
  }
  if(select){StopAudio();LoadClip(i);}
  try{
   if(ManagedSound(i,previous)&&!string.Equals(previous,files[1-i],StringComparison.OrdinalIgnoreCase)
     &&!string.Equals(previous,original,StringComparison.OrdinalIgnoreCase)){
    File.Delete(previous);Directory.Delete(Path.GetDirectoryName(previous));
   }
  }catch{}
 }
 void Save(){
  try{WriteSettings();}catch{Info("Не удалось сохранить настройки.");}
 }
 void WriteSettings(){
  Directory.CreateDirectory(Path.GetDirectoryName(config));
  string temp=config+".new";
  File.WriteAllLines(temp,new[]{((int)key).ToString(),corner.ToString(),sound.ToString(),mic.selected,percent.ToString(),badge.custom.HasValue?badge.custom.Value.X.ToString():"",badge.custom.HasValue?badge.custom.Value.Y.ToString():"",badge.iconOnly.ToString(),badge.ink.ToArgb().ToString(),badge.transparency.ToString(),levels[0].ToString(),levels[1].ToString(),files[0],files[1],hideGames.ToString(),string.Join("|",extraGames),source[0].ToString(),source[1].ToString(),teamFolder,(indicator==IndicatorMode.Tray).ToString(),indicator.ToString()});
  if(File.Exists(config))File.Replace(temp,config,null);else File.Move(temp,config);
 }
 void Info(string message){tray.ShowBalloonTip(3500,"MicSwitch",message,ToolTipIcon.Info);}
 string LabelKey(){
  switch(key){
   case Keys.RShiftKey:return "Правый Shift";case Keys.LShiftKey:return "Левый Shift";
   case Keys.RControlKey:return "Правый Ctrl";case Keys.LControlKey:return "Левый Ctrl";
   case Keys.RMenu:return "Правый Alt";case Keys.LMenu:return "Левый Alt";
   case Keys.RWin:return "Правый Win";case Keys.LWin:return "Левый Win";
   case Keys.MButton:return "Колесо мыши";case Keys.XButton1:return "Мышь 4";case Keys.XButton2:return "Мышь 5";
  }
  return new KeysConverter().ConvertToString(key);
 }
 void UpdateKey(){keyBtn.Text=LabelKey();}
 void Edit(){
  if(editing)return;
  editing=true;choosing=false;pending=Keys.None;binding.Reset();
  using(var f=new Form{Text="MicSwitch  ·  "+LabelKey(),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(500,170),MinimizeBox=false,MaximizeBox=false,TopMost=true}){
   picker=f;
   var l=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Font=new Font("Segoe UI",10),Text="Нажмите клавишу или сочетание Ctrl, Alt, Shift + клавиша.\nДля отдельного Shift, Ctrl, Alt или Win нажмите и отпустите его.\nМожно нажать колесо или боковую кнопку мыши.\n\nДля отмены закройте окно крестиком."};
   f.Controls.Add(l);f.ShowDialog();picker=null;
  }
  editing=false;binding.Reset();UpdateKey();RefreshState(false);
 }
 void RefreshState(bool toggle){
  bool mute;
  try{mute=mic.Status(toggle);}
  catch{
   DisplayBadge(false);state.Text="Нет микрофона";state.ForeColor=Ui.muted;toggleBtn.Text="Проверить";toggleBtn.Enabled=false;status.Text="Микрофон недоступен";tray.Text="MicSwitch · Нет связи с микрофоном";
   if(toggle)Info("Не удалось переключить звук. Проверьте выбор микрофона в меню.");
   return;
  }
  state.Text=mute?"Микрофон выключен":"Микрофон включён";state.ForeColor=mute?Ui.red:Ui.green;
  toggleBtn.Enabled=true;toggleBtn.Text=mute?"Включить":"Выключить";
  status.Text=mute?"Включить микрофон":"Отключить микрофон";
  string title="MicSwitch · "+(mute?"Выкл":"Вкл")+" · "+(registered?LabelKey():"Нет бинда");
  tray.Text=title.Substring(0,Math.Min(63,title.Length));
  DisplayBadge(mute);
  if(toggle&&sound)PlayClip(mute?0:1);
 }
 class Dashboard:Form {public Dashboard(){DoubleBuffered=true;}}
 Form main=new Dashboard();
 Ui.Btn colorBtn;
 Ui.Switch iconCheck;
 Ui.Slider fade;
 void Snap(int index){
  corner=index;badge.custom=null;
  if(badge.Unlocked)Mode(false);
  ApplyStyle();
 }
 void ApplyStyle(){
  colorBtn.dot=badge.ink;colorBtn.Invalidate();
  badge.StyleBadge(percent);
  previewUntil=DateTime.UtcNow.AddSeconds(2);Save();RefreshState(false);
 }
 Ui.Btn toggleBtn,keyBtn,deviceBtn,moveBtn;
 Label state,hint,percentLabel;
 Ui.Slider slider;
 Ui.Switch audioSwitch,autoSwitch;
 int percent=100;
 bool quitting;
 DateTime previewUntil;
 static System.Threading.EventWaitHandle open;
 static bool background;
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int length);
 T Put<T>(T c,int x,int y,int w,int h) where T:Control{
  c.Bounds=new Rectangle(x,y,w,h);main.Controls.Add(c);return c;
 }
 Label TextAt(string text,int x,int y,int w,int h,int size,bool bold,Color color){
  return Put(new Label{Text=text,ForeColor=color,Font=Ui.F(size,bold),BackColor=Ui.bg,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false},x,y,w,h);
 }
 Ui.Btn ButtonAt(string name,int x,int y,int w,int h,Action click){
  var b=Put(new Ui.Btn{Text=name},x,y,w,h);b.Click+=delegate{click();};return b;
 }
 void DeviceName(){
  try{
   Device d=mic.Current();try{deviceBtn.Text=(mic.selected==""?"По умолчанию  ·  ":"")+mic.Name(d);}finally{Marshal.ReleaseComObject(d);}
  }catch{deviceBtn.Text="Выбрать микрофон";}
 }
 void DevicesMenu(){
  var list=new ContextMenuStrip{Font=Ui.F(15)};
  Action<string,string> add=(id,name)=>{
   var item=new ToolStripMenuItem(name.Replace("&","&&")){Checked=mic.selected==id};
   item.Click+=delegate{mic.selected=id;Save();DeviceName();RefreshState(false);};
   list.Items.Add(item);
  };
  add("","По умолчанию в Windows");
  try{foreach(var pair in mic.Inputs())add(pair.Key,pair.Value);}catch{list.Items.Add("Ошибка списка устройств").Enabled=false;}
  list.Closed+=delegate{main.BeginInvoke(new Action(list.Dispose));};
  list.Show(deviceBtn,new Point(0,deviceBtn.Height));
 }
 void Mode(bool edit){
  badge.Unlock(edit);previewUntil=DateTime.MinValue;
  moveBtn.Text=edit?"Готово":"Переместить";
  moveBtn.fill=edit?Ui.accent:Ui.soft;moveBtn.Invalidate();
  moveBtn.Enabled=indicator!=IndicatorMode.Tray;
  hint.Text=indicator==IndicatorMode.Tray?"При муте значок в трее станет красным.":!protect?"Windows не подтвердила защиту захвата.":edit?"Перетащите значок и нажмите «Готово» или Esc.":indicator==IndicatorMode.Nvidia?"Значок поверх окон может попасть в запись экрана.":"В этом режиме запись экрана через NVIDIA может не работать.";
  RefreshState(false);
 }
 enum IndicatorMode { OBS, Nvidia, Tray }
 IndicatorMode indicator;
 Ui.Btn[] modes=new Ui.Btn[3];
 void SelectIndicator(IndicatorMode next,bool save){
  badge.Dismiss();
  indicator=next;
  protect=true;
  for(int i=0;i<modes.Length;i++){
   modes[i].fill=i==(int)next?Ui.accent:Ui.soft;
   modes[i].Invalidate();
  }
  Mode(false);
  if(save){
   Save();
   if(next!=IndicatorMode.Tray){previewUntil=DateTime.UtcNow.AddSeconds(2);RefreshState(false);}
  }
 }

 Icon normalTray,mutedTray;
 [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
 static Icon MakeMutedIcon(){
  using(var bitmap=new Bitmap(32,32))
  using(var g=Graphics.FromImage(bitmap))
  using(var pen=new Pen(Color.White,2.5f)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.FillEllipse(Brushes.Crimson,0,0,32,32);
   pen.StartCap=pen.EndCap=LineCap.Round;
   g.DrawArc(pen,13,5,6,6,180,180);g.DrawLine(pen,19,8,19,13);
   g.DrawArc(pen,9,7,14,14,52,128);g.DrawLine(pen,16,21,16,25);
   g.DrawLine(pen,12,25,20,25);g.DrawLine(pen,7,7,25,25);
   IntPtr h=bitmap.GetHicon();
   try{using(var icon=Icon.FromHandle(h))return (Icon)icon.Clone();}finally{DestroyIcon(h);}
  }
 }
 void DisplayBadge(bool muted){
  var icon=muted?mutedTray:normalTray;
  if(tray.Icon!=icon)tray.Icon=icon;
  bool show=indicator!=IndicatorMode.Tray&&(muted||badge.Unlocked||DateTime.UtcNow<previewUntil)&&!(hideGames&&InGame());
  if(!show){
   badge.Dismiss();
   return;
  }
  if(indicator==IndicatorMode.Nvidia&&badge.IsExcluded())badge.Dismiss();
  if(indicator==IndicatorMode.OBS&&(!badge.Visible||!badge.IsExcluded())){
   protect=badge.Exclude();
   if(!protect){
    badge.Dismiss();
    hint.Text="Windows не подтвердила защиту захвата. Индикатор скрыт.";
    return;
   }
  }
  badge.Present(corner);
 }
 void ShowMain(){
  if(!main.Visible)main.Show();
  main.WindowState=FormWindowState.Normal;main.BringToFront();main.Activate();DeviceName();
 }
 void Build(){
  main.Text=Elevated?"MicSwitch · Администратор":"MicSwitch";main.Icon=tray.Icon;main.StartPosition=FormStartPosition.CenterScreen;
  main.FormBorderStyle=FormBorderStyle.FixedSingle;main.MaximizeBox=false;
  main.AutoScaleMode=AutoScaleMode.None;main.ClientSize=new Size(542,794);main.BackColor=Ui.bg;
  main.Font=Ui.F(14);main.ForeColor=Color.White;
  main.SuspendLayout();
  TextAt("MicSwitch",25,16,158,42,28,true,Color.White);
  TextAt("v"+VersionText,186,21,100,34,15,false,Ui.muted);
  ButtonAt("Скрыть в трей",365,21,151,34,delegate{main.Hide();});
  state=TextAt("",25,80,285,42,21,true,Color.White);
  toggleBtn=ButtonAt("",313,79,203,44,delegate{RefreshState(true);});toggleBtn.fill=Ui.accent;
  TextAt("Устройство ввода",25,142,480,24,14,false,Ui.muted);
  deviceBtn=ButtonAt("",26,172,439,40,DevicesMenu);
  ButtonAt("▼",470,172,46,40,DevicesMenu);
  TextAt("Горячая клавиша",25,226,245,40,15,false,Color.White);
  keyBtn=ButtonAt(LabelKey(),280,226,236,40,Edit);
  Put(new Panel{BackColor=Ui.soft},26,286,490,1);

  hint=TextAt("",25,343,492,24,14,false,Ui.muted);
  TextAt("Размер",25,366,140,36,15,false,Color.White);
  slider=Put(new Ui.Slider{percent=percent},166,366,269,36);
  percentLabel=TextAt(percent+" %",448,366,75,36,15,true,Color.White);
  TextAt("Прозрачность",25,404,140,36,15,false,Color.White);
  fade=Put(new Ui.Slider{percent=badge.transparency,min=0,max=90,AccessibleName="Прозрачность"},166,404,269,36);
  var fadeLabel=TextAt(badge.transparency+" %",448,404,75,36,15,true,Color.White);
  iconCheck=Put(new Ui.Switch{Text="Только значок",Checked=badge.iconOnly},26,448,227,36);
  var color=ButtonAt("Цвет значка",271,448,245,36,delegate{
   using(var dialog=new ColorDialog{FullOpen=true,Color=badge.ink,AnyColor=true}){
    if(dialog.ShowDialog(main)==DialogResult.OK){badge.ink=dialog.Color;ApplyStyle();}
   }
  });
  color.dot=badge.ink;
  colorBtn=color;
  slider.changed=delegate{percent=slider.percent;percentLabel.Text=percent+" %";ApplyStyle();};
  fade.changed=delegate{badge.transparency=fade.percent;fadeLabel.Text=fade.percent+" %";ApplyStyle();};
  iconCheck.CheckedChanged+=delegate{badge.iconOnly=iconCheck.Checked;ApplyStyle();};
  moveBtn=ButtonAt("Переместить",26,497,227,39,delegate{Mode(!badge.Unlocked);});
  ButtonAt("Слева внизу",271,497,119,39,delegate{Snap(3);});
  ButtonAt("Справа внизу",396,497,120,39,delegate{Snap(2);});
  moveBtn.Enabled=slider.Enabled=protect;
  Put(new Panel{BackColor=Ui.soft},26,554,490,1);
  audioSwitch=Put(new Ui.Switch{Text="Звуки переключения",Checked=sound},26,564,320,36);
  audioSwitch.CheckedChanged+=delegate{sound=audioSwitch.Checked;if(!sound)StopAudio();Save();};
  ButtonAt("Настроить звуки",357,564,159,36,AudioPanel);
  var game=Put(new Ui.Switch{Text="Скрывать индикатор в играх",Checked=hideGames},26,606,320,36);
  game.CheckedChanged+=delegate{hideGames=game.Checked;nextScan=DateTime.MinValue;Save();RefreshState(false);};
  Ui.Btn games=null;
  games=ButtonAt("Мои игры",357,606,159,36,delegate{GameMenu(games);});
  autoSwitch=Put(new Ui.Switch{Text="Запускать при входе в Windows",Checked=Startup()},26,648,490,36);
  autoSwitch.CheckedChanged+=delegate{ChangeOptions();};
  adminSwitch=Put(new Ui.Switch{Text="Запускать от имени администратора",Checked=AdminMode},26,690,490,36);
  adminSwitch.CheckedChanged+=delegate{ChangeOptions();};

  modes[0]=ButtonAt("Скрывать на\nзаписи экрана",26,294,158,48,delegate{SelectIndicator(IndicatorMode.OBS,true);});
  modes[1]=ButtonAt("Не скрывать на\nзаписи экрана",190,294,164,48,delegate{SelectIndicator(IndicatorMode.Nvidia,true);});
  modes[2]=ButtonAt("Показывать только\nв трее",360,294,156,48,delegate{SelectIndicator(IndicatorMode.Tray,true);});
  ButtonAt("Сбросить вид",26,740,158,35,delegate{
   badge.ink=Color.FromArgb(255,102,117);iconCheck.Checked=false;badge.custom=null;corner=2;fade.Set(0);slider.Set(100);
  });
  updateButton=ButtonAt("Проверить обновления",191,740,205,35,delegate{CheckUpdates(true);});
  ButtonAt("Выход",404,740,112,35,ExitThread);
  badge.moved=Save;
  badge.DoubleClick+=delegate{if(badge.Unlocked)Mode(false);};
  main.KeyPreview=true;
  main.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape&&badge.Unlocked){Mode(false);e.Handled=true;}};
  main.FormClosing+=(s,e)=>{if(!quitting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;tray.Visible=true;main.Hide();}};
  main.VisibleChanged+=delegate{if(!main.Visible&&badge.Unlocked)Mode(false);};
  main.Resize+=delegate{if(main.WindowState==FormWindowState.Minimized&&badge.Unlocked)Mode(false);};
  float scale;using(var g=main.CreateGraphics())scale=g.DpiX/96f;
  scale=Math.Min(scale,(Screen.PrimaryScreen.WorkingArea.Height-70)/794f);
  if(Math.Abs(scale-1)>.01){
   main.Scale(new SizeF(scale,scale));
   foreach(Control c in main.Controls)c.Font=Ui.F(c.Font.Size*scale,c.Font.Bold);
  }
  main.ResumeLayout();int dark=1;DwmSetWindowAttribute(main.Handle,20,ref dark,4);
  var area=Screen.PrimaryScreen.WorkingArea;main.StartPosition=FormStartPosition.Manual;main.Location=new Point(area.Left+(area.Width-main.Width)/2,area.Top+(area.Height-main.Height)/2);
  DeviceName();SelectIndicator(indicator,false);
 }

 public App(){
  bool first=!File.Exists(config);
  if(!first)try{
   var a=File.ReadAllLines(config);key=(Keys)int.Parse(a[0]);corner=int.Parse(a[1]);sound=bool.Parse(a[2]);mic.selected=a[3];
   if(a.Length>=7){percent=Math.Max(50,Math.Min(300,int.Parse(a[4])));if(a[5]!="")badge.custom=new Point(int.Parse(a[5]),int.Parse(a[6]));}
   if(a.Length>=10){badge.iconOnly=bool.Parse(a[7]);badge.ink=Color.FromArgb(int.Parse(a[8]));badge.transparency=Math.Max(0,Math.Min(90,int.Parse(a[9])));}
   if(a.Length>=15){
    for(int i=0;i<2;i++){Gain(i,Math.Max(0,Math.Min(100,int.Parse(a[10+i]))));files[i]=a[12+i];source[i]=a.Length>=18?Math.Max(0,Math.Min(2,int.Parse(a[16+i]))):(files[i]==""?0:2);}
    if(a.Length>=19)teamFolder=a[18];
    indicator=a.Length>=20&&a[19]=="True"?IndicatorMode.Tray:IndicatorMode.OBS;
    if(a.Length>=21&&a[20]=="Nvidia")indicator=IndicatorMode.Nvidia;
    hideGames=bool.Parse(a[14]);
    if(a.Length>15)foreach(string n in a[15].Split('|'))if(n!="")extraGames.Add(n);
   }
  }catch{}
    protect=true;
  raw=new RawShift(delegate(bool down){if(!editing&&key==Keys.RShiftKey)Input(Keys.RShiftKey,down);});
  keyboard=Keyboard;mouse=Mouse;
  kh=SetWindowsHookEx(13,keyboard,GetModuleHandle(null),0);
  mh=SetWindowsHookEx(14,mouse,GetModuleHandle(null),0);
  registered=kh!=IntPtr.Zero && mh!=IntPtr.Zero;
  if(first){Save();if(!AdminMode)SetStartup(true);}
  var menu=new ContextMenuStrip{Font=new Font("Segoe UI",10)};
  normalTray=Icon.ExtractAssociatedIcon(Application.ExecutablePath);mutedTray=MakeMutedIcon();tray.Icon=normalTray;tray.ContextMenuStrip=menu;
  menu.Items.Add("Открыть MicSwitch",null,delegate{ShowMain();});
  menu.Items.Add(status);status.Click+=delegate{RefreshState(true);};
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Выход",null,delegate{ExitThread();});
  tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)ShowMain();};
  tray.Visible=true;
  for(int i=0;i<2;i++){
   try{if(File.Exists(files[i])&&!ManagedSound(i,files[i]))ImportSound(i,files[i],false);}
   catch{Info("Не удалось скопировать звук. Сохраните исходный файл.");}
   LoadClip(i);
  }
  badge.StyleBadge(percent);
  Build();
  if(!background)ShowMain();
  updateTimer.Tick+=delegate{CheckUpdates(false);};updateTimer.Start();
  main.BeginInvoke(new Action(delegate{CheckUpdates(false);}));
  poll.Tick+=delegate{if(open.WaitOne(0))ShowMain();RefreshState(false);};poll.Start();
  if(!protect)Info("Windows не подтвердила исключение из захвата. Индикатор скрыт.");
  else if(!registered)Info("Ошибка подключения клавиатуры или мыши.");
 }
 protected override void ExitThreadCore(){
  quitting=true;updateTimer.Stop();raw.Dispose();poll.Stop();foreach(var p in custom)if(p!=null)p.Close();UnhookWindowsHookEx(kh);UnhookWindowsHookEx(mh);tray.Visible=false;tray.Dispose();badge.Dispose();main.Dispose();normalTray.Dispose();mutedTray.Dispose();base.ExitThreadCore();
 }
 [STAThread]static void Main(string[] args){
  SetProcessDPIAware();Application.EnableVisualStyles();background=args.Contains("/tray");
  if(AdminEntry(args))return;
  int previous;
  if(args.Length==2&&args[0]=="/updated"&&int.TryParse(args[1],out previous)){
   try{using(var p=System.Diagnostics.Process.GetProcessById(previous))p.WaitForExit(10000);}catch(ArgumentException){}
  }
  bool created;
  using(open=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,"Local\\MicSwitchRUOpen",out created)){
   if(!created){if(!background)open.Set();return;}
   try{Application.Run(new App());}
   catch(Exception e){MessageBox.Show(e.Message,"MicSwitch");}
  }
 }
}














