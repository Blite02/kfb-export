using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace KfbExport {
internal class Tests {
    static void Require(bool ok,string name) {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS "+name);
    }
    // Minimal TIFF directory for the structural check only.
    static void Fixture(string path) {
        using(var w=new BinaryWriter(File.Create(path))) {
            w.Write(new byte[]{73,73,42,0,8,0,0,0,4,0});
            foreach (int tag in new[]{256,257,273,279}) {
                w.Write((ushort)tag);w.Write((ushort)4);w.Write(1);w.Write(tag==273?62:1);
            }
            w.Write(0);w.Write((byte)12);
        }
    }
    static void Capture(Program p,string file) {
        var grid=p.Get<Grid>("Surface");
        p.Win.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)grid.ActualWidth+52,(int)grid.ActualHeight+38,96,96,PixelFormats.Pbgra32);
        var canvas=new DrawingVisual();
        using(var dc=canvas.RenderOpen()) {
            dc.DrawRectangle(p.Win.Background,null,new Rect(0,0,bitmap.PixelWidth,bitmap.PixelHeight));
            dc.DrawRectangle(new VisualBrush(grid){Stretch=Stretch.Fill},null,new Rect(26,18,grid.ActualWidth,grid.ActualHeight));
        }
        bitmap.Render(canvas);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var stream=File.Create(file)) png.Save(stream);
    }
    [STAThread] static int Main() {
        var app=new Application();
        int result=1;
        app.Startup+=async (sender,args)=>{
            string root=Path.Combine(Path.GetTempPath(),"KFB-test-"+Guid.NewGuid().ToString("N"));
            try {
                string dir=Path.Combine(root,"测试 slides"), sub=Path.Combine(dir,"Batch A");
                Directory.CreateDirectory(sub);
                string f=Path.Combine(dir,"Sample 01.kfb"), g=Path.Combine(sub,"Sample 01.KFB");
                File.WriteAllText(f,"invalid");File.WriteAllText(g,"invalid");File.WriteAllText(f+"x","ignore");
                var scan=new Scan();scan.Add(new[]{dir,f},false,CancellationToken.None);
                Require(scan.Slides.Count==1,"nonrecursive scan, extension check, deduplication");
                var p=new Program(false);
                p.Win.WindowStartupLocation=WindowStartupLocation.Manual;
                p.Win.Left=-20000;p.Win.Top=-20000;p.Win.ShowInTaskbar=false;p.Win.ShowActivated=false;
                p.Win.Show();
                Require(!Program.Chinese && p.Get<Button>("Start").Content.ToString()=="Start export","English on first launch");
                Capture(p,"bin/empty.png");
                await p.Import(new[]{dir,sub,f});
                Require(p.Rows.Count==2 && p.Rows[1].Output==Path.Combine(dir,@"SVS\Batch A\Sample 01.svs"),"recursive scan, case insensitive, preserved tree");
                var folder=Path.Combine(root,"out");
                Directory.CreateDirectory(folder);
                Export.Plan(p.Rows,folder,false,false,9,new string[0]);
                Require(p.Rows[1].Output.EndsWith(" (2).svs"),"queue name conflicts");
                var test=p.Rows[0];var original=test.Output;
                Fixture(original);
                Require(Export.Plausible(original) && !Export.Plausible(f),"TIFF tags and invalid input");
                Export.Convert(test,CancellationToken.None);
                Require(test.State==Stage.Skipped && File.Exists(original),"skip without overwrite");
                Export.Plan(p.Rows,folder,false,true,6,new string[0]);
                Require(test.Output.EndsWith(" (2).svs") && p.Rows[1].Output.EndsWith(" (3).svs") && test.Levels==6,"rename policy and level count");
                Export.Convert(test,new CancellationToken(true));
                Require(test.State==Stage.Stopped && !File.Exists(test.Output),"cancellation");
                File.WriteAllText(test.Output,"partial");
                Export.Convert(test,CancellationToken.None);
                Require(test.State==Stage.Failed && File.ReadAllText(test.Output)=="partial","preserve damaged existing files");
                string csv=Path.Combine(root,"list.csv");
                Export.Report(csv,p.Rows,true);
                Require(File.ReadAllText(csv).Contains("失败"),"localized CSV");
                p.Get<Button>("Language").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(Program.Chinese && p.Rows.Count==2 && test.Label=="失败","language switch preserves queue");
                if(Export.Missing().Length==0) {
                    p.Get<TextBox>("Output").Text=Path.Combine(root,"invalid");
                    await p.Run(false);
                    Require(p.Rows.All(r=>r.State==Stage.Failed && !File.Exists(r.Output)),"real converter rejects invalid slides and continues");
                    Require(!Directory.EnumerateFiles(Path.Combine(root,"invalid"),"*",SearchOption.AllDirectories).Any(),"no partial files after failure");
                }
                p.Rows.Clear();
                p.Get<TextBox>("Output").Text=@"D:\Slides\SVS";
                for(int i=1;i<=3;i++) p.Rows.Add(new Slide{
                    Input=@"D:\Slides\Study A\Sample 0"+i+".kfb",Relative=@"Study A\Sample 0"+i+".svs",Bytes=524288000+i*18874368,
                    Output=@"D:\Slides\SVS\Study A\Sample 0"+i+".svs",Levels=9});
                await System.Threading.Tasks.Task.Delay(350);
                p.Translate();Capture(p,"bin/zh.png");
                Program.Chinese=false;p.Translate();Capture(p,"bin/en.png");
                p.Win.Width=p.Win.MinWidth;p.Win.Height=p.Win.MinHeight;Capture(p,"bin/small.png");
                result=0;
            } catch(Exception ex) {Console.WriteLine(ex);}
            finally {if(Directory.Exists(root)) Directory.Delete(root,true);}
            app.Shutdown();
        };
        app.Run();return result;
    }
}
}
