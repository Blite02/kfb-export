# Setup · 安装说明

[English README](../README.md) · [中文首页](../README.zh-CN.md)

## Files and runtimes

The public release provides the Windows desktop interface. You need Windows with .NET Framework 4.8 and the **x86** Microsoft Visual C++ 2010 SP1 runtime used by the converter, even on 64-bit Windows.

If you already use [mjiansun/kfb2svs](https://github.com/mjiansun/kfb2svs), locate the three matching files in your trusted, authorized installation. Copy them together. The desktop app calls the converter directly and does not use the original batch file.

```text
KFBExport.exe
x86/
    KFbioConverter.exe
    ImageOperationLib.dll
    turbojpeg.dll
```

For the compiled release, the folder containing `KFBExport.exe` is the extracted application folder. For a source build it is `bin`. Avoid a second nested `x86` folder. No QuPath installation is needed for conversion.

Start with one non-sensitive slide and an empty output folder. Check the image, zoom levels and pixel calibration in your viewer before processing a large batch. When reporting problems, remove identifying information from paths, screenshots and CSV files.

| Symptom | Check |
| --- | --- |
| App asks for converter files | Confirm that the three files are directly inside the adjacent `x86` folder. |
| Converter cannot start | Confirm the x86 runtime is present and the three components are from the same distribution. |
| A file is skipped | A matching output already exists. Choose **Rename** or an empty destination if you want another copy. |
| Export fails on one slide | Check available space, a writable destination and a shorter path. Test with the original converter if available. Some KFB variants may be unsupported. |
| Fewer levels than expected | The requested count and the reader's resolution levels can differ. Check the [validation notes](validation.md). |

The unsigned GUI ZIP can be compared with the accompanying checksum using `Get-FileHash -Algorithm SHA256 .\KFB-Export-GUI-1.0.0-Windows.zip` in PowerShell. A checksum can detect file changes. It does not identify the publisher.

## 中文安装说明

公开版提供已编译的 Windows 图形界面。需要 .NET Framework 4.8 和原转换器依赖的 Microsoft Visual C++ 2010 SP1 **x86** 运行库，64 位电脑也要用 x86 版。

已在使用 [mjiansun/kfb2svs](https://github.com/mjiansun/kfb2svs) 的用户，可从本机可信且有权使用的版本中复制上面列出的三个配套文件。把它们直接放到主程序旁的 `x86` 文件夹，避免变成 `x86\x86`。自行编译的用户请放到 `bin\x86`。本界面直接调用转换器，无需复制旧的批处理脚本，也不依赖 QuPath。

建议先用一张无敏感信息的切片和空目录试运行，在读片软件中核对画面、缩放及像素标定。反馈问题时，请遮住路径、截图和清单中的可识别信息。

- **提示缺少文件或无法启动**　逐个核对文件名、位置、来源版本和 x86 运行库。
- **已有文件被跳过**　选择 **自动改名** 或其他空目录。
- **部分切片失败**　检查磁盘空间、目录写入权限，尝试较短的本机路径，并用原转换器交叉验证。部分 KFB 版本可能不兼容。
- **实际层数少于设置值**　请求层数与查看器报告的分辨率层数可能不同，详见[测试记录](validation.md)。

本程序未做数字签名。可在 PowerShell 中用上述命令计算 ZIP 的 SHA-256 并与下载页校验文件比对。校验值可以帮助发现文件变化，无法证明发布者身份。
