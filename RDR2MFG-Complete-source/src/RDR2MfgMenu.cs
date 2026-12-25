using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Diagnostics;
using RDR2;
using RDR2.UI;

// Paired, data-only ABI of RDR2FrameGen Complete 1.0. All SL work remains on its present thread.
internal sealed class MfgPort {
    [DllImport("kernel32.dll", ExactSpelling=true, CharSet=CharSet.Unicode)]
    internal static extern IntPtr GetModuleHandleW(string name);
    [DllImport("kernel32.dll", ExactSpelling=true, CharSet=CharSet.Ansi)]
    static extern IntPtr GetProcAddress(IntPtr mod, string name);
    readonly IntPtr delay,near,margin,apply,steps,frames;
    readonly IntPtr request, allowed, restart, active, limit, error, shown, sample;
    static IntPtr Field(IntPtr h, string name){
        var p=GetProcAddress(h,"MfgV6"+name);
        if(p==IntPtr.Zero) throw new InvalidOperationException(name);
        return p;
    }
    public MfgPort(IntPtr mod) {
        if(mod==IntPtr.Zero) throw new InvalidOperationException();
        delay=Field(mod,"Delay"); near=Field(mod,"Near"); margin=Field(mod,"Margin");
        apply=Field(mod,"Apply"); steps=Field(mod,"Steps"); frames=Field(mod,"Frames");
        request=Field(mod,"Request"); allowed=Field(mod,"Allowed"); restart=Field(mod,"Restart");
        active=Field(mod,"Active"); limit=Field(mod,"Limit"); error=Field(mod,"Error");
        shown=Field(mod,"Shown"); sample=Field(mod,"Sample");
    }
    public int Target { get {return Marshal.ReadByte(allowed)==0 ? 1 : Marshal.ReadInt32(request)+1;} }
    public bool Active { get {return Marshal.ReadByte(active)!=0;} }
    public int Limit { get {return Marshal.ReadInt32(limit);} }
    public int Sample { get {return Marshal.ReadInt32(sample);} }
    public int Error { get {return Marshal.ReadInt32(error);} }
    public int Shown { get {return Marshal.ReadInt32(shown);} }
    public int Frames {get{return Marshal.ReadInt32(frames);}}
    public int Steps(int i){if(i<0||i>3)throw new ArgumentOutOfRangeException();return Marshal.ReadInt32(steps,i*4);}
    public int Delay {get{return Marshal.ReadInt32(delay);}}
    public int Near {get{return (int)Math.Round(100*BitConverter.ToSingle(BitConverter.GetBytes(Marshal.ReadInt32(near)),0));}}
    public int Margin {get{return Marshal.ReadInt32(margin);}}
    public bool Pending {get{return Marshal.ReadByte(apply)!=0;}}
    public bool Camera(int d,int cm,int slack){
        if(d<0||d>3||(cm!=10&&cm!=15&&cm!=20)||(slack!=1&&slack!=2)||Pending)return false;
        Marshal.WriteInt32(delay,d);
        Marshal.WriteInt32(near,BitConverter.ToInt32(BitConverter.GetBytes(cm/100f),0));
        Marshal.WriteInt32(margin,slack);
        System.Threading.Thread.MemoryBarrier();
        Marshal.WriteByte(apply,1);
        return true;
    }
    public bool Set(int x) {
        if(x<1 || x>6 || (x>2 && (Error!=0 || Limit<x-1)))return false;
        if(x==1){Marshal.WriteByte(allowed,0);return true;}
        Marshal.WriteInt32(request,x-1);
        System.Threading.Thread.MemoryBarrier();
        Marshal.WriteByte(restart,1);
        Marshal.WriteByte(allowed,1);
        return true;
    }
}

public sealed class RDR2MfgMenu : Script {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly bool[] old=new bool[256];
    readonly uint pid;
    readonly string files;
    MfgPort port;
    bool open, wasActive, valid;
    int cursor=3, sample, actual, error;
    long fresh=-10000, cooldown, until;
    string note="";
    static readonly Color Text=Color.FromArgb(248,238,216), Gold=Color.FromArgb(240,189,103),
        Muted=Color.FromArgb(185,186,181), Good=Color.FromArgb(132,228,175),
        Warn=Color.FromArgb(255,154,124);
    public RDR2MfgMenu(){
        using(var proc=Process.GetCurrentProcess()){
            if(!String.Equals(proc.ProcessName,"RDR2",StringComparison.OrdinalIgnoreCase))return;
            pid=(uint)proc.Id;
            string root=Path.GetDirectoryName(proc.MainModule.FileName);
            files="DLL    DLSS "+VersionOf(Path.Combine(root,"nvngx_dlss.dll"))+"     FG "+VersionOf(Path.Combine(root,@"RDR2FrameGen\nvngx_dlssg.dll"));
        }
        Tick+=UpdateMenu;
    }
    static string VersionOf(string f){
        try{var v=FileVersionInfo.GetVersionInfo(f); return v.FileMajorPart+"."+v.FileMinorPart+"."+v.FileBuildPart;}
        catch(Exception){return "-";}
    }
    bool Press(int key){
        bool down=(GetAsyncKeyState(key)&0x8000)!=0, hit=down&&!old[key];old[key]=down;return hit;
    }
    static string Mode(int x){return x==1?"OFF":"X"+x;}
    void ResetSample(){
        sample=port.Sample; wasActive=port.Active; valid=false;
    }
    void ReadSample(long now){
        if(wasActive!=port.Active){ResetSample();return;}
        int n=port.Sample;
        if(n==sample)return;
        int e=port.Error, a=port.Shown;
        if(n!=port.Sample)return;
        sample=n;fresh=now;actual=a;error=e;valid=true;
    }
    static void Box(float x,float y,float width,float height,Color c){
        new ContainerElement(new PointF(x,y),new SizeF(width,height),c,false).Draw();
    }
    static void Line(string str,float x,float y,float scale,Color color){
        new TextElement(str,new PointF(x,y),scale,color,Alignment.Left,false,false).Draw();
    }
    bool test;
    int delayB=1, nearB=15, slackB=1;
    int choiceDelay=1, choiceNear=15, choiceSlack=1;
    int frame0, bad0, good0, count, bad;
    long start, statStart, lastStats;
    double fps;
    string tag="";

    void ResetStats(long now){
        start=now; frame0=port.Frames; fps=0;
        statStart=now; lastStats=now; count=bad=0;
        good0=port.Steps(1); bad0=port.Steps(0)+port.Steps(2)+port.Steps(3);
    }
    void Stats(long now){
        long dt=now-start;
        if(dt>=1000){
            int f=port.Frames;
            int delta=unchecked(f-frame0);
            fps=dt<=2200&&delta>0&&delta<2000 ? 1000.0*delta/dt : 0;
            start=now;frame0=f;
        }
        if(now-lastStats<500)return;
        int g=port.Steps(1),b=port.Steps(0)+port.Steps(2)+port.Steps(3);
        int dg=unchecked(g-good0),db=unchecked(b-bad0);
        if(dg<0||db<0||now-lastStats>2200){ResetStats(now);return;}
        bad=db;count=db+dg;lastStats=now;
        if(now-statStart>=10000){good0=g;bad0=b;statStart=now;}
    }
    void Notify(string msg,long now){
        note=msg; until=now+1800;
    }
    void Compare(bool useB,bool edited,long now){
        int d=edited?choiceDelay:delayB, n=edited?choiceNear:nearB, s=edited?choiceSlack:slackB;
        if(!port.Camera(useB?d:1,useB?n:15,useB?s:2)){Notify("Ждём ответ камеры",now);return;}
        if(edited){delayB=d;nearB=n;slackB=s;}
        test=useB;tag=test?"B":"A";
        Notify("Камера "+tag+"    D"+(test?d:1)+"    Near "+(test?n:15)+" см",now);
        ResetStats(now);ResetSample();
    }
    void Edit(int dir){
        if(cursor==7)choiceDelay=(choiceDelay+dir+4)%4;
        if(cursor==8)choiceNear=10+((choiceNear-10+5*dir+15)%15);
        if(cursor==9)choiceSlack=3-choiceSlack;
    }
    void UpdateMenu(object sender,EventArgs args){
        bool toggle=Press(0x4E)|Press(0x23); // N or End, independent edge detection
        if(!open&&!toggle)return;
        uint owner; GetWindowThreadProcessId(GetForegroundWindow(),out owner);
        if(owner!=pid){open=false;until=0;return;}
        if(toggle){
            open=!open;
            until=0;
            if(!open)return;
        }
        // Every drawing path is below this guard. No independent overlay, including during feedback.
        long now=clock.ElapsedMilliseconds;
        bool swap=Press(33)&&!toggle;
        bool up=Press(38),down=Press(40),left=Press(37),right=Press(39),enter=Press(13);
        bool first=port==null;
        if(first){
            try{port=new MfgPort(MfgPort.GetModuleHandleW("RDR2FrameGen.asi"));}
            catch(InvalidOperationException){DrawPanel(now);return;}
            test=port.Margin!=2||port.Delay!=1||port.Near!=15;
            if(test){delayB=port.Delay;nearB=port.Near;slackB=port.Margin;}
            tag=test?"B":"A";
        }
        if(toggle||first){
            cursor=Math.Max(1,Math.Min(6,port.Target));
            choiceDelay=delayB;choiceNear=nearB;choiceSlack=slackB;
            enter=up=down=left=right=false;
            ResetSample();ResetStats(now);
        }
        bool newState=wasActive!=port.Active;
        ReadSample(now);
        if(newState)ResetStats(now);
        Stats(now);
        if(swap)Compare(!test,false,now);
        if(open&&!swap){
            if(up!=down)cursor=1+(cursor-1+(down?1:8))%9;
            if(left!=right){
                if(cursor>=7)Edit(right?1:-1);
                else cursor=1+(cursor-1+(right?1:5))%6;
            }
            if(enter&&cursor>=7)Compare(true,true,now);
            else if(enter&&(cursor==1||now>=cooldown)){
                if(port.Set(cursor)){ResetSample();ResetStats(now);cooldown=now+1200;until=0;}
                else Notify("Режим недоступен по данным SDK",now);
            }
        }
        DrawPanel(now);
    }
    bool Recent(long now){return valid&&now-fresh<3200&&error==0&&actual>=1&&actual<=6;}
    string State(long now){
        return !port.Active?(port.Target==1?"Выкл.":"Ожидание"):
            !valid||now-fresh>=3200?"Замер...":error!=0?"Ошибка SDK":Recent(now)?"X"+actual:"Нет данных";
    }
    string Rates(long now){
        if(fps<=0)return "FPS     замер...";
        string output=port.Active?(Recent(now)?Math.Round(fps*actual).ToString():"..."):
            (port.Target==1?Math.Round(fps).ToString():"...");
        return String.Format("База  {0:0} FPS     {1:0.0} мс     Выход ~ {2} FPS",fps,1000/fps,output);
    }
    void DrawPanel(long now){
        Box(1236,65,590,934,Color.FromArgb(240,16,19,23));
        Box(1236,65,590,4,Gold);
        Line("ГЕНЕРАЦИЯ КАДРОВ",1262,82,0.45f,Text);
        Line("VULKAN   /   1.0",1622,92,0.31f,Gold);
        if(port==null){Line("Нет модуля FG 0.6",1262,170,0.37f,Warn);return;}
        int target=port.Target,cap=port.Limit;
        bool match=Recent(now)&&actual==target&&port.Active;
        Line("Запрос    "+Mode(target),1262,142,0.36f,Text);
        Line("Факт    "+State(now),1495,142,0.36f,match?Good:Gold);
        Line(Rates(now),1262,185,0.35f,Text);
        Box(1262,233,538,1,Color.FromArgb(90,255,255,255));
        for(int i=1;i<=9;i++){
            int y=i<=6?245+(i-1)*41:571+(i-7)*44;
            bool selected=i==cursor;
            bool blocked=i<=6&&i>2&&i-1>cap;
            if(selected){Box(1250,y,562,40,Color.FromArgb(215,104,46,36));Box(1250,y,4,40,Gold);}
            Color c=selected?Text:Muted;
            if(i<=6){
                Line(Mode(i),1270,y+3,0.34f,c);
                string hint=blocked?"Недоступно":i==1?"Отключить":i==2?"Обычный":i==3?"По умолчанию":"Тестовый";
                Line(hint,1390,y+4,0.32f,blocked?Warn:c);
                if(i==target)Line("Выбран",1670,y+4,0.31f,Gold);
            }else{
                Line(i==7?"B   Задержка камеры":i==8?"B   Ближняя плоскость":"B   Допуск по тикам",1270,y+3,0.33f,c);
                string v=i==7?choiceDelay.ToString():i==8?choiceNear+" см":choiceSlack.ToString();
                Line("<   "+v+"   >",1615,y+3,0.33f,selected?Gold:Text);
            }
        }
        Box(1262,504,538,1,Color.FromArgb(90,255,255,255));
        string applied=port.Pending?"Ждём камеру...":"D"+port.Delay+"     Near "+port.Near+" см     +"+port.Margin;
        Line("КАМЕРА   "+tag+"       "+applied,1262,519,0.35f,Gold);
        Line(count>0?"Повторы и пропуски     "+bad+" / "+count:"Камера     сбор данных...",1262,721,0.32f,Muted);
        string msg=now<until?note:now<cooldown?"Переключение...":valid&&error!=0?"Код SDK   0x"+error.ToString("X"):
            cap>0?"Лимит SDK    X"+(1+cap):"Ждём данные SDK";
        Line(msg,1262,763,0.32f,Gold);
        Line(files,1262,806,0.29f,Muted);
        Box(1262,854,538,1,Color.FromArgb(90,255,255,255));
        Line("Стрелки   выбор       Enter   применить",1262,873,0.32f,Text);
        Line("PgUp   A / B       N или End   закрыть",1262,923,0.32f,Text);
    }
}
