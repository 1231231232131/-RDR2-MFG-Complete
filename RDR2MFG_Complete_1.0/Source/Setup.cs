using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.Net;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;

internal sealed class Package {
    public const string Site="https://www.dev-c.com/rdr2/scripthookrdr2/";
    public const string ZipName="ScriptHookRDR2_1.0.1491.17.zip";
    const string ASI="RDR2FrameGen.asi", Early="RDR2Mfg03.asi", Menu=@"scripts\RDR2MfgMenu.dll";
    const string Hook="ScriptHookRDR2.dll", Loader="dinput8.dll", Alt="version.dll", SR=@"RDR2FrameGen\nvngx_dlss.dll";
    const string HookHash="3AC29FBE8C92B664E358F7D4F0AF2EC9F1CA674885975087EF76BD98BF972A4C";
    const string LoaderHash="956FB3765572D00F6C08BCAE11E9856A00A68107464A87B6CCC6C1FFED46B88A";
    const string V2="BC6386089DD85E6BF4075B36A68DF6423920999F86BC9632F2CD9C4EEE6FF01D";
    const string VLoader="44A5B7A3535DFA763B648E3D2FF46DE0F9AF9DBFF892C6FE2753B7DFB965F583";
    const string State="RDR2MFG-Complete-1.0", Mark="RDR2MFG-1.0";
    readonly string root,dir,info;
    readonly string[] plugs={ASI,Early,Menu};
    readonly string[] folders={"RDR2FrameGen","scripts","MFG-Unlocker"};
    public readonly List<string> Notes=new List<string>();
    public readonly List<string> Need=new List<string>();
    public bool Installed {get{return File.Exists(info);}}
    public bool Disabled {get{return File.Exists(P(ASI+".mfg-off"));}}
    public string Folder {get{return root;}}
    class Item {
        public string Name,Hash,Old;
        public Item(string n,string h,string o){Name=n;Hash=h;Old=o;}
        public string Line(){return Name+"|"+Hash+"|"+Old;}
    }
    readonly List<Item> plan=new List<Item>();
    readonly List<string> made=new List<string>();
    public static string Digest(Stream s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
    static string Hash(string p){using(var stream=File.OpenRead(p))return Digest(stream);}
    static void Check(bool ok,string msg){if(!ok)throw new IOException(msg);}
    static void Plain(string p){
        if(File.Exists(p)||Directory.Exists(p))
            Check((File.GetAttributes(p)&FileAttributes.ReparsePoint)==0,"Ссылка вместо обычного файла или папки. Проверьте "+p);
    }
    string P(string name){string p=Path.Combine(root,name);Plain(p);return p;}
    static string Src(string name){return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Files",name);}
    static void Closed(){
        foreach(string name in new[]{"RDR2","PlayRDR2"})Check(Process.GetProcessesByName(name).Length==0,"Полностью закройте RDR2 и повторите.");
    }
    public Package(string path){
        Check(!string.IsNullOrWhiteSpace(path),"Выберите папку игры или RDR2.exe.");
        path=path.Trim().Trim('"');
        if(Path.GetFileName(path).Equals("RDR2.exe",StringComparison.OrdinalIgnoreCase))path=Path.GetDirectoryName(path);
        root=Path.GetFullPath(path).TrimEnd('\\');
        Check(root.Length>3&&Directory.Exists(root)&&File.Exists(P("RDR2.exe")),"Здесь нет RDR2.exe. Укажите папку с игрой.");
        Plain(root);
        dir=P(State);info=P(State+@"\installed.txt");
        foreach(var folder in folders)Plain(P(folder));
    }
    static bool OldAllowed(string n,string h){
        return (n==Menu&&(h=="B40C61979A25A83EEA5F5BBB503F37743317B3D130CAD34244CB2C6B86426E8D"||h=="53484B117C7F0DBAC48AC6F9258CFC526DB50124AAA0768ACC5DCAEA43E0A61B"))
            ||(n==ASI&&(h=="907B3D59E1971367E34E6FDC3A0B44EEB63E9B89B5D674537F00366607CEDAD9"||h=="C5E699DBFFFE5C69D071C71CBB3E1DD8B12C487255EBE07E81C92F009887C5AC"||h=="61CCBBD8DE0D9BC5378B388C32A96ACB82822387074BA6628302D7DF439C44C9"))
            ||(n=="RDR2FrameGen.ini"&&h=="9B10BA07868F5BD06F11704A10C388CFB0121BF948989F1D46B3FB7FE9E49862");
    }
    static void Require(string p,string h){Plain(p);Check(File.Exists(p)&&Hash(p)==h,"Файл отсутствует или изменён. Проверьте "+p);}
    void Add(string name,string h){
        string path=P(name);
        Check(!Directory.Exists(path),"Вместо файла найдена папка "+path);
        string previous="-";
        if(File.Exists(path)){
            previous=Hash(path);
            if(previous==h||name=="ScriptHookRDRDotNet.ini")return;
            Check(OldAllowed(name,previous),"Другая версия файла. Существующий мод оставлен без изменений.\r\n"+path);
        }
        plan.Add(new Item(name,h,previous));
    }
    public void Scan(){
        Need.Clear();Notes.Clear();plan.Clear();made.Clear();
        if(Installed){Read();Verify();Notes.Add(Disabled?"Complete 1.0 отключён.":"Complete 1.0 установлен. Файлы проверены.");return;}
        Check(!Directory.Exists(dir)&&!File.Exists(dir),"Найдена незавершённая установка. Сохраните папку "+dir);
        foreach(var name in plugs)Check(!File.Exists(P(name+".mfg-off")),"Сначала включите предыдущую сборку.");
        foreach(var n in new[]{"winmm.dll","MFGUnlocker.asi","MFGUnlocker.dll",@"scripts\RDR2MfgLate.dll","OptiScaler.dll","OptiScaler.ini","sl.interposer.dll"})
            Check(!File.Exists(P(n)),"Возможный конфликт с "+n+". Отключите источник конфликта и повторите.");
        bool version=File.Exists(P(Alt)),input=File.Exists(P(Loader));
        Check(!version||!input,"Найдены version.dll и dinput8.dll. Оставьте один ASI-загрузчик.");
        if(version)Require(P(Alt),VLoader);
        else if(input)Require(P(Loader),LoaderHash);
        else Need.Add(Loader);
        if(File.Exists(P(Hook))){
            var h=Hash(P(Hook));Check(h==V2||h==HookHash,"Установлен другой Script Hook. Замена отменена.");
        }else Need.Add(Hook);
        foreach(string sub in folders)if(!Directory.Exists(P(sub)))made.Add(sub);
        foreach(var f in Data.Files){Require(Src(f.Key),f.Value);Add(f.Key,f.Value);}
        string sr=P("nvngx_dlss.dll");
        Check(File.Exists(sr),"В игре отсутствует nvngx_dlss.dll. Проверьте файлы игры.");
        if(!File.Exists(P(SR)))Add(SR,Hash(sr));
        else if(Hash(P(SR))!=Hash(sr)) Notes.Add("Сохранена существующая копия DLSS в RDR2FrameGen.");
        foreach(string n in Need)Add(n,n==Loader?LoaderHash:HookHash);
        Notes.Add(Need.Count>0?"Понадобится официальный ZIP Script Hook.":"Script Hook и ASI-загрузчик уже есть.");
        Notes.Add("Новых файлов — "+plan.Count(i=>i.Old=="-")+". Обновлений с копией — "+plan.Count(i=>i.Old!="-")+".");
        if(File.Exists(P("RDR2FrameGen.asi")))Notes.Add("При удалении вернётся предыдущая сборка.");
    }
    public static Dictionary<string,byte[]> ReadZip(byte[] bytes){
        Check(bytes.Length<8000000,"Слишком большой архив Script Hook.");
        var files=new Dictionary<string,byte[]>();
        using(var z=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
            foreach(string n in new[]{Loader,Hook,"readme.txt"}){
                var entry=z.GetEntry(n=="readme.txt"?n:"bin/"+n);
                Check(entry!=null&&entry.Length<=1000000,"Нужен оригинальный "+ZipName);
                var a=new byte[(int)entry.Length];
                using(var stream=entry.Open())using(var rdr=new BinaryReader(stream)){a=rdr.ReadBytes(a.Length);}
                Check(Digest(new MemoryStream(a))==(n==Loader?LoaderHash:n==Hook?HookHash:"9CD1476DB98143936BA632ED9A25F076EF9953197BEE32C23BD06A5AA4EBAD58"),"Версия Script Hook не совпала. Нужна 1.0.1491.17.");
                files.Add(n,a);
            }
        }
        return files;
    }
    public static Dictionary<string,byte[]> LocalZip(string path){
        Check(new FileInfo(path).Length<8000000,"Выберите оригинальный ZIP Script Hook.");
        return ReadZip(File.ReadAllBytes(path));
    }
    public static Dictionary<string,byte[]> Download(){
        var req=(HttpWebRequest)WebRequest.Create("https://www.dev-c.com/files/"+ZipName);
        req.Timeout=15000;req.ReadWriteTimeout=15000;req.AllowAutoRedirect=false;
        req.UserAgent="RDR2MFG-Complete-Setup/1.0";req.Referer=Site;
        using(var res=(HttpWebResponse)req.GetResponse())using(var input=res.GetResponseStream())using(var output=new MemoryStream()){
            Check((int)res.StatusCode==200,"Сайт предложил открыть страницу загрузки.");
            byte[] buf=new byte[16384];int n;
            while((n=input.Read(buf,0,buf.Length))>0){Check(output.Length+n<8000000,"Ответ сайта слишком большой.");output.Write(buf,0,n);}
            return ReadZip(output.ToArray());
        }
    }
    string Store(Item t,string suffix){return P(State+"\\"+t.Name.Replace('\\','_')+suffix);}
    static void Clear(string path,string hash){if(File.Exists(path)){Require(path,hash);File.Delete(path);}}
    static void RemoveEmpty(string folder){Plain(folder);if(Directory.Exists(folder)&&!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);}
    static void Run(Action<Stack<Action>> fn){
        Stack<Action> undo=new Stack<Action>();
        try{fn(undo);}catch(Exception e){
            var errors=new List<string>();
            while(undo.Count>0)try{undo.Pop()();}catch(Exception x){errors.Add(x.Message);}
            if(errors.Count!=0)throw new IOException(e.Message+"\r\nСохраните папку "+State+". Не всё удалось вернуть. "+string.Join(" ",errors));
            throw;
        }
    }
    public void Install(Dictionary<string,byte[]> native){
        Closed();Scan();Check(!Installed,"Сборка уже установлена.");
        Check(plan.Count>0,"Все файлы уже находятся в папке игры.");
        foreach(string n in Need)Check(native!=null&&native.ContainsKey(n)&&Digest(new MemoryStream(native[n]))==(n==Hook?HookHash:LoaderHash),"Отсутствует "+n);
        Run(undo=>{
            Directory.CreateDirectory(dir);undo.Push(()=>RemoveEmpty(dir));
            foreach(string d in made){string path=P(d);Directory.CreateDirectory(path);undo.Push(()=>RemoveEmpty(path));}
            foreach(var t in plan){
                string stage=Store(t,".tmp");
                if(t.Name==Hook||t.Name==Loader){using(var output=new FileStream(stage,FileMode.CreateNew,FileAccess.Write)){output.Write(native[t.Name],0,native[t.Name].Length);}}
                else File.Copy(t.Name==SR?P("nvngx_dlss.dll"):Src(t.Name),stage);
                string stagedHash=Hash(stage);undo.Push(()=>Clear(stage,stagedHash));Check(stagedHash==t.Hash,"Не совпала контрольная сумма копии "+t.Name);
            }
            string draft=P(State+@"\pending.txt");
            var list=new[]{Mark,string.Join("|",made)}.Concat(plan.Select(t=>t.Line()));
            File.WriteAllLines(draft,list);undo.Push(()=>File.Delete(draft));
            Closed();
            foreach(var t in plan){
                string dst=P(t.Name),stage=Store(t,".tmp"),bak=Store(t,".bak");
                if(t.Old=="-"){File.Move(stage,dst);undo.Push(()=>Clear(dst,t.Hash));}
                else{
                    Require(dst,t.Old);Check(!File.Exists(bak),"Резервная копия уже существует.");
                    File.Replace(stage,dst,bak);
                    undo.Push(()=>{Require(dst,t.Hash);Require(bak,t.Old);File.Replace(bak,dst,stage);});
                }
                Require(dst,t.Hash);
            }
            Verify();File.Move(draft,info);
        });
    }
    void Read(){
        plan.Clear();made.Clear();
        Check(new FileInfo(info).Length<32768,"Ошибка списка файлов.");
        string[] lines=File.ReadAllLines(info);
        Check(lines.Length>=3&&lines[0]==Mark,"Нет корректного списка файлов.");
        foreach(string d in lines[1].Split('|'))if(d.Length>0){Check(folders.Contains(d),"Папка не распознана.");made.Add(d);}
        foreach(var line in lines.Skip(2)){
            string[] s=line.Split('|');Check(s.Length==3,"Ошибка записи файлов.");
            string n=s[0],h=s[1],o=s[2];
            string expected=null;
            if(n==SR)expected=h;
            else if(n==Hook)expected=HookHash;
            else if(n==Loader)expected=LoaderHash;
            else Check(Data.Files.ContainsKey(n),"Неожиданный файл в списке.");
            if(n!=SR&&n!=Hook&&n!=Loader)expected=Data.Files[n];
            Check(h.Length==64&&h==expected&&(o=="-"||OldAllowed(n,o))&&!plan.Any(i=>i.Name==n),"Список файлов изменён.");
            plan.Add(new Item(n,h,o));
        }
    }
    void Verify(){
        bool off=Disabled;
        foreach(var i in Data.Files){
            if(i.Key=="ScriptHookRDRDotNet.ini"&&!plan.Any(t=>t.Name==i.Key))continue;
            Require(P(i.Key+(off&&plugs.Contains(i.Key)?".mfg-off":"")),i.Value);
        }
        foreach(var t in plan){
            Require(P(t.Name+(off&&plugs.Contains(t.Name)?".mfg-off":"")),t.Hash);
            if(t.Old!="-")Require(Store(t,".bak"),t.Old);
        }
        Check(File.Exists(P(Hook))&&(File.Exists(P(Alt))||File.Exists(P(Loader)))&&File.Exists(P(SR)),"Не хватает компонентов Script Hook, загрузчика или DLSS.");
    }
    public void Switch(){
        Closed();Read();bool off=Disabled;
        Run(undo=>{
            foreach(string n in plugs){
                string src=P(n+(off?".mfg-off":"")),dst=P(n+(off?"":".mfg-off"));
                Require(src,Data.Files[n]);File.Move(src,dst);undo.Push(()=>File.Move(dst,src));
            }
        });
    }
    public void Remove(){
        Closed();Read();bool off=Disabled;
        foreach(var t in plan){
            string dst=P(t.Name+(off&&plugs.Contains(t.Name)?".mfg-off":""));
            Require(dst,t.Hash);
            if(t.Old!="-")Require(Store(t,".bak"),t.Old);
        }
        Run(undo=>{
            if(off){
                foreach(string n in plugs){string a=P(n+".mfg-off"),b=P(n);Require(a,Data.Files[n]);File.Move(a,b);undo.Push(()=>File.Move(b,a));}
            }
            foreach(var t in plan){
                string dst=P(t.Name),bak=Store(t,".bak"),ret=Store(t,".removed");
                Check(!File.Exists(ret),"Осталась предыдущая операция.");
                Require(dst,t.Hash);
                if(t.Old=="-"){File.Move(dst,ret);undo.Push(()=>File.Move(ret,dst));}
                else{File.Replace(bak,dst,ret);undo.Push(()=>File.Replace(ret,dst,bak));}
            }
        });
        foreach(var t in plan)Clear(Store(t,".removed"),t.Hash);
        File.Delete(info);
        foreach(var d in made)RemoveEmpty(P(d));
        RemoveEmpty(dir);
    }
}


