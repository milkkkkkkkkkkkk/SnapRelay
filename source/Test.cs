using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Web.Script.Serialization;

using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
class Test{
 [STAThread]static void Main(){
 AppDomain.CurrentDomain.UnhandledException+=delegate(object sender,UnhandledExceptionEventArgs e){var x=(Exception)e.ExceptionObject;Console.WriteLine("Fatal "+x.GetType()+" "+x.Message+" "+x.StackTrace);}; string s="{\"ok\":true,\"result\":[{\"message\":{\"chat\":{\"id\":-3,\"type\":\"group\"},\"text\":\"abc\"}},{\"message\":{\"chat\":{\"id\":5000000000,\"type\":\"private\"},\"text\":\"abc\"}}]}";
 if(Relay.FindChat(s,"abc")!="5000000000"||Relay.FindChat(s,"def")!="")throw new Exception();
 Console.WriteLine("Pair OK");
 if(Relay.Unpack(Relay.Pack(s))!=s)throw new Exception();
 Console.WriteLine("DPAPI OK");
 using(var b=new Bitmap(160,120)){
 foreach(bool cancel in new[]{true,false})using(var f=new Crop(b,new Rectangle(0,0,160,120))){
 f.Shown+=delegate{f.BeginInvoke(new Action(delegate{
 if(cancel)typeof(Form).GetMethod("OnKeyDown",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{new KeyEventArgs(Keys.Escape)});
 else foreach(string op in new[]{"OnMouseDown","OnMouseUp"})typeof(Control).GetMethod(op,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{new MouseEventArgs(MouseButtons.Left,1,op=="OnMouseDown"?80:20,op=="OnMouseDown"?90:30,0)});
 }));};
 f.ShowDialog();if(cancel?f.Result!=null:f.Result.Size!=new Size(60,60))throw new Exception();
 Console.WriteLine(cancel?"Cancel OK":"Crop OK");}
 }
 using(var r=new Relay()){r.Show();Application.DoEvents();Console.WriteLine("Settings OK "+r.ClientSize);r.Hide();
  SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
  r.BeginInvoke(new Action(delegate{
   try{More();}catch(Exception ex){Console.WriteLine(ex.GetType().Name+" "+ex.Message+" "+ex.StackTrace);Environment.ExitCode=1;}
   finally{Application.ExitThread();}
  }));
  Application.Run();}
 }
 static void Check(bool pass,string label){
  if(!pass)throw new Exception(label);
  Console.WriteLine("OK "+label);
 }
 static void More(){
  var mock=new Fake();
  using(var transport=new HttpClient(mock)){
   var d=new DataObject();
   string message="上海 #1\nhttps://example.org/?a=1&b=2 😊";
   d.SetText(message);
   Batch batch=Batch.Read(d,"secret",false);
   Check(batch.Items.Count==1,"Unicode text");
   var p=batch.Items[0];
   Check(p.SendWith(transport,"dummy","123").GetAwaiter().GetResult()==null,"API receipt");
   var parsed=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(mock.Last);
   Check(mock.Route.EndsWith("/sendMessage")&&(string)parsed["text"]==message,"URL, Unicode, line break roundtrip");
   Check(Batch.Read(d,"example.org",false).Items.Count==0,"token suppressed");
   Check(Batch.Read(new DataObject(),"secret",false).Items.Count==0,"empty clipboard ignored");
   string method;
   using(var content=Payload.Plain(new string('x',4096)).MakeBody("1",out method))Check(method=="sendMessage","4096 characters");
   using(var content=Payload.Plain(new string('文',4097)).MakeBody("1",out method)){
    string raw=content.ReadAsStringAsync().Result;
    Check(method=="sendDocument"&&raw.Contains("Clipboard.txt")&&raw.Contains(new string('文',4097)),"long text as UTF8 file");
   }
   foreach(bool photo in new[]{false,true}){
    var imageData=new DataObject();
    imageData.SetImage(new Bitmap(40,30));imageData.SetText("alt text");
    using(var picture=Batch.Read(imageData,"secret",photo).Items[0]){
     picture.SendWith(transport,"dummy","456").GetAwaiter().GetResult();
     Check(mock.Route.EndsWith(photo?"/sendPhoto":"/sendDocument")&&mock.Last.Contains("image/png"),"image and photo mode "+photo);
    }
   }
   string root=Path.Combine(Path.GetTempPath(),"SnapTest-"+Guid.NewGuid().ToString("N"));
   Directory.CreateDirectory(root);
   string a=Path.Combine(root,"电路 练习.pdf"),b=Path.Combine(root,"B.zip"),e=Path.Combine(root,"empty"),big=Path.Combine(root,"large");
   try{
    File.WriteAllText(a,"PDF-content");File.WriteAllText(b,"ZIP-content");File.WriteAllText(e,"");
    using(var st=File.Create(big))st.SetLength(50000001);
    DataObject files=new DataObject();
    files.SetFileDropList(new StringCollection{a,b,e,big,root});
    files.SetText("do not send this");
    var selection=Batch.Read(files,"secret",true);
    Check(selection.Items.Count==2&&selection.Warning!=null,"multi-file priority, skip empty, oversized and folder");
    selection.Items[0].SendWith(transport,"dummy","123").GetAwaiter().GetResult();
    Check(mock.Route.EndsWith("/sendDocument")&&mock.Last.Contains("电路 练习.pdf")&&mock.Last.Contains("PDF-content")&&!mock.Last.Contains(root),"UTF8 filename and exact contents");
    File.AppendAllText(b,"changed");
    bool rejected=false;
    try{selection.Items[1].MakeBody("1",out method);}catch(IOException){rejected=true;}
    Check(rejected,"skip changed file");
   }finally{
    foreach(string path in new[]{a,b,e,big})File.Delete(path);
    Directory.Delete(root);
   }
   mock.Status=403;
   Check(p.SendWith(transport,"dummy","123").GetAwaiter().GetResult()!=null,"HTTP errors");
   mock.Status=200;mock.Result="{\"ok\":false}";
   Check(p.SendWith(transport,"dummy","123").GetAwaiter().GetResult()!=null,"missing acknowledgement");
  }
  QueueTest();
 }
 static void Pump(Func<bool> done){
  var timer=System.Diagnostics.Stopwatch.StartNew();
  while(!done()&&timer.ElapsedMilliseconds<10000){Application.DoEvents();Thread.Sleep(5);}
  if(!done())throw new Exception("Timeout");
 }
 static void QueueTest(){
  var log=new List<string>();
  int thread=Thread.CurrentThread.ManagedThreadId;
  var q=new Outbox(delegate{if(Thread.CurrentThread.ManagedThreadId!=thread)throw new Exception("UI thread mismatch");},(msg,popup)=>{Console.WriteLine(msg);log.Add(msg);});
  var gate=new TaskCompletionSource<string>();
  var order=new List<int>();
  Func<Payload,Task<string>> one=x=>{order.Add(1);return gate.Task;};
  Func<Payload,Task<string>> two=x=>{order.Add(2);throw new HttpRequestException();};
  Func<Payload,Task<string>> three=x=>{order.Add(3);return Task.FromResult<string>(null);};
  q.Add(new List<Payload>{Payload.Plain("first")},one);
  q.Add(new List<Payload>{Payload.Plain("second")},two);
  q.Add(new List<Payload>{Payload.Plain("timeout")},x=>{order.Add(9);throw new TaskCanceledException();});
  q.Add(new List<Payload>{Payload.Plain("third")},three);
  Check(q.Waiting==3&&q.Count==4,"nonblocking queue");
  gate.SetResult(null);
  Pump(()=>q.Count==0);
  Check(string.Join(",",order)=="1,2,9,3"&&log.Exists(x=>x.Contains("超时"))&&log.Exists(x=>x.Contains("网络异常")),"ordered delivery continues after failed request");
  q.Add(new List<Payload>{Payload.Plain("4"),Payload.Plain("5")},three);
  q.ClearPending();
  Pump(()=>q.Count==0);
  Check(order.Count==4,"cancel pending");
  var tooMany=new List<Payload>();for(int n=0;n<101;n++)tooMany.Add(Payload.Plain("x"));
  Check(!q.Add(tooMany,three),"limit");
 }
 class Fake:HttpMessageHandler{
  public string Last,Route,Result="{\"ok\":true}";
  public int Status=200;
  protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage msg,CancellationToken cancel){
   Route=msg.RequestUri.AbsolutePath;
   long? len=msg.Content.Headers.ContentLength; byte[] buf=await msg.Content.ReadAsByteArrayAsync().ConfigureAwait(false); if(len!=buf.Length)throw new Exception("Wrong length"); Last=Encoding.UTF8.GetString(buf);
   return new HttpResponseMessage((System.Net.HttpStatusCode)Status){Content=new StringContent(Result)};
  }
 }
}
