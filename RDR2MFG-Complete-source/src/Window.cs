using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;

internal sealed class Window:Form {
    TextBox path;
    Label msg;
    Button install,check,toggle,remove;
    Color ivory=Color.FromArgb(245,239,222),muted=Color.FromArgb(192,196,202),gold=Color.FromArgb(239,190,115);
    Label Caption(string text,int x,int y,int width,int height,float size,Color color,bool bold=false){
        var c=new Label{Text=text,Left=x,Top=y,Width=width,Height=height,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,UseMnemonic=false};
        Controls.Add(c);return c;
    }
    Button ActionButton(string text,int x,int y,int width,Action run,bool primary=false){
        var c=new Button{Text=text,Left=x,Top=y,Width=width,Height=40,FlatStyle=FlatStyle.Flat,ForeColor=primary?Color.Black:ivory,BackColor=primary?gold:Color.FromArgb(52,57,65),Cursor=Cursors.Hand};
        c.FlatAppearance.BorderSize=0;
        c.Click+=delegate{try{run();}catch(OperationCanceledException){msg.Text="Отменено. Файлы игры не изменены.";}catch(Exception ex){Error(ex.Message);}};
        Controls.Add(c);return c;
    }
    void Error(string text){msg.Text="Проверьте путь и файлы игры.";MessageBox.Show(this,text,"RDR2 MFG",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    bool Confirm(string action,string text){return MessageBox.Show(this,text,action,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
    void SelectExe(){
        using(var d=new OpenFileDialog{Title="Найдите RDR2.exe",Filter="Red Dead Redemption 2|RDR2.exe"}){
            if(d.ShowDialog(this)==DialogResult.OK){path.Text=Path.GetDirectoryName(d.FileName);Inspect();}
        }
    }
    void SelectFolder(){
        using(var d=new FolderBrowserDialog{Description="Папка, в которой лежит RDR2.exe",ShowNewFolderButton=false}){
            if(Directory.Exists(path.Text))d.SelectedPath=path.Text;
            if(d.ShowDialog(this)==DialogResult.OK){path.Text=d.SelectedPath;Inspect();}
        }
    }
    public static string Guess(){
        var places=new List<string>();
        places.Add(AppDomain.CurrentDomain.BaseDirectory);
        var steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if(!string.IsNullOrEmpty(steam))places.Add(Path.Combine(steam,@"steamapps\common\Red Dead Redemption 2"));
        foreach(var drive in DriveInfo.GetDrives().Where(x=>x.DriveType==DriveType.Fixed))
            foreach(string prefix in new[]{"Steam","SteamLibrary",@"Program Files (x86)\Steam"})
                places.Add(Path.Combine(drive.Name,prefix,@"steamapps\common\Red Dead Redemption 2"));
        places.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Rockstar Games\Red Dead Redemption 2"));
        return places.FirstOrDefault(x=>File.Exists(Path.Combine(x,"RDR2.exe")))??"";
    }
    void ClearState(){
        install.Enabled=check.Enabled=true;remove.Enabled=toggle.Enabled=false;toggle.Text="Отключить";
        msg.Text="Укажите каталог с RDR2.exe. Перед установкой закройте игру.";
    }
    void Inspect(){
        ClearState();
        var p=new Package(path.Text);
        toggle.Enabled=remove.Enabled=p.Installed;
        install.Enabled=!p.Installed;
        if(p.Installed)toggle.Text=p.Disabled?"Включить":"Отключить";
        p.Scan();msg.Text=string.Join("\r\n",p.Notes);
    }
    Dictionary<string,byte[]> GetNative(){
        var locs=new[]{AppDomain.CurrentDomain.BaseDirectory,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")};
        foreach(string loc in locs)if(Directory.Exists(loc)){
            foreach(string z in Directory.GetFiles(loc,"ScriptHookRDR2_1.0.1491.17*.zip")){
                try{return Package.LocalZip(z);}catch(IOException){}catch(InvalidDataException){}
            }
        }
        var pick=MessageBox.Show(this,"Нужен Script Hook RDR2 1.0.1491.17.\r\n\r\nДа — скачать с www.dev-c.com и проверить файлы.\r\nНет — выбрать официальный ZIP на диске.\r\nОтмена — выйти без изменений.","Источник Script Hook",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
        if(pick==DialogResult.Cancel)throw new OperationCanceledException();
        if(pick==DialogResult.Yes){
            try{UseWaitCursor=true;msg.Text="Запрашиваем Script Hook у автора…";msg.Refresh();return Package.Download();}
            catch(Exception){if(!Confirm("Script Hook","Автоматическая загрузка недоступна. Открыть сайт автора? Скачайте ZIP по ссылке Download и выберите его в следующем окне."))throw new OperationCanceledException();
                Process.Start(new ProcessStartInfo(Package.Site){UseShellExecute=true});}
            finally{UseWaitCursor=false;}
        }
        using(var d=new OpenFileDialog{Filter="Script Hook RDR2|*.zip",Title="Выберите "+Package.ZipName}){
            if(Directory.Exists(locs[1]))d.InitialDirectory=locs[1];
            if(d.ShowDialog(this)!=DialogResult.OK)throw new OperationCanceledException();
            return Package.LocalZip(d.FileName);
        }
    }
    void Install(){
        Inspect();var p=new Package(path.Text);p.Scan();
        if(p.Installed)return;
        Dictionary<string,byte[]> zip=null;
        if(p.Need.Count>0)zip=GetNative();
        string extra=zip==null?"":"\r\nScript Hook от Alexander Blade. Условия в readme.txt официального архива.";
        if(zip!=null){
            string terms=System.Text.Encoding.ASCII.GetString(zip["readme.txt"]).Replace("\r","").Replace("\n","\r\n");
            int a=terms.IndexOf("You are allowed"),b=terms.IndexOf("Installation:");
            if(!Confirm("Script Hook RDR2  •  Условия автора",terms.Substring(a,b-a)+"\r\nПринять условия?"))throw new OperationCanceledException();
        }
        if(!Confirm("Установить Complete 1.0?",p.Folder+"\r\n\r\n"+string.Join("\r\n",p.Notes)+extra+"\r\n\r\nТолько для сюжетной игры. Использование компонентов NVIDIA регулируется лицензиями в папке Licenses. Продолжить?"))return;
        p.Install(zip);Inspect();
        msg.Text="Установлено. Запустите сюжетный режим с Vulkan и DLSS Quality.\r\nОткройте меню клавишей N или End. Стартовый режим X3.";
    }
    void Switch(){
        var p=new Package(path.Text);
        if(!Confirm("Изменить состояние",(p.Disabled?"Включить":"Отключить")+" генерацию и меню?\r\n"+p.Folder+"\r\nОбщие загрузчики останутся на месте."))return;
        p.Switch();Inspect();
    }
    void Remove(){
        var p=new Package(path.Text);
        if(!Confirm("Удалить Complete 1.0?",p.Folder+"\r\n\r\nУбрать установленные файлы и вернуть предыдущие версии? Существовавшие до установки моды останутся."))return;
        p.Remove();ClearState();msg.Text="Complete 1.0 удалён. Предыдущие файлы восстановлены.";
    }
    public Window(){
        Text="RDR2 MFG  /  Complete 1.0";Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(740,484);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
        BackColor=Color.FromArgb(25,28,33);StartPosition=FormStartPosition.CenterScreen;
        Caption("RED DEAD REDEMPTION 2     /     VULKAN     /     1.0",28,21,684,25,9,gold,true);
        Caption("Генерация кадров",26,49,686,50,23,ivory,true);
        Caption("Только сюжетный режим    •    DLSS Quality    •    X2–X6    •    Меню на N и End",29,108,688,28,10,muted);
        Caption("Папка игры",29,155,200,25,10,ivory,true);
        path=new TextBox{Left=30,Top=185,Width=680,Font=new Font("Segoe UI",11),BackColor=Color.FromArgb(241,241,239)};Controls.Add(path);
        ActionButton("Выбрать RDR2.exe",30,230,200,SelectExe);
        ActionButton("Папка…",241,230,132,SelectFolder);
        check=ActionButton("Проверить",556,230,154,Inspect);
        msg=Caption("",29,294,684,98,10,muted);
        install=ActionButton("Установить",30,411,194,Install,true);
        toggle=ActionButton("Отключить",236,411,194,Switch);
        remove=ActionButton("Удалить / откатить",442,411,268,Remove);
        path.TextChanged+=delegate{ClearState();};ClearState();
        try{path.Text=Guess();if(path.Text.Length>0)Inspect();}catch(Exception){msg.Text="Нажмите «Проверить», чтобы узнать подробности.";}
    }
    [STAThread] public static void Main(){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Window());
    }
}
