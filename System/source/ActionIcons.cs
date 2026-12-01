using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text.RegularExpressions;
namespace PrsfAutoType {
 public sealed class ActionIcons : IDisposable {
  readonly string folder; readonly Dictionary<string,Bitmap> cache=new Dictionary<string,Bitmap>();
  public ActionIcons(string root){folder=Path.Combine(root,"data","icons");}
  public static string Kind(Entry e){
   string c=(e.Code??"").Trim().ToLowerInvariant(), n=e.Name??"";
   if(c=="glittering prizes")return "gold+wood+oil";
   if(c=="pot of gold"||c.StartsWith("greedisgood"))return "gold+wood";
   if(c.StartsWith("keysersoze"))return "gold";
   if(c.StartsWith("leafittome")||c=="hatchet")return "wood";
   if(c=="valdez"||c=="spycob")return "oil";
   if(c=="pointbreak")return "food";
   if(c=="on screen"||c=="showpath"||c=="sally shears"||c=="iseedeadpeople")return "map";
   if(c=="hurry up guys"||c=="make it so"||c=="warpten"||c=="free buildings")return "build";
   if(c=="whosyourdaddy"||c=="it is a good day to die"||c=="it is a nice day to die"||c=="iocainepowder"||c=="netprof"||(e.Game==1&&c=="there can be only one"))return "combat";
   if(c=="eye of newt"||c=="every little thing she does"||c=="thereisnospoon"||c=="thedudeabides")return "magic";
   if(c=="iron forge"||c=="deck me out"||c=="sharpandshiny")return "upgrade";
   if(c=="whoisjohngalt"||c=="synergy")return "research";
   if(c=="corwin of amber"||c=="tigerlily"||c=="noglues")return "mission";
   if(Regex.IsMatch(c,@"^x?human\d+$")||c.StartsWith("motherland human "))return "human";
   if(Regex.IsMatch(c,@"^x?orc\d+$")||c.StartsWith("motherland orc "))return "orc";
   if(c.StartsWith("motherland undead "))return "undead";
   if(c.StartsWith("motherland nightelf "))return "nightelf";
   if(c=="yours truly"||c=="unite the clans"||c=="allyourbasearebelongtous"||c=="ides of march"||(e.Game==2&&c=="there can be only one")||c=="strengthandhonor")return "win";
   if(c=="crushing defeat"||c=="you pitiful worm"||c=="somebodysetusupthebomb"||c=="itvexesme"||c=="never a winner"||c=="allowsync")return "lose";
   if(c.StartsWith("daylightsavings")||c=="riseandshine"||c=="lightsout")return "time";
   if(c=="disco"||c=="tenthleveltaurenchieftain")return "music";
   if(c=="day"||c=="ucla")return "message";
   // Custom entries: classify conservatively by the visible action name.
   if(n.Contains("זהב")&&n.Contains("עץ"))return "gold+wood";
   if(n.Contains("משאבים"))return "gold+wood";
   if(n.Contains("זהב"))return "gold"; if(n.Contains("נפט"))return "oil"; if(n.Contains("עץ")||n.Contains("עצים"))return "wood";
   if(n.Contains("מזון"))return "food"; if(n.Contains("מפה"))return "map"; if(n.Contains("בנייה")||n.Contains("בניין"))return "build";
   if(n.Contains("קסם")||n.Contains("קסמים")||n.Contains("לחש")||n.Contains("מאנה"))return "magic";
   if(n.Contains("שדרוג"))return "upgrade"; if(n.Contains("מחקר"))return "research";
   if(n.Contains("חסינות")||n.Contains("נזק"))return "combat"; if(n.Contains("הפסד"))return "lose"; if(n.Contains("ניצחון"))return "win";
   if(n.Contains("משימה")||n.Contains("משימות"))return "mission"; if(n.Contains("מוזיקה"))return "music"; if(n.Contains("זמן")||n.Contains("שעה"))return "time";
   return "general";
  }
  public static string Label(string kind){
   switch(kind){case "gold+wood+oil":return "זהב, עץ ונפט";case "gold+wood":return "זהב ועץ";case "gold":return "זהב";case "wood":return "עץ";case "oil":return "נפט";case "food":return "מזון";case "map":return "מפה וחשיפה";case "build":return "בנייה";case "combat":return "קרב ויחידות";case "magic":return "קסמים ומאנה";case "upgrade":return "שדרוגים";case "research":return "מחקר וטכנולוגיה";case "mission":return "משימות ומצב קודים";case "human":return "משימות בני אדם";case "orc":return "משימות אורקים";case "undead":return "משימות אל-מתים";case "nightelf":return "משימות אלפי לילה";case "win":return "ניצחון והתקדמות";case "lose":return "הפסד או שינוי תנאי ניצחון";case "time":return "זמן ויום/לילה";case "music":return "מוזיקה";case "message":return "הודעות";default:return "פעולה כללית";}
  }
  public Bitmap Get(string kind){
   Bitmap result;if(cache.TryGetValue(kind,out result))return result;
   string[] parts=kind.Split('+');result=new Bitmap(parts.Length*29,28,System.Drawing.Imaging.PixelFormat.Format32bppArgb);
   using(Graphics g=Graphics.FromImage(result)){
    g.Clear(Color.Transparent);
    for(int i=0;i<parts.Length;i++){
     string path=Path.Combine(folder,parts[i]+".png");
     if(File.Exists(path)){using(Image img=Image.FromFile(path))g.DrawImage(img,new Rectangle(i*29,0,28,28));}
     else {using(Brush b=new SolidBrush(Color.SlateGray))g.FillEllipse(b,i*29+4,4,20,20);}
    }
   }
   cache.Add(kind,result);return result;
  }
  public void Dispose(){foreach(Bitmap b in cache.Values)b.Dispose();cache.Clear();}
 }
}
