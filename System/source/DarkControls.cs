using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace PrsfAutoType {
 public static class WindowTheme {
  [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int attr,ref int value,int size);
  public static void Apply(Form form,bool dark){
   if(!form.IsHandleCreated){form.HandleCreated+=(o,e)=>Apply(form,dark);return;}
   try{int val=dark?1:0;if(DwmSetWindowAttribute(form.Handle,20,ref val,4)!=0)DwmSetWindowAttribute(form.Handle,19,ref val,4);}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  }
 }
 public class DarkChoice:Button {
  public readonly List<string> Items=new List<string>();
  int selected=-1;bool darkMode=true;
  public event EventHandler SelectedIndexChanged;
  public int SelectedIndex {get{return selected;}set{if(value<0||value>=Items.Count||selected==value)return;selected=value;Text=Items[value]+"  ▾";if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
  public DarkChoice(){FlatStyle=FlatStyle.Flat;AutoSize=false;TextAlign=ContentAlignment.MiddleCenter;Click+=(o,e)=>OpenChoices();}
  public void Apply(bool dark){darkMode=dark;BackColor=dark?Color.FromArgb(32,41,56):Color.White;ForeColor=dark?Color.FromArgb(236,240,248):Color.FromArgb(27,35,48);FlatAppearance.BorderColor=dark?Color.FromArgb(64,78,99):Color.FromArgb(180,193,212);FlatAppearance.MouseOverBackColor=dark?Color.FromArgb(44,58,78):Color.FromArgb(231,239,251);FlatAppearance.MouseDownBackColor=FlatAppearance.MouseOverBackColor;}
  void OpenChoices(){ContextMenuStrip menu=new ContextMenuStrip();menu.ShowImageMargin=false;menu.ShowCheckMargin=false;menu.RightToLeft=RightToLeft.Yes;menu.Renderer=new ToolStripProfessionalRenderer(new ChoiceColors(darkMode));menu.BackColor=BackColor;menu.ForeColor=ForeColor;menu.Font=Font;menu.MinimumSize=new Size(Width,0);for(int i=0;i<Items.Count;i++){int n=i;ToolStripMenuItem item=new ToolStripMenuItem((i==selected?"✓  ":"    ")+Items[i]);item.ForeColor=ForeColor;item.BackColor=BackColor;item.Click+=(o,e)=>SelectedIndex=n;menu.Items.Add(item);}menu.Closed+=(o,e)=>menu.Dispose();menu.Show(this,new Point(0,Height));}
  class ChoiceColors:ProfessionalColorTable {readonly bool dark;public ChoiceColors(bool d){dark=d;UseSystemColors=false;}Color Bg{get{return dark?Color.FromArgb(32,41,56):Color.White;}}Color Sel{get{return dark?Color.FromArgb(43,70,110):Color.FromArgb(213,230,252);}}public override Color ToolStripDropDownBackground{get{return Bg;}}public override Color MenuBorder{get{return dark?Color.FromArgb(64,78,99):Color.LightSteelBlue;}}public override Color MenuItemSelected{get{return Sel;}}public override Color MenuItemSelectedGradientBegin{get{return Sel;}}public override Color MenuItemSelectedGradientEnd{get{return Sel;}}public override Color MenuItemBorder{get{return Sel;}}}
 }
 public class DarkNumber:UserControl {
  readonly TextBox text=new TextBox();readonly Button minus=new Button(),plus=new Button();decimal current;bool updating;
  public decimal Minimum{get;set;} public decimal Maximum{get;set;} public decimal Increment{get;set;}
  public event EventHandler ValueChanged;
  public decimal Value{get{return current;}set{SetValue(value,true);}}
  public DarkNumber(){Maximum=100;Increment=1;RightToLeft=RightToLeft.No;MinimumSize=new Size(80,25);TableLayoutPanel p=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,Margin=Padding.Empty,RightToLeft=RightToLeft.No};p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,26));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,26));minus.Text="−";plus.Text="+";foreach(Button b in new[]{minus,plus}){b.Dock=DockStyle.Fill;b.Margin=Padding.Empty;b.FlatStyle=FlatStyle.Flat;b.TabStop=false;b.Padding=Padding.Empty;}text.Dock=DockStyle.Fill;text.Margin=new Padding(3,2,3,0);text.TextAlign=HorizontalAlignment.Center;text.BorderStyle=BorderStyle.FixedSingle;p.Controls.Add(minus,0,0);p.Controls.Add(text,1,0);p.Controls.Add(plus,2,0);Controls.Add(p);minus.Click+=(o,e)=>Value=Value-Increment;plus.Click+=(o,e)=>Value=Value+Increment;text.TextChanged+=(o,e)=>{decimal v;if(!updating&&Decimal.TryParse(text.Text,out v)&&v>=Minimum&&v<=Maximum)SetValue(v,false);};text.Leave+=(o,e)=>Commit();text.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter){Commit();e.SuppressKeyPress=true;}else if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down){Value=Value+(e.KeyCode==Keys.Up?Increment:-Increment);e.SuppressKeyPress=true;}};}
  void Commit(){decimal v;if(!Decimal.TryParse(text.Text,out v))v=current;SetValue(v,true);}
  void SetValue(decimal value,bool display){decimal v=Math.Max(Minimum,Math.Min(Maximum,value));bool changed=v!=current;current=v;if(display){updating=true;text.Text=v.ToString();updating=false;}if(changed&&ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}
  public void Apply(bool dark){Color bg=dark?Color.FromArgb(32,41,56):Color.White,fg=dark?Color.FromArgb(236,240,248):Color.FromArgb(27,35,48),border=dark?Color.FromArgb(64,78,99):Color.FromArgb(180,193,212);BackColor=bg;text.BackColor=bg;text.ForeColor=fg;foreach(Button b in new[]{minus,plus}){b.BackColor=bg;b.ForeColor=fg;b.FlatAppearance.BorderColor=border;b.FlatAppearance.MouseOverBackColor=dark?Color.FromArgb(44,58,78):Color.FromArgb(231,239,251);}}
 }
 public class ScrollGrid:DataGridView {
  internal GridScroll Bar;
  protected override void OnMouseWheel(MouseEventArgs e){if(Bar!=null){Bar.MoveBy(-Math.Sign(e.Delta)*Math.Max(1,SystemInformation.MouseWheelScrollLines));}else base.OnMouseWheel(e);}
 }
 public class GridScroll:Control {
  DataGridView grid;bool darkMode=true,dragging;int grab;
  public GridScroll(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);TabStop=false;Cursor=Cursors.Hand;}
  public void Bind(DataGridView g){grid=g;ScrollGrid sg=g as ScrollGrid;if(sg!=null)sg.Bar=this;g.Scroll+=(o,e)=>Invalidate();g.RowsAdded+=(o,e)=>Invalidate();g.RowsRemoved+=(o,e)=>Invalidate();g.SizeChanged+=(o,e)=>Invalidate();g.CurrentCellChanged+=(o,e)=>Invalidate();}
  int Total{get{return grid==null?0:grid.Rows.Count;}}
  int ShownRows{get{if(grid==null||Total==0)return 1;try{return Math.Max(1,grid.DisplayedRowCount(false));}catch(InvalidOperationException){return 1;}}}
  int MaxFirst{get{return Math.Max(0,Total-ShownRows);}}
  int First{get{return grid==null||Total==0?0:Math.Max(0,grid.FirstDisplayedScrollingRowIndex);}}
  Rectangle Thumb(){int h=Math.Max(1,Height-4);int th=Total==0?h:Math.Min(h,Math.Max(20,(int)Math.Round(h*Math.Min(1.0,(double)ShownRows/Total))));int y=MaxFirst==0?0:(int)Math.Round((h-th)*(double)Math.Min(First,MaxFirst)/MaxFirst);return new Rectangle(2,2+y,Math.Max(1,Width-4),th);}
  public void Apply(bool dark){darkMode=dark;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(darkMode?Color.FromArgb(24,32,46):Color.FromArgb(236,240,246));if(MaxFirst==0)return;using(SolidBrush b=new SolidBrush(darkMode?Color.FromArgb(86,104,128):Color.FromArgb(153,169,192)))e.Graphics.FillRectangle(b,Thumb());}
  void SetFirst(int index){if(grid==null||Total==0||MaxFirst==0)return;try{grid.FirstDisplayedScrollingRowIndex=Math.Max(0,Math.Min(MaxFirst,index));}catch(InvalidOperationException){}catch(ArgumentOutOfRangeException){}Invalidate();}
  public void MoveBy(int delta){SetFirst(First+delta);}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left||MaxFirst==0)return;Rectangle t=Thumb();if(t.Contains(e.Location)){dragging=true;grab=e.Y-t.Y;Capture=true;}else MoveBy(e.Y<t.Y?-ShownRows:ShownRows);}
  protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(!dragging)return;int travel=Math.Max(1,Height-4-Thumb().Height);SetFirst((int)Math.Round((e.Y-grab-2)*(double)MaxFirst/travel));}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;Capture=false;}
  protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)dragging=false;}
  protected override void OnMouseWheel(MouseEventArgs e){MoveBy(-Math.Sign(e.Delta)*3);}
 }
}
