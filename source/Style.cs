using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;

static class Look {
 internal static readonly Color Ink=Rgb(0x192338),Muted=Rgb(0x606C80),Line=Rgb(0xDFE4EC),Blue=Rgb(0x315EDE),
  Base=Rgb(0xF8F9FC),Rail=Rgb(0xEDF1F7),Soft=Rgb(0xDDE6FA),Green=Rgb(0x10845C);
 internal static Color Rgb(int n){return Color.FromArgb(n>>16,(n>>8)&255,n&255);}
 internal static Font FontOf(float size,bool bold=false,string face="Microsoft YaHei UI"){
  return new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
 }
 internal static void Round(Graphics g,Color fill,float x,float y,float w,float h,float r,Color edge=default(Color)){
  using(var path=new GraphicsPath()){
   float d=r*2;
   path.AddArc(x,y,d,d,180,90);path.AddArc(x+w-d,y,d,d,270,90);path.AddArc(x+w-d,y+h-d,d,d,0,90);path.AddArc(x,y+h-d,d,d,90,90);path.CloseFigure();
   using(var b=new SolidBrush(fill))g.FillPath(b,path);
   if(!edge.IsEmpty)using(var pen=new Pen(edge))g.DrawPath(pen,path);
  }
 }
 internal static void Icon(Graphics g,string key,float x,float y,Color color,float size=21){
  var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/24,size/24);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=new Pen(color,1.65f)){
   p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
   switch(key){
    case "home":
     foreach(int a in new[]{3,14})foreach(int b in new[]{3,14})Round(g,Color.Transparent,a,b,7,7,1.5f,color);
     break;
    case "clock":
     g.DrawArc(p,3,3,18,18,205,314);g.DrawLines(p,new Point[]{new Point(3,3),new Point(3,8),new Point(8,8)});
     g.DrawLines(p,new Point[]{new Point(12,7),new Point(12,12),new Point(16,14)});break;

    case "chat":
     using(var bubble=new GraphicsPath()){
      bubble.AddArc(2.5f,3.5f,7,7,180,90);
      bubble.AddArc(14.5f,3.5f,7,7,270,90);
      bubble.AddArc(14.5f,11,7,7,0,90);
      bubble.AddLine(11,18,6,21.5f);bubble.AddLine(6,21.5f,6,18);
      bubble.AddArc(2.5f,11,7,7,90,90);bubble.CloseFigure();g.DrawPath(p,bubble);
     }
     using(var dot=new SolidBrush(color))foreach(int dx in new[]{7,11,15})g.FillEllipse(dot,dx,10,2,2);
     break;
    case "clip":
     Round(g,Color.Transparent,5,4,14,17,2.2f,color);
     Round(g,Color.White,9,2,6,4,1.2f,color);
     g.DrawLine(p,9,11,15,11);g.DrawLine(p,9,15,13,15);break;
    case "shot":
     g.DrawLines(p,new Point[]{new Point(3,9),new Point(3,4),new Point(8,4)});
     g.DrawLines(p,new Point[]{new Point(16,4),new Point(21,4),new Point(21,9)});
     g.DrawLines(p,new Point[]{new Point(21,15),new Point(21,20),new Point(16,20)});
     g.DrawLines(p,new Point[]{new Point(8,20),new Point(3,20),new Point(3,15)});
     g.DrawEllipse(p,9,9,6,6);break;
    case "photo":
     Round(g,Color.Transparent,2,4,20,16,2.4f,color);
     g.DrawEllipse(p,6,7,3,3);g.DrawLines(p,new Point[]{new Point(4,19),new Point(10,13),new Point(13,16),new Point(18,11),new Point(22,15)});break;
    case "power":
     g.DrawArc(p,3.5f,4,17,17,-55,290);g.DrawLine(p,12,2,12,11);break;
    case "down":g.DrawLines(p,new Point[]{new Point(5,9),new Point(12,16),new Point(19,9)});break;
    case "copy":
     Round(g,Color.Transparent,8,8,12,13,2,color);
     g.DrawLines(p,new Point[]{new Point(5,16),new Point(3,16),new Point(3,3),new Point(15,3),new Point(15,5)});break;
   }
  }
  g.Restore(state);
 }
}
class Sheet:Panel{
 public Action<Graphics> Draw;
 public Sheet(){DoubleBuffered=true;BackColor=Look.Base;}
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);
  if(Draw==null)return;
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  float scale=Width/500f;g.ScaleTransform(scale,scale);Draw(g);
 }
}
class Flat:Button{
 public string Glyph="";
 public bool Primary,Chosen,Link,Nav,Hover;
 public Flat(){
  FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;UseVisualStyleBackColor=false;DoubleBuffered=true;
  Font=Look.FontOf(14);
 }
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Hover=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent.BackColor);
  float s=Font.Size/14f;
  Color fg=!Enabled?Look.Muted:Primary?Color.White:Chosen||Link?Look.Blue:Look.Ink;
  Color bg=!Enabled?Look.Line:Primary?(Hover?Look.Rgb(0x224FCB):Look.Blue):Chosen?Look.Soft:Hover?Look.Rgb(0xE4EAF5):Nav||Link?Parent.BackColor:Color.White;
  Look.Round(g,bg,0.5f,0.5f,Width-1.5f,Height-1.5f,7*s,Nav||Link||Primary?Color.Empty:Look.Line);
  if(Chosen&&Nav)Look.Round(g,Look.Blue,1*s,Height/2-9*s,3*s,18*s,1.5f*s);
  if(Glyph!="")Look.Icon(g,Glyph,(Nav?14:Width/s-23)*s,(Height-(Nav?21:15)*s)/2,fg,(Nav?21:15)*s);
  var box=ClientRectangle;
  if(Nav){box.X+=(int)(46*s);box.Width-= (int)(46*s);}
  else if(Glyph!="")box.Width-=(int)(17*s);
  TextRenderer.DrawText(g,Text,Font,box,fg,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|(Nav?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-3,-3));
 }
}
class SwitchBox:CheckBox{
 public SwitchBox(){AutoSize=false;Cursor=Cursors.Hand;DoubleBuffered=true;AccessibleRole=AccessibleRole.CheckButton;}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Color.White);g.SmoothingMode=SmoothingMode.AntiAlias;
  float s=Width/48f;
  Look.Round(g,Checked?Look.Blue:Look.Rgb(0xE7EBF1),3*s,4*s,42*s,23*s,11.5f*s,Checked?Look.Blue:Look.Rgb(0xA9B3C2));
  using(var b=new SolidBrush(Checked?Color.White:Look.Muted))g.FillEllipse(b,(Checked?26:7)*s,8*s,15*s,15*s);
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
 }
}
class KeyStrip:Control{
 public string Combination;
 public KeyStrip(){DoubleBuffered=true;BackColor=Color.White;Font=Look.FontOf(13,true,"Segoe UI");}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  int x=Width-1;float s=Height/34f;
  string[] keys=(Combination??"").Split('+');
  for(int i=keys.Length-1;i>=0;i--){
   int w=(int)(s*(keys[i].Length>1?16+keys[i].Length*7:29));x-=w;
   Look.Round(g,Look.Line,x,4*s,w,27*s,5*s);
   Look.Round(g,Look.Rgb(0xF8FAFD),x,3*s,w,26*s,5*s,Look.Line);
   TextRenderer.DrawText(g,keys[i],Font,new Rectangle(x,0,w,Height-2),Look.Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   if(i>0){
    int space=(int)(20*s);x-=space;
    TextRenderer.DrawText(g,"+",Font,new Rectangle(x,0,space,Height),Look.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   }
  }
 }
}

partial class Relay{
 float scale=1;
 Sheet[] pages={new Sheet(),new Sheet(),new Sheet()};
 Flat[] nav=new Flat[3];
 Sheet rail=new Sheet();
 Label account,queueLabel,noRecords,tag;
 Flat cancelWaiting,editBinding,copyCode,removeBinding;
 ListBox log=new ListBox();
 KeyStrip captureKeys=new KeyStrip(),pasteKeys=new KeyStrip();
 ContextMenuStrip combinations=new ContextMenuStrip();
 Sheet binding=new Sheet(),connected=new Sheet();
 int currentPage;
 bool changing;
 const string idle="关闭设置后，快捷键生效";
 int U(int v){return (int)Math.Round(scale*v);}
 T Add<T>(Control parent,T item,int x,int y,int w,int h) where T:Control{
  item.SetBounds(U(x),U(y),U(x+w)-U(x),U(y+h)-U(y));
  parent.Controls.Add(item);
  return item;
 }
 Label L(Control parent,string value,int x,int y,int w,int h,int size=14,bool bold=false,bool muted=false,string face="Microsoft YaHei UI"){
  var c=new Label{Text=value,Font=Look.FontOf(size*scale,bold,face),TextAlign=ContentAlignment.MiddleLeft,
   ForeColor=muted?Look.Muted:Look.Ink,BackColor=Color.Transparent,UseMnemonic=false};
  return Add(parent,c,x,y,w,h);
 }
 Flat B(Control parent,string value,int x,int y,int w,int h,Action click,bool link=false){
  var c=new Flat{Text=value,Link=link,Font=Look.FontOf(14*scale)};
  c.Click+=delegate{click();};
  return Add(parent,c,x,y,w,h);
 }
 void DrawRow(Graphics g,int y,string first,string second){
  Look.Round(g,Color.White,0.6f,y,498.7f,134,10,Look.Line);
  using(var line=new Pen(Look.Line))g.DrawLine(line,17,y+67,483,y+67);
  Look.Icon(g,first,18,y+23,Look.Muted);Look.Icon(g,second,18,y+90,Look.Muted);
 }
 void ConfigureStyle(){
  Text="SnapRelay";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  AutoScaleMode=AutoScaleMode.None;
  using(var desktop=Graphics.FromHwnd(IntPtr.Zero))scale=desktop.DpiX/96f;
  scale=Math.Min(scale,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-64)/524f,(Screen.PrimaryScreen.WorkingArea.Width-30)/744f));
  scale=Math.Max(0.8f,scale);
  Font=Look.FontOf(14*scale);ForeColor=Look.Ink;BackColor=Look.Base;
  FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  ClientSize=new Size(U(744),U(524));
  SuspendLayout();
  Add(this,rail,0,0,184,524);rail.BackColor=Look.Rail;
  var logo=new PictureBox{Image=Mark.Render(U(33)),SizeMode=PictureBoxSizeMode.Zoom};
  Add(rail,logo,21,25,33,33);
  L(rail,"SnapRelay",61,23,122,36,19,true,false,"Segoe UI");
  string[] captions={"常规设置","发送记录","Telegram"};
  string[] glyphs={"home","clock","chat"};
  for(int i=0;i<3;i++){
   int j=i;
   nav[i]=B(rail,captions[i],12,91+48*i,160,42,delegate{Page(j);});
   nav[i].Nav=true;nav[i].Glyph=glyphs[i];
   Add(this,pages[i],214,0,500,450);
  }
  tag=L(rail,"未绑定",35,447,140,26,13,false,true);
  L(rail,"版本  1.2.1",19,475,150,26,12,false,true,"Segoe UI");
  rail.Paint+=(s,e)=>{
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var dot=new SolidBrush(chat==""?Look.Muted:Look.Green))e.Graphics.FillEllipse(dot,U(22),U(457),U(7),U(7));
  };
  Sheet home=pages[0];
  home.Draw=g=>{DrawRow(g,100,"shot","clip");DrawRow(g,286,"photo","power");};
  L(home,"常规设置",0,21,400,40,24,true);
  L(home,"快捷键",0,65,200,29,14,true);
  var choose=B(home,"更改组合",394,62,106,32,delegate{ShowCombinations();},true);
  choose.Glyph="down";
  L(home,"框选截图",53,112,220,23,14,true);
  L(home,"松开鼠标即可发送",53,135,220,21,13,false,true);
  L(home,"发送剪贴板",53,179,220,23,14,true);
  L(home,"支持文字、链接、图片和文件",53,202,235,21,13,false,true);
  Add(home,captureKeys,284,117,196,34);Add(home,pasteKeys,284,184,196,34);
  captureKeys.Font=pasteKeys.Font=Look.FontOf(13*scale,true,"Segoe UI");
  keys.Items.AddRange(options);
  keys.SelectedIndexChanged+=delegate{UpdateKeys();};
  combinations.Font=Look.FontOf(14*scale);
  for(int i=0;i<options.Length;i++){
   int j=i;combinations.Items.Add(options[i],null,delegate{keys.SelectedIndex=j;});
  }
  L(home,"偏好设置",0,251,200,29,14,true);
  L(home,"以照片发送",53,298,300,23,14,true);
  L(home,"可能压缩图片，关闭后发送 PNG 原图",53,321,360,21,13,false,true);
  L(home,"开机启动",53,365,300,23,14,true);
  L(home,"登录 Windows 后在系统托盘运行",53,388,350,21,13,false,true);
  Add(home,photo,436,304,48,31);Add(home,auto,436,371,48,31);
  photo.AccessibleName="以照片发送";auto.AccessibleName="登录 Windows 时启动";
  BuildActivity();BuildBinding();
  Add(this,new Panel{BackColor=Look.Line},184,450,560,1);
  status=L(this,idle,214,460,363,52,13,false,true);
  status.TextChanged+=delegate{status.ForeColor=status.Text==idle?Look.Muted:Look.Blue;};
  Add(this,save,594,468,120,37);save.Text="保存并关闭";save.Font=Look.FontOf(14*scale);save.Primary=true;
  ResumeLayout();
 }
 void ShowCombinations(){
  for(int i=0;i<options.Length;i++)((ToolStripMenuItem)combinations.Items[i]).Checked=i==keys.SelectedIndex;
  combinations.Show(pages[0],new Point(U(182),U(96)));
 }
 void UpdateKeys(){
  if(keys.SelectedIndex<0)return;
  string[] parts=options[keys.SelectedIndex].Replace(" ","").Split('/');
  captureKeys.Combination=parts[0];pasteKeys.Combination=keys.SelectedIndex==3?"已禁用":parts[1];
  captureKeys.Invalidate();pasteKeys.Invalidate();
 }
 void Page(int n){
  currentPage=n;
  for(int i=0;i<3;i++){
   pages[i].Visible=i==n;
   nav[i].Chosen=i==n;nav[i].Invalidate();
  }
  if(!busy&&status.Text!=idle)status.Text=idle;
  RefreshBinding();
  RefreshQueue();
 }
 void RefreshBinding(){
  bool known=chat!="";
  tag.Text=known?"Telegram 已绑定":"未绑定 Telegram";
  rail.Invalidate();
  account.Text=known?"私人会话   •••• "+chat.Substring(Math.Max(0,chat.Length-4)):"";
  connected.Visible=known&&!changing;binding.Visible=!known||changing;
  editBinding.Visible=known&&changing;
  save.Visible=currentPage!=2||(known&&!changing);
  if(currentPage==2&&(!known||changing)&&!busy&&status.Text==idle)status.Text="Token 仅在本机加密保存";
 }
 void BuildActivity(){
  Sheet p=pages[1];
  L(p,"发送记录",0,21,350,40,24,true);
  queueLabel=L(p,"",0,65,365,30,14,false,true);
  cancelWaiting=B(p,"取消等待",393,63,107,32,delegate{outbox.ClearPending();},true);
  p.Draw=g=>Look.Round(g,Color.White,0.6f,105,498.7f,286,10,Look.Line);
  Add(p,log,11,117,478,262);
  log.BorderStyle=BorderStyle.None;log.BackColor=Color.White;log.ForeColor=Look.Ink;
  log.Font=Look.FontOf(13*scale);log.IntegralHeight=false;log.DrawMode=DrawMode.OwnerDrawFixed;log.ItemHeight=U(37);
  log.DrawItem+=(s,e)=>{
   if(e.Index<0)return;
   e.DrawBackground();string row=(string)log.Items[e.Index];
   var fg=(e.State&DrawItemState.Selected)!=0?SystemColors.HighlightText:Look.Ink;

   var area=e.Bounds;
   bool selected=(e.State&DrawItemState.Selected)!=0;
   string detail=row.Substring(14);
   Color tone=detail.Contains("已发送")?Look.Green:detail.Contains("已加入")||detail.Contains("已取消")?Look.Blue:Look.Rgb(0xD26319);
   e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
   using(var b=new SolidBrush(tone))e.Graphics.FillEllipse(b,U(9),area.Y+U(15),U(7),U(7));
   var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
   TextRenderer.DrawText(e.Graphics,row.Substring(0,8),log.Font,new Rectangle(U(26),area.Y,U(79),area.Height),selected?fg:Look.Muted,flags);
   TextRenderer.DrawText(e.Graphics,detail,log.Font,new Rectangle(U(110),area.Y,area.Width-U(119),area.Height),fg,flags);
   if(!selected&&e.Index<log.Items.Count-1)using(var pen=new Pen(Look.Line))e.Graphics.DrawLine(pen,7,area.Bottom-1,area.Width-7,area.Bottom-1);
  };
  log.Visible=false;
  noRecords=L(p,"还没有发送记录",100,221,300,48,15,false,true);
  noRecords.TextAlign=ContentAlignment.MiddleCenter;noRecords.BackColor=Color.White;
  L(p,"仅显示本次运行的最近 15 条记录，不记录发送内容。",0,399,500,28,13,false,true);
 }
 void BuildBinding(){
  Sheet p=pages[2];
  L(p,"Telegram",0,21,300,40,26,true,false,"Segoe UI");
  Add(p,binding,0,66,500,372);Add(p,connected,0,66,500,372);
  connected.Draw=g=>{
   Look.Round(g,Color.White,0.6f,12,498.7f,97,10,Look.Line);
   Look.Round(g,Look.Soft,20,37,46,46,23);
   Look.Icon(g,"chat",29,47,Look.Blue,26);
  };
  L(connected,"已绑定 Telegram",84,33,230,25,16,true);
  account=L(connected,"",84,60,240,24,14,false,true);
  B(connected,"更换绑定",371,41,106,37,delegate{changing=true;token.Clear();RefreshBinding();token.Focus();});
  L(connected,"截图和剪贴板内容通过机器人发送至上方会话。",0,135,500,26,14);
  L(connected,"解除绑定仅清除本机凭据，不会删除 Telegram 中的消息。",0,166,500,26,13,false,true);
  removeBinding=B(connected,"解除绑定",0,215,108,37,delegate{Unbind();});
  editBinding=B(binding,"取消更换",389,0,111,33,delegate{if(!busy){token.Text=secret;changing=false;Page(2);}},true);
  L(binding,"绑定机器人",0,0,260,32,16,true);
  L(binding,"在 Telegram 向 @BotFather 发送 /newbot，创建专用机器人。",0,39,500,29,14,false,true);
  L(binding,"1   粘贴机器人 Token",0,88,420,25,14,true);
  binding.Draw=g=>{
   Look.Round(g,Color.White,0.6f,122,498.7f,42,7,token.Focused?Look.Blue:Look.Line);
   Look.Round(g,Color.White,0.6f,254,498.7f,46,7,Look.Line);
  };
  token.BorderStyle=BorderStyle.None;token.Font=Look.FontOf(15*scale,false,"Segoe UI");
  Add(binding,token,14,133,470,23);
  token.Enter+=delegate{binding.Invalidate();};token.Leave+=delegate{binding.Invalidate();};
  L(binding,"2   将配对码发送给新机器人",0,190,465,26,14,true);
  L(binding,"打开与新机器人的私聊，点击「开始」，再单独发送下方代码。",0,218,500,25,14,false,true);
  var pin=new TextBox{Text=code,ReadOnly=true,BackColor=Color.White,BorderStyle=BorderStyle.None,Font=Look.FontOf(19*scale,true,"Consolas")};
  Add(binding,pin,14,266,270,30);
  copyCode=B(binding,"复制配对码",368,260,124,34,delegate{
   try{Clipboard.SetText(code);status.Text="配对码已复制，请发送给新机器人。";}catch{status.Text="剪贴板正忙，请手动复制配对码。";}
  });
  copyCode.Glyph="copy";
  Add(binding,pair,367,326,133,38);pair.Text="验证并绑定";pair.Primary=true;pair.Font=Look.FontOf(14*scale);
  pair.Click+=async delegate{await Pair();};
 }
 void Unbind(){
  if(busy||outbox.Count>0){Tip("请等配对或发送完成后再解除绑定");return;}
  if(MessageBox.Show("删除本机保存的绑定信息？","SnapRelay",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
  try{File.Delete(path);secret=chat=token.Text="";changing=false;Hotkeys();OpenSettings();Page(2);}
  catch{Tip("无法清除本机设置");}
 }
}
