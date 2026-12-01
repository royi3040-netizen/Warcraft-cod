using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml.Serialization;
namespace PrsfAutoType {
 public class Entry {
  public int Game=2; public string Name="", Code="", Hotkey="", Note=""; public bool Before=true, After=true;
 }
 public class Settings {
  public int Game=2, Delay=100, ChatDelay=500, InputMode=1; public int InputRevision=0; public bool Unicode=false, Dark=true; public bool ShortcutsEnabled=true;
  public string Target="Warcraft"; public List<Entry> Entries=new List<Entry>();
 }
 public static class Store {
  public static Settings Defaults(string root) {
   Settings s=new Settings();
   foreach(string line in File.ReadAllLines(Path.Combine(root,"data","defaults.tsv"),Encoding.UTF8)) {
    string[] f=line.Split('\t'); if(f.Length!=5) continue;
    s.Entries.Add(new Entry {Game=int.Parse(f[0]),Name=f[1],Code=f[2],Hotkey=f[3],Note=f[4]});
   } return s;
  }
  public static Settings Load(string root) {
   string file=Path.Combine(root,"data","user.xml"); if(!File.Exists(file)) return Defaults(root);
   using(FileStream f=File.OpenRead(file)) return (Settings)new XmlSerializer(typeof(Settings)).Deserialize(f);
  }
  public static void Save(string root,Settings s) {
   string file=Path.Combine(root,"data","user.xml"), tmp=file+".tmp";
   using(FileStream f=File.Create(tmp)) new XmlSerializer(typeof(Settings)).Serialize(f,s);
   if(File.Exists(file)) File.Replace(tmp,file,file+".bak"); else File.Move(tmp,file);
  }
 }
}
