// Windows x64 player build. This implementation accepts two exact Steam inputs.
// The original Python builder is the independent reference for the twelve outputs.
using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Diagnostics;

internal sealed class Localizer
{
    internal const string SourceHash = "7c0be4eabf7dff4b9f0196850587325668f383180ae27a6d50623ce307683ecf";
    internal const string NewHash = "d4584fdaf6593ca08696715c8fb773a87bde28727c92b6b7f796c9b01aab16fe";
    internal static int Edition(string hash){return hash==SourceHash?0:hash==NewHash?1:-1;}
    internal const string WenKai = "f4b8a34d1f838fe411540cb7c97b1c384ac9738a876c4104500bc42508b2312a";
    internal const string SimHei = "9b1959db3b3abeb7efdaec26edf7dfe871a6039de8d614af7248575207be629e";
    internal const string CopyName = "hoi4_ImGui_ZH.exe";
    internal const string Unsupported = "原版文件不匹配。仅支持 Steam v1.20.2.0.25c1 和 v1.20.2.1.0f3f 指定构建。";
    internal static readonly string[] Expected = {
        "c246c3b9a1157258f94ace9f34c73141c8839087327b3fb73f16bc2ca48cf2c6",
        "a4df52a48def55d191e6af0363f9426b719b81263f2078aa2b4d5fe5eba410be",
        "427cff250dec631537c8aa8b3e82d3ff016024f0b4f54f4d00cb68abffaf5b2a",
        "6cc47593bbdec6193d707e0b3a96ff0f14ae656124dd7d9a9ca1424a44e4fe16",
        "3d5e8f70f55b9cd122dc3e55ea33a8bf51f94d796386d475507dcdfefab0dc7f",
        "1df8f439cd59f6469bf4d03dd3187117eb5793c914f12ee10a3138b4b1a2b524",
        "9fb111260ed06b5c349ba9373a7ffa11c43e5f40160e5baa24e4e2f6ee01ab6a",
        "844ca6475cd09cf8dd2f88fb2fc19de3a4391ea67664c9c6d732930da7bb89b8",
        "b2336c97004ba5903e26ed9878ff8932e725bf6806c9420c8f6bd23a47d2a7c1",
        "d0ad55c1d19efbc375081369e2186ea507d50b65bd0a966b35ef6e3ed6115959",
        "f928ce6708165aa988c9d126568dc6fdfd4bd0376edc308a166f28761a1aece5",
        "50b584b248cc01bec6367d354c4324f3b5dc7a57948fa7ebf7963ea4cf7a2f1f"
    };
    internal static readonly int[] Sizes = {13,16,18};
    internal static string FontPath(bool black) {
        return black ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"simhei.ttf")
            : Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"LXGWWenKai-Medium.ttf");
    }
    static string Hex(byte[] bytes) { return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant(); }
    internal static string Hash(byte[] data) {
        using(var sha=SHA256.Create()) return Hex(sha.ComputeHash(data));
    }
    internal static string HashFile(string name) {
        using(var input=File.OpenRead(name)) using(var sha=SHA256.Create()) return Hex(sha.ComputeHash(input));
    }
    static void Check(bool ok,string why) { if(!ok) throw new InvalidDataException(why); }

    // Same literal-only stb stream and Dear ImGui Base85 as font_codec.py.
    static byte[] Pack(byte[] ttf) {
        var st = new MemoryStream();
        var bw = new BinaryWriter(st);
        bw.Write(0x0000bc57); bw.Write(0);
        bw.Write(System.Net.IPAddress.HostToNetworkOrder(ttf.Length)); bw.Write(0x400);
        for(int pos=0; pos<ttf.Length; pos+=65536) {
            int n=Math.Min(65536,ttf.Length-pos);
            bw.Write((byte)7); bw.Write((byte)((n-1)>>8)); bw.Write((byte)(n-1));
            bw.Write(ttf,pos,n);
        }
        uint a=1,b=0;
        foreach(byte ch in ttf) {a=(a+ch)%65521; b=(b+a)%65521;}
        bw.Write((byte)5); bw.Write((byte)250);
        bw.Write(System.Net.IPAddress.HostToNetworkOrder(unchecked((int)((b<<16)|a))));
        while(st.Length%4!=0) bw.Write((byte)0);
        byte[] raw=st.GetBuffer(), text=new byte[st.Length/4*5+1];
        for(int i=0,j=0;i<st.Length;i+=4) {
            uint x=BitConverter.ToUInt32(raw,i);
            for(int k=0;k<5;k++){
                uint r=x%85; x/=85; text[j++]=(byte)(r+(r>=57?36:35));
            }
        }
        bw.Dispose();
        return text;
    }

    byte[] output;
    int cursor,raw,rva;
    int I(int p){return BitConverter.ToInt32(output,p);}
    int U(int p){return BitConverter.ToUInt16(output,p);}
    void Write(int p,byte[] b){Buffer.BlockCopy(b,0,output,p,b.Length);}
    void Put(int p,int n){Write(p,BitConverter.GetBytes(n));}
    static int Align(int n,int a){return (n+a-1)/a*a;}
    int Add(byte[] bytes) {
        cursor=Align(cursor,4);
        int address=rva+cursor-raw;
        Write(cursor,bytes); cursor+=bytes.Length;
        return address;
    }
    void Rel(int p,int addr){Put(p,addr-(p+0xc04));}
    internal byte[] Build(string original,int option) {
        Check(option>=0 && option<6,"无效的字号或字体。");
        bool black=option>=3;
        byte[] source=File.ReadAllBytes(original);
        string sourceId=Hash(source);
        int edition=Edition(sourceId);
        Check(edition>=0,Unsupported);
        byte[] font=File.ReadAllBytes(FontPath(black));
        Check(Hash(font)==(black?SimHei:WenKai),"字体校验失败，请重新解压玩家包或改用内置字体。");
        var data=Pack(font);
        Dictionary<string,object> meta;
        using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(edition==0?"steam.json":"postern.json")))
            meta=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(r.ReadToEnd());
        Check((string)meta["sha256"]==sourceId,"清单与游戏版本不符。");
        output=source;
        int pe=I(60),opt=pe+24,h=opt+U(pe+20)+40*U(pe+6),cert=opt+144;
        int sa=I(opt+32),fa=I(opt+36);
        raw=cursor=I(cert); rva=I(opt+56);
        Check(U(pe+6)==6 && raw+I(cert+4)==source.Length && h+40<=I(opt+60),"原件结构不匹配。");
        output=new byte[raw+data.Length+1024*1024];
        Buffer.BlockCopy(source,0,output,0,raw);
        Array.Clear(output,cert,8); Put(opt+64,0);
        int f=(int)meta["font"];
        Rel(f+3,Add(Encoding.ASCII.GetBytes((black?"SimHei":"LXGWWenKai-Medium")+".ttf, %dpx\0")));
        ushort[] ranges={32,255,0x2000,0x206f,0x2100,0x22ff,0x2500,0x25ff,0x3000,0x30ff,0x4e00,0x9fff,0xff01,0xffef,0};
        byte[] table=new byte[2*ranges.Length];
        Buffer.BlockCopy(ranges,0,table,0,table.Length);
        Rel(f+0x23,Add(table)); Rel(f-0x27,Add(BitConverter.GetBytes((float)Sizes[option%3])));
        Rel(f+0x47,Add(data)+2);
        int size=(data.Length-1)/5*4;
        Put(f+0x2c,size); Put(f+0x11d,size);
        var cache=new Dictionary<string,int>();
        foreach(object item in (System.Collections.IEnumerable)meta["records"]) {
            var row=(System.Collections.IList)item;
            string op=(string)row[0],zh=(string)row[3];
            if(op=="bytes"){Write((int)row[1],Encoding.UTF8.GetBytes(zh));continue;}
            int addr;
            if(!cache.TryGetValue(zh,out addr)) cache[zh]=addr=Add(Encoding.UTF8.GetBytes(zh+"\0"));
            if(op=="lea") Rel((int)row[1]+3,addr);
            else if(op=="va") Write((int)row[1],BitConverter.GetBytes(0x140000000L+addr));
            else if(op=="parts") foreach(System.Collections.IList pair in (System.Collections.IEnumerable)row[1])
                Rel((int)pair[0],addr+(int)pair[1]);
            else throw new InvalidDataException("未知文字类型。");
        }
        int used=cursor-raw,padded=Align(used,fa);
        Write(h,Encoding.ASCII.GetBytes(".imzh"));
        Put(h+8,used);Put(h+12,rva);Put(h+16,padded);Put(h+20,raw);Put(h+36,0x40000040);
        output[pe+6]=7; Put(opt+8,I(opt+8)+padded); Put(opt+56,Align(rva+used,sa));
        Array.Resize(ref output,raw+padded);
        Check(Hash(output)==Expected[option+6*edition],"生成结果校验失败，未保存。");
        return output;
    }

    internal static string Original(string dir){return Path.Combine(dir,"hoi4.exe");}
    internal static string Copy(string dir){return Path.Combine(dir,CopyName);}
    internal static void Idle(){
        foreach(string n in new[]{"hoi4","hoi4_ImGui_ZH"})
            Check(Process.GetProcessesByName(n).Length==0,"请先退出正在运行的钢铁雄心 IV。");
    }
    internal static int Installed(string dir){
        string file=Copy(dir);
        if(!File.Exists(file))return -1;
        Check((File.GetAttributes(file)&FileAttributes.ReparsePoint)==0,"同名文件是链接，已停止操作。");
        int k=Array.IndexOf(Expected,HashFile(file));
        Check(k>=0,"已有同名文件，校验不匹配。请手动核对并备份，工具不会覆盖、启动或删除它。");
        return k;
    }
    internal static void Install(string dir,int option) {
        Idle();
        string dest=Copy(dir),src=Original(dir);
        Check(!File.Exists(dest),"已存在副本。更换字号或字体请先移除已验证的副本。");
        string tmp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
        bool owned=false;
        using(File.OpenRead(src)) {
            byte[] data=new Localizer().Build(src,option);
            try {
                using(var fs=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    owned=true;fs.Write(data,0,data.Length);fs.Flush(true);
                }
                Check(HashFile(tmp)==Expected[option+6*Edition(HashFile(src))],"写入校验失败。");
                File.Move(tmp,dest);
                owned=false;
            } finally {if(owned) File.Delete(tmp);}
        }
    }
    internal static void Remove(string dir) {
        Idle(); Check(Installed(dir)>=0,"未发现可移除的副本。");
        File.Delete(Copy(dir));
    }
    internal static void Start(string dir,bool checkOnly) {
        Idle();
        using(File.OpenRead(Original(dir))) using(File.OpenRead(Copy(dir))) {
            int edition=Edition(HashFile(Original(dir)));
            Check(edition>=0,Unsupported);
            int k=Installed(dir);
            Check(k>=0 && k/6==edition,"游戏版本已变化。请移除旧副本后重新生成。");
            if(!checkOnly){
                Check(Process.GetProcessesByName("steam").Length>0,"请先运行并登录 Steam。");
                Process.Start(new ProcessStartInfo(Copy(dir)){WorkingDirectory=dir,UseShellExecute=false});
            }
        }
    }
}
