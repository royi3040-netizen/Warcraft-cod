using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
namespace PrsfAutoType {
 public class Editor:Form {
  public Entry Result; readonly Entry original; readonly List<Entry> all; readonly int game;
  readonly TextBox name=new TextBox(),code=new TextBox(),key=new TextBox(),note=new TextBox();readonly CheckBox before=new CheckBox(),after=new CheckBox();
  public Editor(Entry e,List<Entry> entries,int g){original=e;all=entries;game=g;Text=e==null?"➕ הוספת קוד":"✏ עריכת קוד";Font=new Font("Arial",11);StartPosition=FormStartPosition.CenterParent;Size=new Size(600,430);MinimumSize=new Size(520,400);RightToLeft=RightToLeft.Yes;ShowInTaskbar=false;
   TableLayoutPanel p=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(15),ColumnCount=2,RowCount=8};p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,130));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));for(int i=0;i<8;i++)p.RowStyles.Add(new RowStyle(SizeType.Absolute,i==3?70:38));Controls.Add(p);
   Add(p,0,"שם הפעולה",name);Add(p,1,"הטקסט המדויק",code);Add(p,2,"מקש קיצור",key);Add(p,3,"הערה",note);code.RightToLeft=RightToLeft.No;key.RightToLeft=RightToLeft.No;note.Multiline=true;key.MaxLength=50;code.MaxLength=1000;name.MaxLength=100;
   before.Text="Enter לפני ההקלדה";before.AutoSize=true;after.Text="Enter אחרי ההקלדה";after.AutoSize=true;p.Controls.Add(before,1,4);p.Controls.Add(after,1,5);
   Label hint=new Label{Text="למשל: F6 או Ctrl+Shift+F6. ריק = ללא קיצור.",AutoSize=true};p.Controls.Add(hint,1,6);FlowLayoutPanel bar=new FlowLayoutPanel{Dock=DockStyle.Fill};Button save=new Button{Text="💾 שמירה",AutoSize=true},cancel=new Button{Text="✖ ביטול",AutoSize=true,DialogResult=DialogResult.Cancel};bar.Controls.AddRange(new Control[]{save,cancel});p.Controls.Add(bar,1,7);AcceptButton=save;CancelButton=cancel;save.Click+=(o,a)=>Commit();
   if(e!=null){name.Text=e.Name;code.Text=e.Code;key.Text=e.Hotkey;note.Text=e.Note;before.Checked=e.Before;after.Checked=e.After;}else{before.Checked=true;after.Checked=true;}
  }
  void Add(TableLayoutPanel p,int r,string t,TextBox f){p.Controls.Add(new Label{Text=t,AutoSize=true,Anchor=AnchorStyles.Right},0,r);f.Dock=DockStyle.Fill;p.Controls.Add(f,1,r);}
  void Error(string message){MessageBox.Show(this,message,"בדיקה",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  void Commit(){if(String.IsNullOrWhiteSpace(name.Text)||String.IsNullOrWhiteSpace(code.Text)){Error("יש למלא שם וטקסט.");return;}string hot=key.Text.Trim();uint m,k;if(hot.Length>0){if(!Keyboard.Parse(hot,out m,out k)||Keyboard.Emergency(m,k)){Error("מקש קיצור לא תקין או שמור לעצירת חירום.");return;}foreach(Entry e in all){uint em,ek;if(e!=original&&e.Game==game&&Keyboard.Parse(e.Hotkey,out em,out ek)&&m==em&&k==ek){Error("מקש זה כבר משויך ל-"+e.Name);return;}}}Result=new Entry{Game=game,Name=name.Text.Trim(),Code=code.Text,Hotkey=hot,Note=note.Text,Before=before.Checked,After=after.Checked};DialogResult=DialogResult.OK;Close();}
 }
}
