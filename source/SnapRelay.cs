using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Collections.Generic;
using System.Threading;
[assembly: System.Reflection.AssemblyVersion("1.2.1.0")]
[assembly: System.Reflection.AssemblyProduct("SnapRelay")]

class Crop : Form {
 Bitmap screen;
 Point start;
 Rectangle area;
 bool drag;
 public Bitmap Result;
 public static Rectangle Box(Point a,Point b){
  return Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
 }
 public Crop(Bitmap b,Rectangle bounds){
  screen=b; FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
  Bounds=bounds; TopMost=true; ShowInTaskbar=false; DoubleBuffered=true; Cursor=Cursors.Cross;
  Shown+=delegate{Bounds=bounds; Activate();};
  KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
  MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left){Close();return;} start=e.Location;drag=true;Capture=true;};
  MouseMove+=(s,e)=>{if(drag){area=Box(start,e.Location);Invalidate();}};
  MouseUp+=(s,e)=>{
   if(!drag||e.Button!=MouseButtons.Left)return;
   drag=false;
   area=Rectangle.Intersect(new Rectangle(Point.Empty,b.Size),Box(start,e.Location));
   if(area.Width>=3&&area.Height>=3)Result=b.Clone(area,PixelFormat.Format24bppRgb);
   Close();
  };
  Deactivate+=delegate{if(Visible)Close();};
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics; g.DrawImageUnscaled(screen,0,0);
  using(var shade=new SolidBrush(Color.FromArgb(95,0,0,0)))g.FillRectangle(shade,ClientRectangle);
  if(area.Width>0&&area.Height>0){
   g.DrawImage(screen,area,area,GraphicsUnit.Pixel);
   g.DrawRectangle(Pens.DeepSkyBlue,area);
  }
  var p=PointToClient(Screen.FromPoint(Cursor.Position).WorkingArea.Location);
  TextRenderer.DrawText(g,"  SnapRelay    拖选后松开发送到 Telegram   ·   Esc 取消  ",SystemFonts.MessageBoxFont,new Point(p.X+18,p.Y+16),Color.White,Color.FromArgb(28,42,60));
 }
}
partial class Relay : Form {
 [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
 [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
 static readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SnapRelay");
 string path=Path.Combine(dir,"settings.dat");
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static HttpClient http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(40)};
 readonly Outbox outbox;
 readonly ToolStripMenuItem activity=new ToolStripMenuItem("就绪"){Enabled=false};
 readonly ToolStripMenuItem clear=new ToolStripMenuItem("取消等待中的任务"){Enabled=false};
 readonly ToolStripMenuItem recent=new ToolStripMenuItem("最近记录（仅本次运行）"){Enabled=false};
 NotifyIcon tray=new NotifyIcon();
 TextBox token=new TextBox{UseSystemPasswordChar=true};
 ComboBox keys=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};

 SwitchBox auto=new SwitchBox(),photo=new SwitchBox();
 Label status;
 Flat pair=new Flat(),save=new Flat();
 string secret="",chat="",code=Guid.NewGuid().ToString("N").Substring(0,10);
 int mode;
 bool compressed,busy,quit,savedStartup;
 string[] options={"Alt + S     /     Alt + V","Ctrl + Alt + S     /     Ctrl + Alt + V","Ctrl + Shift + S     /     Ctrl + Shift + V","Alt + S     /     禁用剪贴板发送"};

 void OpenSettings(){
  if(!Visible&&!busy){
   changing=false;keys.SelectedIndex=mode;photo.Checked=compressed;auto.Checked=savedStartup;token.Text=secret;Page(chat==""?2:0);
  }
  Show();WindowState=FormWindowState.Normal;Activate();
 }
 public Relay(){
  outbox=new Outbox(RefreshQueue,Report);
  ConfigureStyle();
  save.Click+=delegate{
   if(chat==""){Page(2);status.Text="请先绑定 Telegram 机器人。";return;}
   if(changing){Page(2);status.Text="请先完成更换或取消更换。";return;}
   try{
    using(var k=Registry.CurrentUser.CreateSubKey(run)){
     if(auto.Checked)k.SetValue("SnapRelay","\""+Application.ExecutablePath+"\"");else k.DeleteValue("SnapRelay",false);
    }
    Write(secret,chat,keys.SelectedIndex,photo.Checked);
    if(Hotkeys()){savedStartup=auto.Checked;Hide();Tip("已就绪   "+options[mode]);}
   }catch{status.Text="设置保存失败，请检查文件或启动项权限。";}
  };
  tray.Icon=Icon;tray.Text="SnapRelay";tray.DoubleClick+=delegate{OpenSettings();};
  var menu=new ContextMenuStrip();
  menu.Items.Add(activity);
  menu.Items.Add(recent);
  clear.Click+=delegate{outbox.ClearPending();};
  menu.Items.Add(clear);
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("设置",null,delegate{OpenSettings();});
  menu.Items.Add("解除绑定",null,delegate{Unbind();});
  menu.Items.Add("退出",null,delegate{
   if(outbox.Count>0&&MessageBox.Show("仍有任务未完成。退出会丢弃队列，正在上传的内容可能已经送达。确定退出？","SnapRelay",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   quit=true;outbox.ClearPending();Close();
  });
  tray.ContextMenuStrip=menu;tray.Visible=true;
  FormClosing+=(s,e)=>{if(!quit&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
  FormClosed+=delegate{tray.Dispose();Application.ExitThread();};
  try{
   using(var k=Registry.CurrentUser.OpenSubKey(run))auto.Checked=k!=null&&k.GetValue("SnapRelay")!=null;
   if(File.Exists(path)){
    string[] a=Unpack(File.ReadAllBytes(path)).Split('|');
    mode=int.Parse(a[2]);compressed=bool.Parse(a[3]);token.Text=secret=a[0];chat=a[1];
   }
  }catch{status.Text="读取设置失败，请重新绑定。";mode=0;chat="";}
  savedStartup=auto.Checked;keys.SelectedIndex=mode;photo.Checked=compressed;Page(chat==""?2:0);
 }
 public static byte[] Pack(string s){return ProtectedData.Protect(Encoding.UTF8.GetBytes(s),null,DataProtectionScope.CurrentUser);}
 public static string Unpack(byte[] b){return Encoding.UTF8.GetString(ProtectedData.Unprotect(b,null,DataProtectionScope.CurrentUser));}
 void Write(string t,string id,int m,bool p){
  Directory.CreateDirectory(dir);
  File.WriteAllBytes(path,Pack(t+"|"+id+"|"+m+"|"+p));
  secret=t;chat=id;mode=m;compressed=p;
 }
 bool Hotkeys(){
  UnregisterHotKey(Handle,1);UnregisterHotKey(Handle,2);
  if(chat=="")return false;
  uint mods=0x4000u+new uint[]{1,3,6,1}[mode];
  if(RegisterHotKey(Handle,1,mods,83)&&(mode==3||RegisterHotKey(Handle,2,mods,86)))return true;
  UnregisterHotKey(Handle,1);status.Text="快捷键被占用，请换一组后保存。";return false;
 }
 void Tip(string t){tray.ShowBalloonTip(2500,"SnapRelay",t,ToolTipIcon.Info);}
 public class Reply{public bool ok{get;set;}public BotUpdate[] result{get;set;}}
 public class BotUpdate{public Msg message{get;set;}}
 public class Msg{public Chat chat{get;set;}public string text{get;set;}}
 public class Chat{public long id{get;set;}public string type{get;set;}}
 public static string FindChat(string json,string pin){
  var r=new JavaScriptSerializer().Deserialize<Reply>(json);
  if(r.ok&&r.result!=null)foreach(var u in r.result){
   var m=u.message;
   if(m!=null&&m.chat!=null&&m.chat.type=="private"&&m.chat.id>0&&m.text!=null&&m.text.Trim()==pin)return m.chat.id.ToString();
  }
  return "";
 }
 static string Api(string t,string method){return "https://api.telegram.org/bot"+t+"/"+method;}
 void LockUi(bool b){busy=b;pair.Enabled=save.Enabled=token.Enabled=editBinding.Enabled=!b;pair.Text=b?"正在验证…":"验证并绑定";}
 async Task Pair(){
  if(outbox.Count>0){status.Text="请等发送完成后再更换绑定。";return;}
  string t=token.Text.Trim();
  if(!Regex.IsMatch(t,@"^\d+:[a-zA-Z0-9_-]{20,}$")){status.Text="请检查 Token 是否完整。";return;}
  LockUi(true);status.Text="正在查找配对码…";
  try{
   using(var res=await http.GetAsync(Api(t,"getUpdates"))){
    if(!res.IsSuccessStatusCode){status.Text="验证失败，检查 Token 或换用专属新机器人。HTTP "+(int)res.StatusCode;return;}
    string id=FindChat(await res.Content.ReadAsStringAsync(),code);
    if(id==""){status.Text="未找到配对码。请发给新机器人，再点验证。";return;}
    if(MessageBox.Show(this,"将把截图和用快捷键选定的剪贴板内容发送到 Telegram 私聊 "+id+"。确认绑定？","SnapRelay",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    Write(t,id,keys.SelectedIndex,photo.Checked);changing=false;Page(0);
    if(Hotkeys())status.Text="绑定成功，请保存设置。";
   }
  }catch{status.Text="绑定失败，请检查 Telegram API 网络连接和本机权限。";}
  finally{LockUi(false);}
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x312){CaptureItem(m.WParam.ToInt32()==1);return;}
  base.WndProc(ref m);
 }
 static Bitmap SelectArea(){
  var r=SystemInformation.VirtualScreen;
  using(var b=new Bitmap(r.Width,r.Height,PixelFormat.Format24bppRgb)){
   using(var g=Graphics.FromImage(b))g.CopyFromScreen(r.Location,Point.Empty,r.Size);
   using(var f=new Crop(b,r)){f.ShowDialog();return f.Result;}
  }
 }
 void RefreshQueue(){
  if(quit||IsDisposed)return;
  string title=outbox.Count==0?"已就绪":"发送中   ·   等待 "+outbox.Waiting+" 项";
  activity.Text=title;
  tray.Text="SnapRelay 1.2.1  ·  "+title;
  clear.Enabled=outbox.Waiting>0;
  queueLabel.Text=outbox.Count==0?"当前没有发送任务":"正在处理 "+outbox.Count+" 项，等待 "+outbox.Waiting+" 项";
  cancelWaiting.Visible=clear.Enabled;
 }
 void Report(string message,bool popup){
  if(quit||IsDisposed)return;
  if(message.StartsWith("已发送 ")){if(popup)Tip(message);return;}
  recent.Enabled=true;
  log.Items.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"      "+message);
  if(log.Items.Count>15)log.Items.RemoveAt(15);
  noRecords.Visible=false;log.Visible=true;
  recent.DropDownItems.Insert(0,new ToolStripMenuItem(DateTime.Now.ToString("HH:mm:ss")+"    "+message));
  if(recent.DropDownItems.Count>15)recent.DropDownItems.RemoveAt(15);
  if(popup)Tip(message);
 }
 bool selecting;
 void CaptureItem(bool region){
  if(quit||selecting||busy||chat=="")return;
  if(Visible){status.Text="请先关闭设置窗口，再使用快捷键。";return;}
  selecting=true;
  try{
   Batch batch=new Batch();
   if(region){
    Bitmap shot=SelectArea();
    if(shot==null)return;
    batch.Items.Add(Payload.Picture(shot,compressed));
   }else{
    batch=Batch.Read(Clipboard.GetDataObject(),secret,compressed);
   }
   if(batch.Items.Count>0){
    string tokenSnapshot=secret,id=chat;
    if(!outbox.Add(batch.Items,p=>p.Send(tokenSnapshot,id))){
     foreach(var item in batch.Items)item.Dispose();
     Report("队列已满，本次未加入。请稍后重试。",true);
     return;
    }
   }
   if(batch.Warning!=null)Report(batch.Warning,true);
   else if(batch.Items.Count>1||outbox.Count>1)
    Report("已加入 "+batch.Items.Count+" 项，共 "+outbox.Count+" 项待完成",false);
  }catch{Report(region?"无法截屏，请检查权限":"读取剪贴板失败，请重新复制后再试",true);}
  finally{selecting=false;}
 }
 [STAThread] static void Main(){
  bool fresh;
  using(var mutex=new System.Threading.Mutex(true,"Local\\SnapRelay_v1",out fresh)){
   if(!fresh){MessageBox.Show("已在运行，请双击托盘图标。","SnapRelay");return;}
   try{SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{}
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   using(var f=new Relay()){
    SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
    if(!f.Hotkeys()){f.Show();f.Activate();}
    Application.Run();
   }
  }
 }
}



// Snapshot the current clipboard only when a user presses the shortcut.
class Batch {
 public readonly List<Payload> Items=new List<Payload>();
 public string Warning;
 public static Batch Read(IDataObject data,string secret,bool photo){
  var b=new Batch();
  if(data==null){b.Warning="剪贴板为空";return b;}
  if(data.GetDataPresent(DataFormats.FileDrop)){
   string[] files=data.GetData(DataFormats.FileDrop) as string[];
   if(files==null||files.Length==0){b.Warning="没有可读取的文件";return b;}
   if(files.Length>Outbox.Limit){b.Warning="一次最多发送 100 个文件，请分批复制";return b;}
   int skipped=0;
   foreach(string path in files){
    try{
     var f=new FileInfo(path);
     if(!f.Exists||f.Length==0||f.Length>Payload.MaxBytes){skipped++;continue;}
     b.Items.Add(Payload.Document(f));
    }catch{skipped++;}
   }
   if(skipped>0)b.Warning="可发送 "+b.Items.Count+" 项，跳过 "+skipped+" 项（目录、空文件、超过 50 MB 或不可读）";
   return b;
  }
  if(data.GetDataPresent(DataFormats.Bitmap)){
   Image im=data.GetData(DataFormats.Bitmap) as Image;
   if(im==null){b.Warning="无法读取剪贴板图片";return b;}
   using(im)b.Items.Add(Payload.Picture((Image)im.Clone(),photo));
   return b;
  }
  string s=data.GetData(DataFormats.UnicodeText) as string;
  if(s==null)s=data.GetData(DataFormats.Text) as string;
  if(string.IsNullOrWhiteSpace(s)){b.Warning="请复制文字、图片或文件后重试";return b;}
  if(!string.IsNullOrEmpty(secret)&&s.Contains(secret)){b.Warning="内容含当前机器人的 Token，已阻止发送";return b;}
  if(Encoding.UTF8.GetByteCount(s)>Payload.MaxBytes){b.Warning="文本超过 50 MB，未发送";return b;}
  b.Items.Add(Payload.Plain(s));
  return b;
 }
}

sealed class Payload:IDisposable {
 public const int MaxBytes=50000000;
 static readonly HttpClient client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false}){
  Timeout=TimeSpan.FromSeconds(180)
 };
 string path,text;
 DateTime modified;
 long length;
 Image image;
 bool photo;
 public string Kind{get;private set;}
 public long Cost{get;private set;}
 public static Payload Document(FileInfo file){
  return new Payload{path=file.FullName,modified=file.LastWriteTimeUtc,length=file.Length,Kind="文件"};
 }
 public static Payload Plain(string value){
  return new Payload{text=value,Cost=2L*value.Length,Kind=value.Length<=4096?"文字":"长文本"};
 }
 public static Payload Picture(Image source,bool asPhoto){
  return new Payload{image=source,photo=asPhoto,Cost=4L*source.Width*source.Height,Kind="图片"};
 }
 public void Dispose(){if(image!=null){image.Dispose();image=null;}text=null;}
 // Framework MultipartFormDataContent converts non-ASCII filenames to question marks.
 // Encode multipart headers as UTF-8 and stream the body without buffering the file.
 sealed class UploadBody:HttpContent {
  readonly byte[] head,tail;
  readonly HttpContent part;
  public UploadBody(string id,HttpContent data,string name,string type,bool asPhoto){
   part=data;
   string boundary="SnapRelay"+Guid.NewGuid().ToString("N");
   Headers.ContentType=System.Net.Http.Headers.MediaTypeHeaderValue.Parse("multipart/form-data; boundary="+boundary);
   string field=asPhoto?"photo":"document";
   name=Regex.Replace(name,@"[\x00-\x1f""\\\x7f]","_");
   head=Encoding.UTF8.GetBytes("--"+boundary+"\r\nContent-Disposition: form-data; name=\"chat_id\"\r\n\r\n"+id+
    "\r\n--"+boundary+"\r\nContent-Disposition: form-data; name=\""+field+"\"; filename=\""+name+"\"\r\nContent-Type: "+type+"\r\n\r\n");
   tail=Encoding.ASCII.GetBytes("\r\n--"+boundary+"--\r\n");
  }
  protected override async Task SerializeToStreamAsync(Stream target,TransportContext context){
   await target.WriteAsync(head,0,head.Length).ConfigureAwait(false);
   await part.CopyToAsync(target).ConfigureAwait(false);
   await target.WriteAsync(tail,0,tail.Length).ConfigureAwait(false);
  }
  protected override bool TryComputeLength(out long value){
   var size=part.Headers.ContentLength;
   value=head.Length+size.GetValueOrDefault()+tail.Length;
   return size.HasValue;
  }
  protected override void Dispose(bool disposing){if(disposing)part.Dispose();base.Dispose(disposing);}
 }
 public HttpContent MakeBody(string id,out string method){
  method="sendDocument";
  if(path!=null){
   var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,65536,FileOptions.SequentialScan);
   try{
    if(stream.Length!=length||File.GetLastWriteTimeUtc(path)!=modified)
     throw new IOException("File changed");
    return new UploadBody(id,new StreamContent(stream),Path.GetFileName(path),"application/octet-stream",false);
   }catch{stream.Dispose();throw;}
  }
  if(text!=null){
   if(text.Length<=4096){
    method="sendMessage";
    var args=new {chat_id=id,text=text,link_preview_options=new {is_disabled=true}};
    return new StringContent(new JavaScriptSerializer().Serialize(args),Encoding.UTF8,"application/json");
   }
   return new UploadBody(id,new ByteArrayContent(Encoding.UTF8.GetBytes(text)),"Clipboard.txt","text/plain",false);
  }
  byte[] png;
  using(var buffer=new MemoryStream()){image.Save(buffer,ImageFormat.Png);png=buffer.ToArray();}
  if(png.Length>MaxBytes)throw new InvalidDataException();
  int w=image.Width,h=image.Height;
  bool small=photo&&png.Length<10000000&&w+h<=10000&&Math.Max(w,h)<=20*Math.Min(w,h);
  if(small)method="sendPhoto";
  return new UploadBody(id,new ByteArrayContent(png),"Snap-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png","image/png",small);
 }
 public async Task<string> Send(string token,string id){
  return await SendWith(client,token,id).ConfigureAwait(false);
 }
 public async Task<string> SendWith(HttpClient transport,string token,string id){
  string method;
  using(var body=MakeBody(id,out method))
  using(var cancel=new CancellationTokenSource(TimeSpan.FromSeconds(path!=null?180:40)))
  using(var response=await transport.PostAsync("https://api.telegram.org/bot"+token+"/"+method,body,cancel.Token).ConfigureAwait(false)){
   int code=(int)response.StatusCode;
   if(code==401)return "Token 无效，请重新绑定";
   if(code==403)return "请确认机器人未被屏蔽";
   if(code==429)return "发送过快，请稍后重试";
   if(!response.IsSuccessStatusCode)return "Telegram 拒绝了请求，HTTP "+code;
   var result=new JavaScriptSerializer().Deserialize<Receipt>(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
   return result!=null&&result.ok?null:"Telegram 未确认，请先检查手机";
  }
 }
 public class Receipt { public bool ok{get;set;} }
}

// The UI thread owns the queue. Only encoding and HTTP run on worker threads.
sealed class Outbox {
 public const int Limit=100;
 const long Budget=384L*1024*1024;
 readonly Action changed;
 readonly Action<string,bool> notify;
 readonly Queue<Entry> pending=new Queue<Entry>();
 class Entry{public Payload Data; public Func<Payload,Task<string>> Send;}
 long memory;
 bool active,draining;
 DateTime next=DateTime.MinValue;
 public int Count{get{return pending.Count+(active?1:0);}}
 public int Waiting{get{return pending.Count;}}
 public Outbox(Action update,Action<string,bool> report){changed=update;notify=report;}
 public bool Add(List<Payload> items,Func<Payload,Task<string>> send){
  long cost=0;foreach(var item in items)cost+=item.Cost;
  if(Count+items.Count>Limit||memory+cost>Budget)return false;
  memory+=cost;
  foreach(var item in items)pending.Enqueue(new Entry{Data=item,Send=send});
  changed();
  if(!draining)Drain();
  return true;
 }
 public void ClearPending(){
  int n=pending.Count;
  while(pending.Count>0){
   var p=pending.Dequeue().Data;
   memory-=p.Cost;p.Dispose();
  }
  changed();
  if(n>0)notify("已取消等待中的 "+n+" 项",true);
 }
 async void Drain(){
  draining=true;
  int sent=0,failed=0;
  try{
   while(pending.Count>0){
    double delay=(next-DateTime.UtcNow).TotalMilliseconds;
    if(delay>0)await Task.Delay((int)Math.Min(delay+1,1100));
    if(pending.Count==0)break;
    var entry=pending.Dequeue();
    active=true;changed();
    string error=null;
    try{
     error=await Task.Run(()=>entry.Send(entry.Data));
    }catch(OperationCanceledException){error="超时，送达情况未知，请查看手机";}
     catch(InvalidDataException){error="图片超过 50 MB";}
     catch(IOException){error="文件有变化、被占用或读写失败";}
     catch(UnauthorizedAccessException){error="没有文件读取权限";}
     catch(HttpRequestException){error="网络异常，请检查系统代理及手机收件情况";}
     catch{error="未确认送达，请检查手机后再试";}
    finally{
     memory-=entry.Data.Cost;entry.Data.Dispose();active=false;changed();
    }
    if(error==null){sent++;notify(entry.Data.Kind+"已发送",false);}
    else{failed++;notify(entry.Data.Kind+" · "+error,true);}
    next=DateTime.UtcNow.AddMilliseconds(1050);
   }
   if(sent>0)notify("已发送 "+sent+" 项"+(failed>0?"，失败或未确认 "+failed+" 项":""),true);
  }finally{draining=false;}
 }
}
