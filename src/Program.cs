using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyProduct("KFB Export")]
[assembly: AssemblyDescription("Batch KFB to SVS export")]

namespace KfbExport {
internal sealed class Program {
    internal static bool Chinese;
    internal readonly Window Win;
    internal readonly ObservableCollection<Slide> Rows=new ObservableCollection<Slide>();
    readonly DataGrid table;
    readonly TextBox output;
    readonly ComboBox levels,policy;
    readonly ProgressBar progress;
    readonly DispatcherTimer preview;
    readonly string prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"KfbExport","preferences.txt");
    CancellationTokenSource cancel;
    bool busy, scanning, configuring, closing, custom, remember;
    int completed,total;
    Slide current;
    readonly Stopwatch timer=new Stopwatch();

    [DllImport("kernel32.dll")] static extern uint SetErrorMode(uint mode);
    [STAThread] static void Main(string[] args) {
        SetErrorMode(3);
        try {
            var app=new Application();
            var p=new Program(true);
            p.Win.Loaded+=async (o,e)=>{ if (args.Length>0) await p.Import(args); };
            app.Run(p.Win);
        } catch(Exception e) {
            MessageBox.Show(e.GetBaseException().Message,"KFB Export",MessageBoxButton.OK,MessageBoxImage.Error);
        }
    }
    internal T Get<T>(string key) where T:class { return (T)Win.FindName(key); }
    Button Btn(string key) {return Get<Button>(key);}
    CheckBox Check(string key) {return Get<CheckBox>(key);}
    TextBlock Txt(string key) {return Get<TextBlock>(key);}
    static string L(string en,string zh) {return Chinese ? zh : en;}
    void Alert(string message) { MessageBox.Show(Win,message,"KFB Export",MessageBoxButton.OK,MessageBoxImage.Information); }
    void Save() {
        if (!remember) return;
        try {
            Directory.CreateDirectory(Path.GetDirectoryName(prefs));
            File.WriteAllLines(prefs,new[]{Chinese?"zh":"en",levels.SelectedItem.ToString(),
                Check("Recursive").IsChecked.ToString(),Check("KeepTree").IsChecked.ToString()});
        } catch (IOException) {} catch (UnauthorizedAccessException) {}
    }
    internal Program(bool usePrefs) {
        remember=usePrefs;
        using (var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
            Win=(Window)XamlReader.Load(stream);
        Win.Height=Math.Min(Win.Height,SystemParameters.WorkArea.Height);
        Win.Width=Math.Min(Win.Width,SystemParameters.WorkArea.Width);
        table=Get<DataGrid>("Table"); output=Get<TextBox>("Output");
        levels=Get<ComboBox>("Levels"); policy=Get<ComboBox>("Policy"); progress=Get<ProgressBar>("Progress");
        levels.ItemsSource=Enumerable.Range(2,8).ToArray(); levels.SelectedIndex=7;
        Chinese=false;
        if (usePrefs && File.Exists(prefs)) {
            try {
                var settings=File.ReadAllLines(prefs);
                if(settings.Length>=4) {
                    Chinese=settings[0]=="zh";
                    int n;
                    if (Int32.TryParse(settings[1],out n) && n>=2 && n<=9) levels.SelectedItem=n;
                    Check("Recursive").IsChecked=settings[2]!="False";
                    Check("KeepTree").IsChecked=settings[3]!="False";
                }
            } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
        table.ItemsSource=Rows;
        preview=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
        preview.Tick+=(o,e)=>{ preview.Stop(); Replan(); };
        var clock=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        clock.Tick+=(o,e)=>{ if(busy) ShowStatus(); };
        clock.Start();
        Win.Closed+=(o,e)=>{clock.Stop();preview.Stop();};
        Win.Closing+=(o,e)=>{
            if(busy) {
                e.Cancel=true;
                if (!closing && MessageBox.Show(Win,L("Stop this batch and close? Finished slides will be kept.","停止本批任务并退出？已完成的切片会保留。"),
                    "KFB Export",MessageBoxButton.YesNo,MessageBoxImage.Question)==MessageBoxResult.Yes) {
                    closing=true; cancel.Cancel(); Update();
                }
            } else Save();
        };
        Btn("Language").Click+=(o,e)=>{Chinese=!Chinese; Translate(); Save();};
        Btn("AddFiles").Click+=async (o,e)=>{
            var dialog=new OpenFileDialog{Filter=L("KFB slides","KFB 切片")+"|*.kfb",Multiselect=true,Title=L("Add slides","添加切片")};
            if(dialog.ShowDialog(Win)==true) await Import(dialog.FileNames);
        };
        Btn("AddFolder").Click+=async (o,e)=>{
            string dir=FolderPicker.Choose(Win,L("Choose a folder containing KFB slides","选择包含 KFB 的文件夹"));
            if(dir!=null) await Import(new[]{dir});
        };
        Btn("Browse").Click+=(o,e)=>{
            string dir=FolderPicker.Choose(Win,L("Choose an output folder","选择导出目录"));
            if(dir!=null) {output.Text=dir;custom=true;Replan();}
        };
        Btn("Open").Click+=(o,e)=>{
            try {
                string dir=Destination();
                if (Directory.Exists(dir)) Process.Start("explorer.exe","\""+dir+"\"");
                else Alert(L("The folder will be created when export starts.","开始导出后将创建该文件夹。"));
            } catch(Exception err) {Alert(err.Message);}
        };
        Btn("Clear").Click+=(o,e)=>{Rows.Clear(); Reset();};
        Btn("Remove").Click+=(o,e)=>Remove();
        table.SelectionChanged+=(o,e)=>Btn("Remove").IsEnabled=!busy && table.SelectedItems.Count>0;
        table.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Delete && !busy) {Remove();e.Handled=true;}};
        table.MouseDoubleClick+=(o,e)=>{
            var s=table.SelectedItem as Slide;
            if(s!=null) Alert(s.Info);
        };
        output.TextChanged+=(o,e)=>{
            if (!configuring) { custom=output.Text.Trim().Length>0; Change(); }
        };
        policy.SelectionChanged+=(o,e)=>{ if(!configuring) Change(); };
        levels.SelectionChanged+=(o,e)=>Change();
        Check("KeepTree").Click+=(o,e)=>Change();
        Btn("Start").Click+=async (o,e)=>{
            if (busy) {cancel.Cancel();Update();}
            else await Run(false);
        };
        Btn("Retry").Click+=async (o,e)=>await Run(true);
        Btn("Report").Click+=(o,e)=>{
            var dialog=new SaveFileDialog{Filter="CSV|*.csv",FileName="KFB-export-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".csv",DefaultExt=".csv"};
            if (dialog.ShowDialog(Win)==true) {
                try {
                    if(!String.Equals(Path.GetExtension(dialog.FileName),".csv",StringComparison.OrdinalIgnoreCase)) {
                        Alert(L("Choose a .csv file.","请选择 .csv 文件。")); return;
                    }
                    Export.Report(dialog.FileName,Rows,Chinese);
                } catch(Exception err) { Alert(err.Message); }
            }
        };
        Win.PreviewDragOver+=(o,e)=>{
            e.Effects=!busy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled=true;
        };
        Win.PreviewDrop+=async (o,e)=>{
            e.Handled=true;
            if(!busy && e.Data.GetDataPresent(DataFormats.FileDrop))
                await Import((string[])e.Data.GetData(DataFormats.FileDrop));
        };
        Translate();
    }
    internal void Translate() {
        configuring=true;
        Win.Title=L("KFB Export  ·  Batch converter","KFB Export  ·  批量转换");
        Btn("Language").Content=L("简体中文","English");
        Txt("Subtitle").Text=L("Whole-slide image batch converter","全切片图像批量转换");
        Btn("AddFiles").Content=L("+  Add files","＋  添加文件");
        Btn("AddFolder").Content=L("Add folder","添加文件夹");
        Txt("DragHint").Text=L("or drop files and folders anywhere","也可以将文件和文件夹拖入窗口");
        Check("Recursive").Content=L("Include subfolders","扫描子文件夹");
        Txt("Queue").Text=L("Export queue","导出队列");
        Btn("Report").Content=L("Save CSV","保存清单");
        Btn("Remove").Content=L("Remove","移除选中");
        Btn("Clear").Content=L("Clear all","清空队列");
        var headers=Chinese ? new[]{"文件名","大小","源文件夹","状态","目标路径 / 说明"} :
            new[]{"Slide","Size","Source folder","Status","Output / details"};
        for(int i=0;i<headers.Length;i++) table.Columns[i].Header=headers[i];
        Txt("DropTitle").Text=L("Drop KFB slides here","将 KFB 切片拖到这里");
        Txt("DropNote").Text=L("Add one slide or an entire folder to get started.","可一次添加多张切片或整个文件夹。");
        Txt("Destination").Text=L("Output folder","导出目录");
        Btn("Browse").Content=L("Browse…","浏览…");
        Btn("Open").Content=L("Open folder  ↗","打开目录  ↗");
        Txt("Pyramid").Text=L("Pyramid levels","金字塔层数");
        Txt("Conflict").Text=L("Existing files","已有文件");
        Check("KeepTree").Content=L("Keep subfolders","保留子目录结构");
        Txt("Placeholder").Text=L("Defaults to an SVS folder in the first source folder","默认在首个源文件夹内新建 SVS 文件夹");
        Btn("Retry").Content=L("Retry failed","重试失败项");
        int index=Math.Max(0,policy.SelectedIndex);
        policy.ItemsSource=Chinese ? new[]{"跳过","自动改名"} : new[]{"Skip","Rename"};
        policy.SelectedIndex=index;
        configuring=false;
        table.Items.Refresh();
        Update();
    }
    void Remove() {
        foreach (Slide s in table.SelectedItems.Cast<Slide>().ToArray()) Rows.Remove(s);
        Reset();
    }
    void Reset() {
        if (Rows.Count==0) {custom=false; SetPath("");}
        Replan();
    }
    void SetPath(string value) { configuring=true; output.Text=value; configuring=false; }
    void Change() {
        preview.Stop();
        if (busy) return;
        preview.Start();
        Update();
    }
    string Destination() {
        string raw=output.Text.Trim().Trim('"');
        if(raw.Length==0 || !(raw.StartsWith(@"\\") || (raw.Length>=3 && raw[1]==':' && (raw[2]=='\\'||raw[2]=='/'))))
            throw new IOException(L("Choose an absolute output path.","请选择完整的导出路径。"));
        return Path.GetFullPath(raw);
    }
    void Replan() {
        preview.Stop();
        if(busy) return;
        total=completed=0;
        foreach (Slide s in Rows) {s.Set(Stage.Waiting); s.Output="";s.Levels=(int)levels.SelectedItem;}
        if(Rows.Count>0) {
            try { Export.Plan(Rows,Destination(),Check("KeepTree").IsChecked==true,policy.SelectedIndex==1,(int)levels.SelectedItem,new string[0]); }
            catch(Exception ex) { foreach (Slide s in Rows) s.Detail=ex.Message; }
        }
        table.Items.Refresh(); Update();
    }
    void Begin(bool scan) {
        preview.Stop();
        cancel=new CancellationTokenSource(); busy=true;scanning=scan;current=null;
        completed=total=0;timer.Restart();Update();
    }
    void End() {
        timer.Stop();busy=scanning=false;cancel.Dispose();cancel=null;current=null;Update();
        if(closing) Win.Dispatcher.BeginInvoke(new Action(Win.Close));
    }
    internal async Task Import(string[] paths) {
        if (busy) return;
        var scan=new Scan();
        bool recurse=Check("Recursive").IsChecked==true;
        Begin(true);
        try {
            await Task.Run(()=>scan.Add(paths,recurse,cancel.Token));
            if(cancel.IsCancellationRequested) return;
            var existing=new HashSet<string>(Rows.Select(s=>s.Input),StringComparer.OrdinalIgnoreCase);
            int before=Rows.Count;
            foreach (var slide in scan.Slides) if(existing.Add(slide.Input)) Rows.Add(slide);
            if(before==0 && Rows.Count>0 && !custom) SetPath(Path.Combine(scan.Root,"SVS"));
            if(scan.Errors.Count>0 || scan.Links>0) Alert(L("Some paths were skipped. Errors / links  ","部分路径未扫描。错误数 / 链接数  ")+scan.Errors.Count+" / "+scan.Links+"\n"+String.Join("\n",scan.Errors.Take(4)));
            else if(before==Rows.Count) Alert(L("No new .kfb slides found. Duplicates are ignored.","没有发现新的 .kfb 切片，重复文件会自动忽略。"));
        } catch(OperationCanceledException) {}
          catch(Exception ex) {Alert(ex.Message);}
        finally { End();Replan(); }
    }
    internal async Task Run(bool retry) {
        if (busy || Rows.Count==0) return;
        var missing=Export.Missing();
        if (missing.Length>0) {
            Alert(L("Place these files in the x86 folder next to KFB Export.","请将以下文件放在程序旁的 x86 文件夹内。")+"\n"+String.Join("\n",missing));return;
        }
        try {
            string folder=Destination();
            if (File.Exists(folder)) {Alert(L("Select a directory, not a file.","请选择文件夹。"));return;}
            bool resume=CanResume() && !retry;
            if(preview.IsEnabled || (!retry && !resume)) Replan();
            var work=Rows.Where(s=>retry ? s.State==Stage.Failed :
                s.State==Stage.Waiting || s.State==Stage.Stopped).ToArray();
            if(work.Length==0) return;
            if(!retry && !resume) Export.Plan(work,folder,Check("KeepTree").IsChecked==true,policy.SelectedIndex==1,(int)levels.SelectedItem,new string[0]);
            foreach (Slide s in work) {s.Set(Stage.Waiting);s.Written=0;}
            Begin(false);total=work.Length;Save();
            foreach (Slide s in work) {
                if(cancel.IsCancellationRequested) break;
                current=s; s.Set(Stage.Running);table.Items.Refresh();table.ScrollIntoView(s);ShowStatus();
                await Task.Run(()=>Export.Convert(s,cancel.Token));
                if(s.State!=Stage.Stopped) completed++;
                table.Items.Refresh();
            }
        } catch(Exception e) {Alert(e.Message);}
        finally {if(busy) End();}
    }
    bool CanResume() {
        return total>0 && !preview.IsEnabled && Rows.Any(s=>s.State==Stage.Stopped || s.State==Stage.Waiting);
    }
    void Update() {
        bool has=Rows.Count>0,failed=Rows.Any(s=>s.State==Stage.Failed);
        Txt("Volume").Text=Rows.Count+L(Rows.Count==1?" file":" files"," 个文件")+"   ·   "+Slide.SizeText(Rows.Sum(s=>s.Bytes));
        Get<StackPanel>("Empty").Visibility=has ? Visibility.Collapsed : Visibility.Visible;
        table.Visibility=has ? Visibility.Visible : Visibility.Hidden;
        Txt("Placeholder").Visibility=String.IsNullOrEmpty(output.Text) ? Visibility.Visible : Visibility.Collapsed;
        foreach(string key in new[]{"AddFiles","AddFolder","Browse","Recursive","KeepTree","Levels","Policy","Output"})
            Get<UIElement>(key).IsEnabled=!busy;
        Btn("Clear").IsEnabled=has&&!busy;
        Btn("Remove").IsEnabled=table.SelectedItems.Count>0&&!busy;
        Btn("Report").IsEnabled=has&&!busy&&!preview.IsEnabled;
        Btn("Open").IsEnabled=!String.IsNullOrWhiteSpace(output.Text);
        Btn("Start").IsEnabled=busy ? !cancel.IsCancellationRequested : has;
        Btn("Start").Content=busy ? (cancel.IsCancellationRequested ? L("Stopping…","正在停止…") : L("Stop","停止")) :
            CanResume() ? L("Resume batch","继续导出") : L("Start export","开始导出");
        Btn("Start").Background=busy ? Brushes.Firebrick : (Brush)Win.FindResource("accent");
        Btn("Retry").Visibility=!busy&&failed&&!preview.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        ShowStatus();
    }
    void ShowStatus() {
        progress.IsIndeterminate=scanning || (busy && completed==0);
        progress.Maximum=Math.Max(1,total);progress.Value=completed;
        string value;
        if (scanning) value=L("Scanning for KFB slides…","正在查找 KFB 切片…");
        else if(busy) {
            long written=current==null ? 0 : Interlocked.Read(ref current.Written);
            value=String.Format("{0} / {1}    ·    {2:00}:{3:00}    ·    {4}{5}",Math.Min(completed+1,total),total,
                (int)timer.Elapsed.TotalMinutes,timer.Elapsed.Seconds,
                written==0 ? "" : Slide.SizeText(written)+L(" written    ·    "," 已写入    ·    "),
                current==null ? "" : current.Name);
        }
        else if(total>0) {
            int done=Rows.Count(s=>s.State==Stage.Done), skipped=Rows.Count(s=>s.State==Stage.Skipped), failed=Rows.Count(s=>s.State==Stage.Failed);
            int left=Rows.Count-done-skipped-failed;
            value=done+L(" completed"," 已完成")+"    ·    "+skipped+L(" skipped"," 已跳过")+"    ·    "+failed+L(" failed"," 失败")+
                (left==0 ? "" : "    ·    "+left+L(" unfinished"," 未完成"));
        } else value=Rows.Count==0 ? L("Ready to add slides","请添加切片") : L("Ready to export","可以开始导出");
        Txt("Status").Text=value; Txt("Status").ToolTip=value;
    }
}
}
