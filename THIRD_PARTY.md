# Credits and external components

**KFB Export co-creators** · [Blite02](https://github.com/Blite02) and [ttzccccc](https://github.com/ttzccccc)

## Original project

We thank [mjiansun](https://github.com/mjiansun) for publishing [kfb2svs](https://github.com/mjiansun/kfb2svs). The [original Windows batch script](https://github.com/mjiansun/kfb2svs/blob/09a9cd87956b7f1bdd2ef588c596f0afad549122/x86/kfb2svs.bat) asks for the source and destination directories, enumerates file names and invokes KFbioConverter for each slide. That made it possible to process a folder without typing a command for every file.

KFB Export follows this approach in a separate C# and WPF application. It adds drag and drop, a bilingual queue, per-slide status, conflict handling, retry controls and basic output checks. Actual image conversion is performed by the external converter. We make no claim to authorship of that converter or its libraries.

## Development assistance

ChatGPT (OpenAI) assisted with interface implementation, test design and verification, and English and Simplified Chinese documentation.

## Scope of the license

The MIT license in this distribution applies to the new KFB Export code and accompanying original documentation. The original batch script, vendor binaries, Microsoft runtime and slide data are excluded from both the public source tree and the Windows GUI release.

| Component | Purpose |
| --- | --- |
| KFbioConverter.exe | Reads KFB and writes SVS |
| ImageOperationLib.dll and turbojpeg.dll | Matching libraries from the same x86 converter distribution |
| Microsoft Visual C++ 2010 SP1 x86 | Runtime required by that converter |
| Microsoft .NET Framework 4.8 and WPF | Desktop interface and build environment |

Use components from a trusted source under the terms that apply to each of them. This distribution grants no rights to redistribute external components. Its authors are independent of the original project and the converter vendor.

## 中文致谢与许可范围

**共同创作者**　[Blite02](https://github.com/Blite02) 和 [ttzccccc](https://github.com/ttzccccc)

特别感谢 [mjiansun](https://github.com/mjiansun) 公开 [kfb2svs](https://github.com/mjiansun/kfb2svs)。原脚本读取输入与输出文件夹，遍历文件名并逐张调用 KFbioConverter，让用户可以整批转换切片，省去了反复输入命令的操作。

本项目沿用这一工作流程，用 C# 和 WPF 编写独立的桌面界面，增加拖放、双语队列、逐张状态、重名处理、重试及基础输出检查。图像转换仍由外部转换器完成。感谢 ChatGPT（OpenAI）在界面实现、测试设计与验证、中英文文档编写方面提供的帮助。

MIT 许可适用于这次新写的程序代码和原创文档。原批处理、原转换器及配套 DLL、微软运行库和切片数据均未打入公开源码和 GUI 下载包。请通过可信渠道取得有权使用的第三方组件，并遵守各自的使用条款。
