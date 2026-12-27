using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace KfbExport {
internal enum Stage { Waiting, Running, Done, Skipped, Failed, Stopped }

internal sealed class Slide {
    public string Input, Relative, Output, ErrorEn = "", ErrorZh = "", Detail = "";
    public long Bytes;
    public long Written;
    public Stage State;
    public int Levels;
    public string Name { get { return Path.GetFileName(Input); } }
    public string Folder { get { return Path.GetDirectoryName(Input); } }
    public string Size { get { return SizeText(Bytes); } }
    public static string SizeText(long n) {
        double v = n; int i = 0;
        while (v >= 1024 && i < 4) { v /= 1024; i++; }
        return v.ToString("0.##") + new[]{" B"," KB"," MB"," GB"," TB"}[i];
    }
    public string Label { get { return Text(Program.Chinese); } }
    public string Text(bool zh) {
        return (zh ? new[]{"等待中","转换中","已完成","已跳过","失败","已停止"} :
            new[]{"Queued","Exporting","Completed","Skipped","Failed","Stopped"})[(int)State];
    }
    public string Color { get { return new[]{"#53677A","#1161CC","#00745D","#91600A","#C3343D","#8150AC"}[(int)State]; } }
    public string Note { get { return NoteIn(Program.Chinese); } }
    public string NoteIn(bool zh) {
        string s = zh ? ErrorZh : ErrorEn;
        return s + (Detail.Length > 0 ? "  " + Detail : "");
    }
    public string Target { get { return String.IsNullOrEmpty(Note) ? Output : Note; } }
    public string Info { get { return Input + "\n→ " + Output + (Note.Length == 0 ? "" : "\n"+Note); } }
    public void Set(Stage status, string en="", string zh="", string detail="") {
        ErrorEn=en; ErrorZh=zh; Detail=detail; State=status;
    }
}

internal sealed class Scan {
    public readonly List<Slide> Slides = new List<Slide>();
    public readonly List<string> Errors = new List<string>();
    public string Root;
    public int Links;
    private readonly HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public void Add(IEnumerable<string> paths, bool recurse, CancellationToken token) {
        foreach (string path in paths) {
            token.ThrowIfCancellationRequested();
            try {
                string full = Path.GetFullPath(path);
                if (Directory.Exists(full)) {
                    var pending = new Stack<string>(); pending.Push(full);
                    while (pending.Count>0) {
                        token.ThrowIfCancellationRequested();
                        string dir = pending.Pop();
                        if (!seen.Add(dir)) continue;
                        try {
                            foreach (var f in Directory.GetFiles(dir).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)) {
                                token.ThrowIfCancellationRequested(); Include(f,full);
                            }
                            if (recurse) foreach (string child in Directory.GetDirectories(dir).OrderByDescending(x=>x,StringComparer.OrdinalIgnoreCase)) {
                                if ((File.GetAttributes(child)&FileAttributes.ReparsePoint)!=0) { Links++; continue; }
                                pending.Push(child);
                            }
                        } catch (OperationCanceledException) { throw; }
                          catch (Exception e) { Errors.Add(dir+"  "+e.Message); }
                    }
                } else Include(full,Path.GetDirectoryName(full));
            } catch (OperationCanceledException) { throw; }
              catch (Exception e) { Errors.Add(path+"  "+e.Message); }
        }
    }
    void Include(string file, string root) {
        if (!String.Equals(Path.GetExtension(file),".kfb",StringComparison.OrdinalIgnoreCase) || !seen.Add(file)) return;
        try {
            long bytes=new FileInfo(file).Length;
            string rel=file.Substring(root.TrimEnd('\\').Length+1);
            Slides.Add(new Slide{Input=file,Relative=Path.ChangeExtension(rel,"svs"),Bytes=bytes});
            if (Root==null) Root=root;
        } catch (Exception e) { Errors.Add(file+"  "+e.Message); }
    }
}

internal static class Export {
    public static string Engine = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"x86","KFbioConverter.exe");
    public static string[] Missing() {
        return new[]{"KFbioConverter.exe","ImageOperationLib.dll","turbojpeg.dll"}
            .Where(f=>!File.Exists(Path.Combine(Path.GetDirectoryName(Engine),f))).ToArray();
    }
    public static void Plan(IEnumerable<Slide> slides, string root, bool tree, bool rename, int levels, IEnumerable<string> reserved) {
        var used=new HashSet<string>(reserved,StringComparer.OrdinalIgnoreCase);
        foreach (var s in slides) {
            string relative=tree ? s.Relative : Path.GetFileName(s.Relative);
            string wanted=Path.Combine(root,relative);
            string candidate=wanted;
            for (int i=2; used.Contains(candidate) || (rename && (File.Exists(candidate)||Directory.Exists(candidate))); i++)
                candidate=wanted.Substring(0,wanted.Length-4)+" ("+i+").svs";
            used.Add(candidate); s.Output=candidate; s.Levels=levels;
        }
    }

    // Bound the first IFD and require non-zero dimensions. This does not decode pixels.
    public static bool Plausible(string file) {
        using (var f=File.OpenRead(file)) {
            if (f.Length<16) return false;
            int order=f.ReadByte();
            if ((order!=73 && order!=77) || f.ReadByte()!=order) return false;
            Func<int,ulong> read=count=>{
                ulong value=0;
                for(int i=0;i<count;i++) {
                    int b=f.ReadByte(); if (b<0) throw new EndOfStreamException();
                    value|=(ulong)b<<(8*(order==73 ? i : count-1-i));
                }
                return value;
            };
            ulong magic=read(2);
            bool big=magic==43;
            if (big ? (read(2)!=8 || read(2)!=0) : magic!=42) return false;
            int offsetSize=big?8:4, countSize=big?8:2, stride=big?20:12;
            ulong start=read(offsetSize);
            if (start<(big?16UL:8UL) || start>(ulong)(f.Length-countSize)) return false;
            f.Position=(long)start;
            ulong n=read(countSize);
            if (n<3 || n>65535 || f.Position+(long)n*stride+offsetSize>f.Length) return false;
            bool width=false,height=false,offsets=false,counts=false;
            for (int i=0;i<(int)n;i++) {
                long pos=f.Position;
                ulong tag=read(2), type=read(2), items=read(offsetSize);
                if ((tag==256 || tag==257) && items==1 && (type==3 || type==4 || (big && type==16))) {
                    if (read(type==3 ? 2 : type==4 ? 4 : 8)>0) {
                        if (tag==256) width=true; else height=true;
                    }
                }
                if (items>0 && (tag==273 || tag==324)) offsets=true;
                if (items>0 && (tag==279 || tag==325)) counts=true;
                f.Position=pos+stride;
            }
            return width && height && offsets && counts;
        }
    }

    public static void Convert(Slide s,CancellationToken token) {
        string temp=null;
        try {
            token.ThrowIfCancellationRequested();
            if (File.Exists(s.Output)) {
                if (Plausible(s.Output))
                    s.Set(Stage.Skipped,"Already exists","目标已存在");
                else s.Set(Stage.Failed,"Existing output looks incomplete. Choose Rename.","现有文件疑似不完整，请选择自动改名。");
                return;
            }
            if (!File.Exists(s.Input) || new FileInfo(s.Input).Length==0) {
                s.Set(Stage.Failed,"Source missing or empty","源文件缺失或为空"); return;
            }
            string folder=Path.GetDirectoryName(s.Output);
            Directory.CreateDirectory(folder);
            string scratch=Path.Combine(folder,".kfb-"+Guid.NewGuid().ToString("N").Substring(0,16)+".svs");
            if (s.Input.Length>=260 || s.Output.Length>=260 || scratch.Length>=260) {
                s.Set(Stage.Failed,"Shorten the folder or file name.","请缩短路径或文件名。"); return;
            }
            if (File.Exists(scratch)) throw new IOException(scratch);
            temp=scratch;
            var info=new ProcessStartInfo(Engine,"\""+s.Input+"\" \""+temp+"\" "+s.Levels) {
                WorkingDirectory=Path.GetDirectoryName(Engine), UseShellExecute=false, CreateNoWindow=true,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
            };
            int code;
            var log=new StringBuilder();
            DataReceivedEventHandler line=(sender,args)=>{
                if (String.IsNullOrWhiteSpace(args.Data)) return;
                lock(log) { if (log.Length<2000) log.AppendLine(args.Data); }
            };
            using (var p=new Process{StartInfo=info}) {
                p.OutputDataReceived+=line; p.ErrorDataReceived+=line;
                token.ThrowIfCancellationRequested();
                p.Start();
                try {
                    p.StandardInput.Close();
                    p.BeginOutputReadLine(); p.BeginErrorReadLine();
                    var watch=Stopwatch.StartNew();
                    while (!p.WaitForExit(200)) {
                        if (token.IsCancellationRequested) {
                            try { p.Kill(); } catch (InvalidOperationException) {}
                            break;
                        }
                        if (watch.ElapsedMilliseconds<1000) continue;
                        watch.Restart();
                        // Directory entries can report zero until the converter closes its handle.
                        try {
                            using (var stream=new FileStream(temp,FileMode.Open,FileAccess.Read,
                                FileShare.ReadWrite|FileShare.Delete))
                                Interlocked.Exchange(ref s.Written,stream.Length);
                        } catch(IOException) {} catch(UnauthorizedAccessException) {}
                    }
                    p.WaitForExit(); code=p.ExitCode;
                } finally {
                    if (!p.HasExited) { p.Kill(); p.WaitForExit(); }
                }
            }
            token.ThrowIfCancellationRequested();
            if (code==-1073741515 || code==-1073741701) {
                s.Set(Stage.Failed,"Check the VC++ 2010 x86 runtime and DLLs.","请检查 VC++ 2010 x86 运行库及 DLL。"); return;
            }
            if (code!=0 || !File.Exists(temp) || !Plausible(temp)) {
                string hint = "("+code+")";
                if (log.ToString().IndexOf("error:",StringComparison.OrdinalIgnoreCase)>=0) hint+=" KFB";
                s.Set(Stage.Failed,"Conversion failed. Check input, path and free space.",
                    "转换失败，请检查切片、路径及剩余空间。",hint);
                return;
            }
            token.ThrowIfCancellationRequested();
            File.Move(temp,s.Output); temp=null;
            s.Set(Stage.Done);
        } catch (OperationCanceledException) { s.Set(Stage.Stopped); }
          catch (Exception e) { s.Set(Stage.Failed,"Export error","导出错误",e.Message); }
        finally {
            if (temp!=null) {
                try { File.Delete(temp); }
                catch (Exception e) { s.Detail+="  "+temp+"  "+e.Message; }
            }
        }
    }

    static string Csv(string value) {
        value=value??"";
        if (value.TrimStart().Length>0 && "=+-@".IndexOf(value.TrimStart()[0])>=0) value="'"+value;
        return "\""+value.Replace("\"","\"\"")+"\"";
    }
    public static void Report(string path,IEnumerable<Slide> slides,bool zh) {
        using (var w=new StreamWriter(path,false,new UTF8Encoding(true))) {
            w.WriteLine(zh ? "源文件,目标文件,源文件字节数,请求层数,状态,说明" : "Source,Target,Source bytes,Requested levels,Status,Notes");
            foreach (var s in slides)
                w.WriteLine(String.Join(",",new[]{s.Input,s.Output,s.Bytes.ToString(),s.Levels.ToString(),s.Text(zh),s.NoteIn(zh)}.Select(Csv)));
        }
    }
}
}
