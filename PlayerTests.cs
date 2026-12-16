using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
// Compile with /main:PlayerTests. All write tests use a new private directory.
internal static class PlayerTests {
    static void Assert(bool b){if(!b)throw new Exception("test failed");}
    static void Refused(Action op) {
        try {op();} catch(IOException){return;} catch(InvalidDataException){return;}
        throw new Exception("expected refusal");
    }
    [STAThread] static void Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var root=Path.Combine(Path.GetTempPath(),"HOI4 测试 "+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string src=Localizer.Original(root),dest=Localizer.Copy(root);
        Console.WriteLine(root);
        Assert(Libraries.Paths("C:\\Steam","\"path\"  \"D:\\\\SteamLibrary\"").Last()==@"D:\SteamLibrary");
        Assert(Libraries.Paths("C:\\Steam","").Count()==1);
        Console.WriteLine("Steam detection: "+(File.Exists(Path.Combine(Libraries.Locate(),"hoi4.exe"))?"found":"manual"));
        var lnk=Path.Combine(root,"test.lnk");
        Player.SaveLink(lnk,root);Refused(()=>Player.SaveLink(lnk,root));
        Assert(File.Exists(lnk));File.Delete(lnk);
        File.WriteAllText(src,"bad original");
        Refused(()=>Localizer.Install(root,2));Assert(!File.Exists(dest));File.Delete(src);
        File.Copy(args[0],src);
        string originalHash=Localizer.HashFile(src);
        int edition=Localizer.Edition(originalHash);
        Assert(edition>=0);
        File.WriteAllText(dest,"unknown");
        Refused(()=>Localizer.Install(root,2));Refused(()=>Localizer.Start(root,true));Refused(()=>Localizer.Remove(root));
        Assert(File.ReadAllText(dest)=="unknown");File.Delete(dest);
        Console.WriteLine("PASS: shortcut, original mismatch, collision, invalid launch/removal");
        using(var ui=new Player()){
            ui.ShowInTaskbar=false;ui.StartPosition=FormStartPosition.Manual;ui.Location=new Point(-24000,-24000);ui.Show();
            typeof(Player).GetMethod("Scan",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(ui,new object[]{root});
            var until=DateTime.UtcNow.AddSeconds(8);
            while((bool)typeof(Player).GetField("busy",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(ui) && DateTime.UtcNow<until){Application.DoEvents();System.Threading.Thread.Sleep(5);}
            var path=(Label)typeof(Player).GetField("folder",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(ui);
            path.Text=@"D:\SteamLibrary\steamapps\common\Hearts of Iron IV";
            using(var bmp=new Bitmap(ui.Width,ui.Height)){
                ui.DrawToBitmap(bmp,new Rectangle(Point.Empty,ui.Size));
                bmp.Save(Path.Combine(root,"preview.png"),System.Drawing.Imaging.ImageFormat.Png);
            }
        }
        foreach(int k in new[]{2,0,1,3,4,5}) {
            if(!File.Exists(Localizer.FontPath(k>=3))) {Console.WriteLine("not available: "+k);continue;}
            var sw=Stopwatch.StartNew();
            Localizer.Install(root,k);Assert(Localizer.Installed(root)==k+6*edition);
            Localizer.Start(root,true);Refused(()=>Localizer.Install(root,k));
            if(k==2) {
                File.Copy(dest,Path.Combine(root,"test18.exe"));
                if(args.Length>1){
                    File.Delete(src);File.Copy(args[1],src);
                    Assert(Localizer.Edition(Localizer.HashFile(src))==1-edition);
                    Refused(()=>Localizer.Start(root,true));
                    Console.WriteLine("PASS: blocked cross-version launch");
                }
                using(var f=File.OpenWrite(src)){f.WriteByte(0);}
                Refused(()=>Localizer.Start(root,true));
                File.Delete(src);File.Copy(args[0],src);
            }
            Localizer.Remove(root);
            Assert(!File.Exists(dest) && Localizer.HashFile(src)==originalHash);
            Console.WriteLine("PASS "+k+" install, hash, prelaunch, removal, original intact. "+sw.ElapsedMilliseconds+" ms");
        }
        Assert(Directory.GetFiles(root,"*.tmp").Length==0);
        File.Delete(src);
        Console.WriteLine("PASS. Preview and local audit copy retained only in test folder.");
    }
}
