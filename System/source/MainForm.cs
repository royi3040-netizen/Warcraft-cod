using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
namespace PrsfAutoType {
 public static class Program {
  public static void Run(string root) {Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new MainForm(root));}
 }
 public class MainForm:Form {
  readonly string root; Settings s; readonly ActionIcons actionIcons;
  readonly ScrollGrid grid=new ScrollGrid(); readonly Button[] gameTabs=new Button[3]; int selectedGame=2; readonly GridScroll scroll=new GridScroll();
  readonly TextBox search=new TextBox(),target=new TextBox(); readonly DarkNumber delay=new DarkNumber(),chat=new DarkNumber();
  readonly DarkChoice inputMode=new DarkChoice(); readonly CheckBox dark=new CheckBox();
  readonly Label status=new Label(), count=new Label(); readonly Button arm=new Button(); readonly NotifyIcon tray=new NotifyIcon();
  readonly Dictionary<int,Entry> registrations=new Dictionary<int,Entry>(); readonly List<int> ids=new List<int>();
  bool ready,armed,closing,busy,capturing,shortcutsWanted; int generation; readonly System.Windows.Forms.Timer countdown=new System.Windows.Forms.Timer(); int remaining; Entry pending;
  public MainForm(string path) {
   root=path; s=Store.Load(root); shortcutsWanted=s.ShortcutsEnabled; actionIcons=new ActionIcons(root);
   if(s.InputRevision<1){if(s.InputMode==0&&!s.Unicode)s.InputMode=1;s.InputRevision=1;}
   // Repair the 1.2.x automatic WM_CHAR migration once. Future manual choices are retained.
   if(s.InputRevision<3){if(s.InputMode==3){s.InputMode=1;s.Unicode=false;Log("Input settings migration: WM_CHAR -> Scan Code (mode=1)");}s.InputRevision=3;}
   Text="PrsfAutoType  |  Warcraft Edition  1.2.5"; Size=new Size(1275,820); MinimumSize=new Size(1050,700); StartPosition=FormStartPosition.CenterScreen; ShowInTaskbar=true; TopMost=false; Font=new Font("Arial",10); RightToLeft=RightToLeft.Yes;

   TableLayoutPanel main=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,Padding=new Padding(14)};
   main.RowStyles.Add(new RowStyle(SizeType.Absolute,78));
   main.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
   main.RowStyles.Add(new RowStyle(SizeType.Absolute,128));
   main.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   main.RowStyles.Add(new RowStyle(SizeType.Absolute,56));
   main.RowStyles.Add(new RowStyle(SizeType.Absolute,56));
   main.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
   Controls.Add(main);

   Panel titleCard=Card(); titleCard.Padding=new Padding(12,5,12,5);
   TableLayoutPanel heading=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};
   heading.RowStyles.Add(new RowStyle(SizeType.Absolute,32)); heading.RowStyles.Add(new RowStyle(SizeType.Percent,100));
   Label title=new Label{Text="PrsfAutoType",Dock=DockStyle.Fill,Font=new Font("Arial",18,FontStyle.Bold),TextAlign=ContentAlignment.MiddleRight,Margin=Padding.Empty};
   Label subtitle=new Label{Text="ספריית קודים ל-Warcraft I, II, III  •  משחק יחיד",Dock=DockStyle.Fill,Font=new Font("Arial",10),TextAlign=ContentAlignment.MiddleRight,Margin=Padding.Empty};
   heading.Controls.Add(title,0,0); heading.Controls.Add(subtitle,0,1); titleCard.Controls.Add(heading); main.Controls.Add(titleCard,0,0);

   selectedGame=Math.Max(1,Math.Min(3,s.Game));
   TableLayoutPanel nav=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,RightToLeft=RightToLeft.No,Margin=new Padding(3,2,3,4)};
   string[] names={"⚔  Warcraft I", "♜  Warcraft II", "✦  Warcraft III"};
   for(int i=0;i<3;i++){nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.3333f));int g=i+1;Button tab=Btn(names[i],()=>SelectGame(g));tab.Dock=DockStyle.Fill;tab.AutoSize=false;tab.Font=new Font("Arial",11,FontStyle.Bold);tab.Margin=new Padding(0,0,5,0);gameTabs[i]=tab;nav.Controls.Add(tab,i,0);}
   main.Controls.Add(nav,0,1);

   Panel topCard=Card(); topCard.Padding=new Padding(10,4,10,4);
   TableLayoutPanel top=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=4,RowCount=2,RightToLeft=RightToLeft.Yes,Margin=Padding.Empty};
   for(int i=0;i<4;i++)top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,25));
   top.RowStyles.Add(new RowStyle(SizeType.Percent,50));top.RowStyles.Add(new RowStyle(SizeType.Percent,50));
   count.TextAlign=ContentAlignment.MiddleCenter;count.Dock=DockStyle.Fill;
   target.RightToLeft=RightToLeft.No; target.Text=s.Target;
   inputMode.Items.AddRange(new string[]{"מקשים (VK+Scan)","Scan Code - משחקים","Unicode","הודעות טקסט (WM_CHAR)"});inputMode.SelectedIndex=s.Unicode?2:Math.Max(0,Math.Min(3,s.InputMode));
   delay.Minimum=5;delay.Maximum=500;delay.Value=Math.Max(5,Math.Min(500,s.Delay));
   chat.Minimum=50;chat.Maximum=2000;chat.Increment=25;chat.Value=Math.Max(50,Math.Min(2000,s.ChatDelay));
   dark.Text="מצב כהה";dark.AutoSize=false;dark.Checked=s.Dark;
   top.Controls.Add(Field("רשומות",count),0,0);top.Controls.Add(Field("חיפוש",search),1,0);top.Controls.Add(Field("חלון יעד",target),2,0);top.Controls.Add(Field("שיטת הקלדה",inputMode),3,0);
   top.Controls.Add(Field("תצוגה",dark),0,1);top.Controls.Add(Field("השהיה בין אותיות (ms)",delay),1,1);top.Controls.Add(Field("השהיית צ'אט (ms)",chat),2,1);
   Label hint=new Label{Text="Scan Code מומלץ למשחקים",TextAlign=ContentAlignment.MiddleCenter,AutoEllipsis=true};top.Controls.Add(Field("מהירות",hint),3,1);
   topCard.Controls.Add(top); main.Controls.Add(topCard,0,2);

   grid.Dock=DockStyle.Fill; grid.ReadOnly=true; grid.AllowUserToAddRows=false; grid.AllowUserToDeleteRows=false; grid.AllowUserToResizeRows=false; grid.RowHeadersVisible=false; grid.SelectionMode=DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect=false; grid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill; grid.RowTemplate.Height=35; grid.RightToLeft=RightToLeft.Yes; grid.ScrollBars=ScrollBars.None; grid.BorderStyle=BorderStyle.None; grid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal; grid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.Single;
   grid.Columns.Add("name","פעולה"); grid.Columns.Add("code","קוד להקלדה");
   DataGridViewImageColumn icons=new DataGridViewImageColumn{ Name="icons", HeaderText="סמלים", AutoSizeMode=DataGridViewAutoSizeColumnMode.None, Width=106, MinimumWidth=106, Resizable=DataGridViewTriState.False, ImageLayout=DataGridViewImageCellLayout.Normal, SortMode=DataGridViewColumnSortMode.NotSortable };
   icons.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter; icons.DefaultCellStyle.NullValue=null; grid.Columns.Add(icons); grid.ShowCellToolTips=true;
   grid.Columns.Add("hotkey","מקש קיצור"); grid.Columns.Add("note","הערות");
   grid.Columns["name"].FillWeight=25; grid.Columns["code"].FillWeight=31; grid.Columns["hotkey"].FillWeight=17; grid.Columns["note"].FillWeight=27; grid.Columns["code"].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft; grid.Columns["hotkey"].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
   Panel gridCard=Card(); gridCard.Padding=new Padding(8); TableLayoutPanel gridLayout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,RightToLeft=RightToLeft.No,Margin=Padding.Empty};gridLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,14));gridLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroll.Dock=DockStyle.Fill;scroll.Margin=new Padding(0,grid.ColumnHeadersHeight,3,0);grid.Margin=Padding.Empty;gridLayout.Controls.Add(scroll,0,0);gridLayout.Controls.Add(grid,1,0);gridCard.Controls.Add(gridLayout);scroll.Bind(grid); main.Controls.Add(gridCard,0,3);

   FlowLayoutPanel actions=ToolRow();
   actions.Controls.AddRange(new Control[]{Btn("➕ הוספה",()=>Edit(null)),Btn("✏ עריכה",()=>{if(Selected()!=null)Edit(Selected());}),Btn("🗑 מחיקה",Delete),Btn("↺ שחזור קודים",Reset),Btn("⏳ הקלד נבחר בעוד 5 שניות",SendSelected),Btn("🎯 זהה חלון משחק",CaptureWindow)});
   main.Controls.Add(actions,0,4);

   FlowLayoutPanel activate=ToolRow();
   arm.Text="▶ הפעל ברקע"; arm.AutoSize=true; arm.Height=36; arm.Click+=(o,e)=>{if(armed||shortcutsWanted)DisableShortcuts("מושבת");else EnableShortcuts();};
   activate.Controls.AddRange(new Control[]{arm,Btn("💾 שמור הגדרות",()=>{Save();status.Text=armed?"ההגדרות נשמרו • הקיצורים פעילים":"ההגדרות נשמרו";}),Btn("📄 יומן בדיקה",OpenLog),Btn("🔤 בדיקת אותיות בלבד",TestText),Lab("עצירת חירום: Ctrl+Shift+F4")});
   main.Controls.Add(activate,0,5);

   status.Dock=DockStyle.Fill; status.TextAlign=ContentAlignment.MiddleRight; status.Text="מוכן • בחר כרטיסיית משחק, הגדר קוד והפעל ברקע."; main.Controls.Add(status,0,6);

   tray.Icon=SystemIcons.Application; tray.Text="PrsfAutoType"; tray.Visible=true;
   ContextMenuStrip menu=new ContextMenuStrip(); menu.Items.Add("פתח",null,(o,e)=>Restore()); menu.Items.Add("עצור קיצורים",null,(o,e)=>DisableShortcuts("מושבת")); menu.Items.Add("יציאה",null,(o,e)=>{closing=true;Close();}); tray.ContextMenuStrip=menu; tray.DoubleClick+=(o,e)=>Restore();

   search.TextChanged+=(o,e)=>RefreshGrid();
   target.TextChanged+=(o,e)=>Changed(); delay.ValueChanged+=(o,e)=>Changed(); chat.ValueChanged+=(o,e)=>Changed(); inputMode.SelectedIndexChanged+=(o,e)=>Changed(); dark.CheckedChanged+=(o,e)=>{Changed();Theme(this);};
   grid.CellDoubleClick+=(o,e)=>{if(e.RowIndex>=0&&Selected()!=null)Edit(Selected());};
   countdown.Interval=1000; countdown.Tick+=(o,e)=>{if(--remaining>0){status.Text=(capturing?"זיהוי חלון בעוד ":"הקלדה בעוד ")+remaining+" שניות • עבור למשחק"+(!capturing&&pending!=null&&!pending.Before&&!pending.After?" ופתח Message ידנית":"");return;}countdown.Stop();if(capturing){capturing=false;try{FinishCapture();}finally{ResumeShortcuts();}return;}Entry item=pending;pending=null;StartTyping(item,0,true);};
   FormClosing+=(o,e)=>{closing=true;Disarm("יציאה");Save();tray.Visible=false;tray.Dispose();};

   FormClosed+=(o,e)=>{grid.Rows.Clear();actionIcons.Dispose();};
   ready=true; RefreshGrid(); Theme(this); Save(); Shown+=(o,e)=>{WindowTheme.Apply(this,s.Dark);if(shortcutsWanted)Arm();};
  }
  int CurrentGame(){return selectedGame;}
  void SelectGame(int game){if(game==selectedGame)return;Disarm("המשחק הוחלף");selectedGame=game;s.Game=game;Save();RefreshGrid();PaintTabs();ResumeShortcuts();}
  void PaintTabs(){for(int i=0;i<gameTabs.Length;i++){Button b=gameTabs[i];if(b==null)continue;bool active=i+1==selectedGame;b.BackColor=active?(s.Dark?Color.FromArgb(38,77,129):Color.FromArgb(209,227,252)):(s.Dark?Color.FromArgb(28,37,53):Color.FromArgb(232,237,245));b.FlatAppearance.BorderColor=active?Color.FromArgb(70,139,230):(s.Dark?Color.FromArgb(52,64,82):Color.FromArgb(194,205,220));b.FlatAppearance.BorderSize=active?2:1;b.AccessibleDescription=active?"נבחר":"בחר משחק";}}
  Control Field(string name,Control value){TableLayoutPanel p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=new Padding(5,0,5,3)};p.RowStyles.Add(new RowStyle(SizeType.Absolute,19));p.RowStyles.Add(new RowStyle(SizeType.Percent,100));Label l=new Label{Text=name,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight,Margin=Padding.Empty,AutoEllipsis=true};value.Dock=DockStyle.Fill;value.Margin=new Padding(0,1,0,0);p.Controls.Add(l,0,0);p.Controls.Add(value,0,1);return p;}
  Panel Card(){return new Panel{Dock=DockStyle.Fill,Padding=new Padding(12),BorderStyle=BorderStyle.FixedSingle};}
  FlowLayoutPanel ToolRow(){return new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=true,AutoScroll=false,Padding=new Padding(0,7,0,0)};}
  Label Lab(string t){return new Label{Text=t,AutoSize=true,Margin=new Padding(4,10,6,0)};}
  Label HeadLabel(string t){return new Label{Text=t,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleRight,Margin=new Padding(4,6,4,0)};}
  Button Btn(string t,Action action){Button b=new Button{Text=t,AutoSize=true,Height=36,Padding=new Padding(8,0,8,0),Margin=new Padding(4,0,4,0)};b.Click+=(o,e)=>action();return b;}
  void Theme(Control c){
   Color bg=s.Dark?Color.FromArgb(19,25,38):Color.FromArgb(244,246,250), fg=s.Dark?Color.FromArgb(236,240,248):Color.FromArgb(27,35,48), field=s.Dark?Color.FromArgb(32,41,56):Color.White, panel=s.Dark?Color.FromArgb(24,32,46):Color.FromArgb(252,253,255), accent=Color.FromArgb(38,99,190);
   c.BackColor=(c is TextBox||c is ComboBox||c is NumericUpDown)?field:bg; c.ForeColor=fg;
   if(c is Panel){c.BackColor=panel;}
   
   if(c is Button){Button b=(Button)c;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Color.FromArgb(92,112,145);b.BackColor=s.Dark?Color.FromArgb(43,61,86):Color.FromArgb(221,233,250);}
   if(c is CheckBox){((CheckBox)c).BackColor=panel;}
   if(c is DataGridView){DataGridView g=(DataGridView)c;g.BackgroundColor=panel;g.GridColor=s.Dark?Color.FromArgb(54,64,78):Color.Gainsboro;g.EnableHeadersVisualStyles=false;g.ColumnHeadersDefaultCellStyle.BackColor=field;g.ColumnHeadersDefaultCellStyle.ForeColor=fg;g.ColumnHeadersDefaultCellStyle.SelectionBackColor=field;g.ColumnHeadersDefaultCellStyle.SelectionForeColor=fg;g.DefaultCellStyle.BackColor=field;g.DefaultCellStyle.ForeColor=fg;g.DefaultCellStyle.SelectionBackColor=accent;g.DefaultCellStyle.SelectionForeColor=Color.White;g.AlternatingRowsDefaultCellStyle.BackColor=s.Dark?Color.FromArgb(26,34,49):Color.FromArgb(248,250,254);}
   foreach(Control ch in c.Controls)Theme(ch);
   if(c is DarkChoice)((DarkChoice)c).Apply(s.Dark);
   if(c is DarkNumber)((DarkNumber)c).Apply(s.Dark);
   if(c is GridScroll)((GridScroll)c).Apply(s.Dark);
   if(c is Form){WindowTheme.Apply((Form)c,s.Dark);if(c==this)PaintTabs();}
  }
  void Changed(){if(!ready)return;Interlocked.Increment(ref generation);Save();if(!capturing&&pending==null)status.Text=armed?"ההגדרות נשמרו • הקיצורים פעילים":"ההגדרות נשמרו";}
  void Save(){try{s.ShortcutsEnabled=shortcutsWanted;s.Game=CurrentGame();s.Target=target.Text.Trim();s.Delay=(int)delay.Value;s.ChatDelay=(int)chat.Value;s.InputMode=inputMode.SelectedIndex;s.InputRevision=3;s.Unicode=s.InputMode==2;s.Dark=dark.Checked;Store.Save(root,s);}catch(Exception e){status.Text="שגיאת שמירה: "+e.Message;}}
  Entry Selected(){return grid.SelectedRows.Count==0?null:grid.SelectedRows[0].Tag as Entry;}
  void RefreshGrid(){grid.Rows.Clear();string q=search.Text.Trim();foreach(Entry e in s.Entries.Where(x=>x.Game==CurrentGame())){string kind=ActionIcons.Kind(e), category=ActionIcons.Label(kind);if((e.Name+" "+e.Code+" "+e.Hotkey+" "+e.Note+" "+category).IndexOf(q,StringComparison.OrdinalIgnoreCase)<0)continue;int r=grid.Rows.Add(e.Name,e.Code,actionIcons.Get(kind),e.Hotkey,e.Note);grid.Rows[r].Tag=e;grid.Rows[r].Cells["icons"].ToolTipText=category+" — "+e.Name;}count.Text=grid.Rows.Count+" רשומות";scroll.Invalidate();}
  void Edit(Entry old){Disarm("עריכת קוד");try{using(Editor dlg=new Editor(old,s.Entries,CurrentGame())){Theme(dlg);if(dlg.ShowDialog(this)!=DialogResult.OK)return;if(old==null)s.Entries.Add(dlg.Result);else{int n=s.Entries.IndexOf(old);s.Entries[n]=dlg.Result;}Save();RefreshGrid();status.Text="הקוד נשמר";}}finally{ResumeShortcuts();}}
  void Delete(){Entry e=Selected();if(e==null)return;if(MessageBox.Show(this,"למחוק את "+e.Name+"?","מחיקה",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;Disarm("קוד נמחק");s.Entries.Remove(e);Save();RefreshGrid();ResumeShortcuts();}
  void Reset(){if(MessageBox.Show(this,"לשחזר את קודי ברירת המחדל במשחק הנבחר? שינויים אישיים במשחק זה יימחקו.","שחזור",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;Disarm("שוחזרו ברירות המחדל");int g=CurrentGame();s.Entries.RemoveAll(x=>x.Game==g);s.Entries.AddRange(Store.Defaults(root).Entries.Where(x=>x.Game==g));Save();RefreshGrid();ResumeShortcuts();}
  void EnableShortcuts(){shortcutsWanted=true;Save();Arm();}
  void DisableShortcuts(string message){shortcutsWanted=false;Disarm(message);Save();}
  void ResumeShortcuts(){if(shortcutsWanted&&!closing)Arm();}
  bool Register(int id,uint m,uint k){
   if(!Keyboard.RegisterHotKey(Handle,id,m|0x4000,k)){int error=System.Runtime.InteropServices.Marshal.GetLastWin32Error();Log("RegisterHotKey FAILED | id="+id+" | mod="+m+" | vk="+k+" | error="+error);return false;}
   ids.Add(id);Log("RegisterHotKey OK | id="+id+" | mod="+m+" | vk="+k);return true;
  }
  bool Arm(){
   Disarm("מפעיל קיצורים");
   Log("Arm requested | game="+CurrentGame()+" | target="+s.Target+" | mode="+s.InputMode);
   if(String.IsNullOrWhiteSpace(s.Target)){return ArmFailed("יש להגדיר חלון יעד לפני הפעלת קיצורים.");}
   if(!Register(1,6,115)){return ArmFailed("מקש עצירת החירום תפוס. סגור גרסאות אחרות של התוכנה ונסה שוב.");}
   int id=10;List<string> failures=new List<string>();
   foreach(Entry e in s.Entries.Where(x=>x.Game==CurrentGame()&&!String.IsNullOrWhiteSpace(x.Hotkey))){
    uint m,k;if(!Keyboard.Parse(e.Hotkey,out m,out k)||Keyboard.Emergency(m,k)||!Register(id,m,k)){failures.Add(e.Hotkey);continue;}
    registrations[id++]=e;Log("Hotkey registered: "+e.Hotkey+" | "+e.Name);
   }
   if(registrations.Count==0)return ArmFailed(failures.Count==0?"אין קיצורים מוגדרים למשחק הנבחר.":"לא ניתן לרשום קיצורים. סגור גרסאות אחרות ובדוק את היומן.");
   armed=true;arm.Text="⏹ השבת קיצורים";status.Text="פעיל • "+registrations.Count+" קיצורים למשחק הנבחר • עבור למשחק";tray.Text="PrsfAutoType - Active";
   if(failures.Count>0){status.Text+=" • לא נרשמו: "+String.Join(", ",failures);Log("Hotkey registration failed: "+String.Join(", ",failures));}
   Log("Armed | registered="+registrations.Count);return true;
  }
  bool ArmFailed(string message){shortcutsWanted=false;Disarm(message);Save();Log("Arm FAILED | "+message);return false;}
  void Disarm(string message){Interlocked.Increment(ref generation);countdown.Stop();pending=null;capturing=false;armed=false;foreach(int id in ids)Keyboard.UnregisterHotKey(Handle,id);ids.Clear();registrations.Clear();arm.Text="▶ הפעל ברקע";status.Text=message;tray.Text="PrsfAutoType";Log("Shortcuts unregistered | "+message);}
  void Restore(){Show();WindowState=FormWindowState.Normal;Activate();}
  protected override void WndProc(ref Message m){if(m.Msg==0x0312){int id=m.WParam.ToInt32();if(id==1){DisableShortcuts("עצירת חירום");return;}Entry e;if(armed&&registrations.TryGetValue(id,out e)){uint vk=(uint)((m.LParam.ToInt64()>>16)&65535);Log("Hotkey: "+e.Hotkey);StartTyping(e,vk,false);return;}}base.WndProc(ref m);}
  string LogPath(){return Path.Combine(root,"data","diagnostics.txt");}
  void Log(string msg){try{File.AppendAllText(LogPath(),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" | "+msg+Environment.NewLine);}catch{}}
  void OpenLog(){try{if(!File.Exists(LogPath()))Log("Diagnostics started");Process.Start("notepad.exe", "\""+LogPath()+"\"");}catch(Exception ex){status.Text=ex.Message;}}
  void CaptureWindow(){if(busy||capturing)return;Disarm("מזהה חלון בעוד 5 שניות");capturing=true;remaining=5;Log("Window capture started");countdown.Stop();countdown.Start();}
  void FinishCapture(){IntPtr h=Keyboard.GetForegroundWindow();string p=Keyboard.ProcessName(h);Log("Capture: "+Keyboard.Describe(h));if(h==Handle||String.IsNullOrWhiteSpace(p)||p.Equals("powershell",StringComparison.OrdinalIgnoreCase)||p.Equals("explorer",StringComparison.OrdinalIgnoreCase)){Restore();status.Text="לא זוהה חלון משחק. נסה שוב.";return;}Restore();if(MessageBox.Show(this,"האם זה חלון המשחק?\n"+Keyboard.Describe(h),"אישור חלון יעד",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes){status.Text="זיהוי בוטל";return;}target.Text="exe:"+p;Save();status.Text="חלון יעד נשמר.";}
  void SendSelected(){Entry e=Selected();if(e==null||busy||capturing)return;Schedule(e,"עבור למשחק עם שורת הודעות סגורה. הקלדה בעוד 5 שניות.");}
  void TestText(){Entry e=Selected();if(e==null||busy||capturing)return;Entry test=new Entry{Game=e.Game,Name="בדיקת אותיות בלבד: "+e.Name,Code=e.Code,Before=false,After=false};Schedule(test,"עבור למשחק ופתח Message באמצעות Enter ידנית. בדיקה בעוד 5 שניות.");}
  void Schedule(Entry e,string message){Save();capturing=false;pending=e;remaining=5;status.Text=message;Log("Timed test scheduled: "+e.Name+" | before="+e.Before+" | after="+e.After);countdown.Stop();countdown.Start();}
  void StartTyping(Entry e,uint key,bool timed){if(e==null||busy||(!armed&&!timed)){Log("Typing skipped | busy="+busy+" | armed="+armed+" | timed="+timed);return;}IntPtr h=Keyboard.GetForegroundWindow();Log("Target check: "+Keyboard.Describe(h)+" | configured="+s.Target);if(h==Handle||!Keyboard.Match(h,s.Target)){status.Text="לא נשלח: החלון הפעיל אינו תואם ליעד. השתמש בזיהוי חלון משחק.";Log(status.Text);if(!Visible)tray.ShowBalloonTip(3500,"PrsfAutoType",status.Text,ToolTipIcon.Warning);return;}busy=true;int token=Interlocked.CompareExchange(ref generation,0,0);int d=s.Delay,c=s.ChatDelay,u=s.InputMode;status.Text="מקליד: "+e.Name;Log("Sending: "+e.Name+" | mode="+u+" | before="+e.Before+" | after="+e.After);Thread worker=new Thread(()=>{string result;try{Keyboard.Type(e,h,d,c,u,key,()=>Interlocked.CompareExchange(ref generation,0,0)!=token,Log);result="נשלח ל-Windows: "+e.Name+" (יש לבדוק במשחק)";}catch(Exception ex){result=ex.Message;}try{if(!closing)BeginInvoke((Action)(()=>{busy=false;status.Text=result;Log(result);if(!Visible)tray.ShowBalloonTip(3500,"PrsfAutoType",result,result.StartsWith("נשלח")?ToolTipIcon.Info:ToolTipIcon.Warning);}));}catch(InvalidOperationException){} });worker.IsBackground=true;worker.Start();}
 }
}
