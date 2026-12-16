using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Reflection;
using System.Collections.Generic;
using Microsoft.Win32;
[assembly: AssemblyTitle("HOI4 ImGui 中文化工具")]
[assembly: AssemblyVersion("1.0.0.0")]

internal static class Libraries {
    internal static IEnumerable<string> Paths(string root,string vdf) {
        yield return root;
        foreach(Match m in Regex.Matches(vdf,"\"(?:path|[0-9]+)\"\\s+\"([a-zA-Z]:[\\\\/][^\"]+)\"",RegexOptions.IgnoreCase))
            yield return m.Groups[1].Value.Replace(@"\\",@"\");
    }
    internal static string Locate(){
        string steam=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if(string.IsNullOrEmpty(steam)) steam=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
        var file=Path.Combine(steam,"steamapps","libraryfolders.vdf");
        string fallback="";
        foreach(var root in Paths(steam,File.Exists(file)?File.ReadAllText(file):"")){
            string p=Path.Combine(root,"steamapps","common","Hearts of Iron IV");
            if(!File.Exists(Localizer.Original(p)))continue;
            if(File.Exists(Path.Combine(root,"steamapps","appmanifest_394360.acf")))return Path.GetFullPath(p);
            fallback=Path.GetFullPath(p);
        }
        return fallback;
    }
}

internal class Player : Form {
    static readonly Color Ink=Color.FromArgb(19,40,53), Teal=Color.FromArgb(0,108,96),
        Mist=Color.FromArgb(239,244,245), Grey=Color.FromArgb(75,98,109);
    Label folder,report,detail,copyState,fontState,feedback;
    ComboBox family,pixels;
    Button make,launch,remove,shortcut,find,select;
    ProgressBar progress;
    string dir="";
    int installed=-1,edition=-1;
    bool busy,valid,black,wk;
    static Font Face(float size,bool bold=false) {return new Font("Microsoft YaHei UI",size*0.75f,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);}
    T Place<T>(Control parent,T c,int x,int y,int w,int h) where T:Control {
        c.SetBounds(x,y,w,h);parent.Controls.Add(c);return c;
    }
    Label Line(Control p,string text,int x,int y,int width,int h,float size,Color color,bool bold=false){
        return Place(p,new Label{Text=text,Font=Face(size,bold),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,
            AutoEllipsis=true,UseMnemonic=false},x,y,width,h);
    }
    Button Btn(Control p,string text,int x,int y,int w,int h,Color color,Action task) {
        var b=Place(p,new Button{Text=text,BackColor=color,ForeColor=color==Mist?Ink:Color.White,FlatStyle=FlatStyle.Flat,
            Cursor=Cursors.Hand,Font=Face(14,true),UseVisualStyleBackColor=false},x,y,w,h);
        b.FlatAppearance.BorderSize=0;
        b.Click+=delegate{try{task();}catch(Exception ex){Warn(ex.Message);}};
        return b;
    }
    void Warn(string text){ MessageBox.Show(this,text,Text,MessageBoxButtons.OK,MessageBoxIcon.Information); }
    ComboBox MenuOf(Control p,int x,int y,int width,params string[] items) {
        var m=Place(p,new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=Face(15)},x,y,width,34);
        m.Items.AddRange(items);m.SelectedIndex=0;return m;
    }
    internal Player() {
        SuspendLayout();
        Text="钢铁雄心 IV  ·  ImGui 中文化工具";
        Font=Face(14); BackColor=Mist; StartPosition=FormStartPosition.CenterScreen;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false; AutoScroll=true;
        ClientSize=new Size(736,600);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var header=Place(this,new Panel{BackColor=Ink},0,0,736,94);
        Line(header,"钢铁雄心 IV    /    ImGui 调试界面汉化",24,11,560,42,24,Color.White,true);
        Line(header,"只生成独立副本，保留 Steam 原版和存档。",26,51,545,28,14,Color.FromArgb(191,213,220));
        Line(header,"v1.0.0   ·   x64",598,20,124,28,14,Color.FromArgb(111,221,198),true);
        progress=Place(this,new ProgressBar{Style=ProgressBarStyle.Marquee,MarqueeAnimationSpeed=22},0,93,736,4);
        var top=Place(this,new Panel{BackColor=Color.White},20,111,696,130);
        Line(top,"游戏位置",16,10,125,30,17,Ink,true);
        report=Line(top,"正在检查…",146,10,316,30,14,Teal,true);
        find=Btn(top,"自动查找",474,10,96,32,Mist,delegate{Scan(null);});
        select=Btn(top,"手动选择",580,10,98,32,Ink,Browse);
        folder=Line(top,"",16,45,660,30,14,Grey);
        detail=Line(top,"",16,78,664,45,14,Ink);
        var mid=Place(this,new Panel{BackColor=Color.White},20,253,696,192);
        Line(mid,"中文字体",16,10,184,30,15,Ink,true);
        Line(mid,"字号",300,10,120,30,15,Ink,true);
        family=MenuOf(mid,18,45,263,"霞鹜文楷 Medium  ·  随包提供","黑体 SimHei  ·  本机");
        pixels=MenuOf(mid,301,45,155,"13 px","16 px","18 px  ·  推荐"); pixels.SelectedIndex=2;
        copyState=Line(mid,"",474,8,210,33,15,Teal,true);
        fontState=Line(mid,"",474,39,210,42,13,Grey);
        Line(mid,"更改已安装的字体或字号时，先移除副本，再重新生成。",16,82,660,30,13,Grey);
        make=Btn(mid,"生成汉化版",18,124,162,46,Teal,delegate{Run(1);});
        launch=Btn(mid,"启动汉化版",190,124,152,46,Ink,delegate{Run(2);});
        shortcut=Btn(mid,"桌面快捷方式",352,124,169,46,Mist,Shortcut);
        remove=Btn(mid,"移除副本",531,124,147,46,Mist,ConfirmRemove);
        family.SelectedIndexChanged+=delegate{RefreshButtons();};
        var help=Place(this,new Panel{BackColor=Color.White},20,457,696,122);
        Line(help,"游戏内使用",16,9,134,29,16,Ink,true);
        Line(help,"在可用控制台的单人局中逐条输入。点击下方命令即可复制。",148,9,535,29,13,Grey);
        int x=18;
        foreach(string cmd in new[]{"imgui on","imgui show","imgui show profiler","imgui show characters"}) {
            int w=cmd.Length*8+34;
            Btn(help,cmd,x,44,w,33,Mist,delegate{Clipboard.SetText(cmd);feedback.Text="已复制  "+cmd;});x+=w+10;
        }
        feedback=Line(help,"更多窗口和常见问题见随包的《使用说明》。",16,82,658,31,13,Teal);
        FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy){e.Cancel=true;feedback.Text="请等待当前检查或写入完成。";}};
        ResumeLayout(true);
    }
    void Browse(){
        using(var box=new OpenFileDialog{Title="选择 Steam 里的原版 hoi4.exe",Filter="原版程序 (hoi4.exe)|hoi4.exe",FileName="hoi4.exe",RestoreDirectory=true}){
            if(box.ShowDialog(this)==DialogResult.OK && string.Equals(Path.GetFileName(box.FileName),"hoi4.exe",StringComparison.OrdinalIgnoreCase))
                Scan(Path.GetDirectoryName(box.FileName));
        }
    }
    void RefreshButtons(){
        bool fontOK=family.SelectedIndex==0?wk:black;
        fontState.Text=fontOK?"字体校验通过":family.SelectedIndex==0?"请完整解压玩家包":"本机黑体不匹配，请选文楷";
        make.Enabled=!busy && valid && installed==-1 && fontOK;
        launch.Enabled=shortcut.Enabled=!busy && valid && installed>=0 && installed/6==edition;
        make.BackColor=make.Enabled?Teal:Mist;
        launch.BackColor=launch.Enabled?Teal:Mist;
        remove.Enabled=!busy && installed>=0;
        select.Enabled=find.Enabled=!busy;
        family.Enabled=pixels.Enabled=!busy && installed<0;
        progress.Visible=busy;
    }
    static bool Good(string path,string hash) {
        try{return File.Exists(path)&&Localizer.HashFile(path)==hash;}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    async void Scan(string location){
        if(busy)return;
        busy=true;valid=false;installed=-1;
        report.Text="正在核对版本和字体…";detail.Text="";copyState.Text="";RefreshButtons();
        try{
            dir=location??await Task.Run(()=>Libraries.Locate());
            folder.Text=String.IsNullOrEmpty(dir)?"未找到安装目录。请点「手动选择」，选中原版 hoi4.exe。":dir;
            await Task.Run(()=>{
                wk=Good(Localizer.FontPath(false),Localizer.WenKai);
                black=Good(Localizer.FontPath(true),Localizer.SimHei);
                if(!String.IsNullOrEmpty(dir)){
                    edition=File.Exists(Localizer.Original(dir))?Localizer.Edition(Localizer.HashFile(Localizer.Original(dir))):-1;
                    valid=edition>=0;
                    installed=Localizer.Installed(dir);
                }
            });
            report.Text=valid?(edition==0?"Steam  v1.20.2.0.25c1  (1ca0)":"Steam  v1.20.2.1.0f3f"):"尚未匹配支持的版本";
            bool stale=valid && installed>=0 && installed/6!=edition;
            detail.Text=!valid?Localizer.Unsupported:stale?"游戏已更新。请点「移除副本」，再用新版本生成。":installed>=0?"已验证汉化副本。保持 Steam 运行，点击「启动汉化版」进入游戏。":
                "退出游戏后点击「生成汉化版」。将在游戏目录新增 "+Localizer.CopyName+"。";
            copyState.Text=stale?"旧版副本":installed>=0?"副本已就绪":"尚未生成";
            if(installed>=0){family.SelectedIndex=installed%6/3;pixels.SelectedIndex=installed%3;}
            else if(!wk && black)family.SelectedIndex=1;
        }catch(Exception ex){
            installed=-2;report.Text="无法操作此目录";detail.Text=ex.Message+"  可手动选择其他安装目录。";copyState.Text="请核对文件";
        }finally{
            report.ForeColor=valid && installed!=-2?Teal:Color.FromArgb(152,69,8);
            busy=false;RefreshButtons();
        }
    }
    void ConfirmRemove(){
        if(MessageBox.Show(this,"只移除已验证的汉化副本，原版和存档保留。自行创建的快捷方式请另行移除。\n\n"+Localizer.Copy(dir),
            "确认移除副本？",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)Run(3);
    }
    async void Run(int action){
        if(busy)return;
        int option=family.SelectedIndex*3+pixels.SelectedIndex;
        busy=true;RefreshButtons();
        feedback.Text=action==1?"正在生成并核对副本…":action==2?"正在重新校验原版和副本…":"正在核对并移除副本…";
        try{
            await Task.Run(()=>{if(action==1)Localizer.Install(dir,option);else if(action==2)Localizer.Start(dir,false);else Localizer.Remove(dir);});
            feedback.Text=action==1?"生成成功。现在可以直接启动，或创建桌面快捷方式。":action==2?"已请求启动。进入单人局后打开控制台。":"已移除汉化副本。";
        }catch(Exception ex){feedback.Text="操作未完成，请查看提示。";Warn(ex.Message);}
        finally{busy=false;Scan(dir);}
    }
    internal static void SaveLink(string dest,string path){
        if(File.Exists(dest))throw new IOException("同名快捷方式已存在，未覆盖。");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(dest);
        link.TargetPath=Application.ExecutablePath;
        link.Arguments="--launch \""+path+"\"";
        link.WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory;
        link.Description="检查版本并启动钢铁雄心 IV 汉化副本";
        link.Save();
    }
    void Shortcut(){
        SaveLink(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"钢铁雄心 IV - ImGui 中文.lnk"),dir);
        feedback.Text="已创建快捷方式。请保留工具所在文件夹，快捷方式通过它核对版本。";
    }
    [STAThread] static void Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try{
            if(args.Length==2 && args[0]=="--launch"){
                Localizer.Start(Path.GetFullPath(args[1]),false);return;
            }
            var ui=new Player();
            ui.Shown+=delegate{ui.Scan(null);};
            Application.Run(ui);
        }catch(Exception ex){ MessageBox.Show(ex.Message,"HOI4 ImGui 中文化工具",MessageBoxButtons.OK,MessageBoxIcon.Warning); }
    }
}
