# KFB Export

[English](README.md) · [下载 Windows 版](https://github.com/Blite02/kfb-export/releases) · [安装说明](docs/setup.md) · [测试记录](docs/validation.md)

**共同创作者　[Blite02](https://github.com/Blite02) 和 [ttzccccc](https://github.com/ttzccccc)**

在 Windows 上将 KFB 全切片图像批量导出为 SVS。拖入一个文件夹，即可预览每张切片的保存路径、查看转换进度，并单独重试失败项。首次启动为英文，右上角可切换到简体中文，当前队列会保留。

**特别感谢原作者 [mjiansun](https://github.com/mjiansun)** 公开 [kfb2svs](https://github.com/mjiansun/kfb2svs)。原脚本只需指定输入和输出文件夹，就会逐张调用 KFbioConverter，省去了为每张切片手动输入命令的步骤。KFB Export 沿用这一工作流程，增加了双语图形界面、导出队列与结果检查。

![简体中文界面，显示三个示例文件、目标路径和导出选项](docs/zh.png)

## 第一次导出

1. 从 [Releases 下载页](https://github.com/Blite02/kfb-export/releases) 获取 **KFB-Export-GUI-1.0.0-Windows.zip** 并完整解压，界面程序已经编译好。
2. **转换器需另行准备。** 将有权使用的 `KFbioConverter.exe`、`ImageOperationLib.dll` 和 `turbojpeg.dll` 放到解压后的 `x86` 文件夹内。详见[运行库与文件位置](docs/setup.md)。
3. 双击 `KFBExport.exe`，点击右上角 **简体中文**。拖入文件或整个文件夹，也可选择 **添加文件** 或 **添加文件夹**。
4. 核对目标路径。默认在第一个源文件夹内新建 `SVS` 子文件夹。点击 **浏览** 可修改位置。
5. 点击 **开始导出**。完成后点击 **打开目录**，用 QuPath 等软件核对结果。请保留原始切片。

## 常用操作

| 想做什么 | 操作 |
| --- | --- |
| 处理多级目录 | 添加文件夹前勾选 **扫描子文件夹**。勾选 **保留子目录结构** 可保留相对路径。重复文件路径会自动忽略。 |
| 保护已有结果 | **跳过** 会保留已有文件，**自动改名** 会追加 `(2)` 等编号。两个文件同名不代表来自同一张切片。 |
| 调整金字塔层数 | 可选 2–9，默认请求 9 层。重做已有结果时请选择新目录或 **自动改名**。 |
| 中途停止 | 点击 **停止** 保留已完成的文件。**继续导出** 会从被中断的切片重新开始。关闭软件后可重新添加同一目录并选 **跳过**。 |
| 排查失败 | 双击任一行查看详情。**重试失败项** 仅重做失败的切片。修改参数或队列会重新规划任务。 |
| 保存记录 | **保存清单** 导出包含路径、大小、请求层数和结果的 CSV。分享前请移除可识别信息。 |

本程序在本机逐张处理切片。转换器退出后会检查返回值和 TIFF 基本结构，通过后再将临时文件移到正式文件名。该检查不能验证每个像素。详见[三张切片的比对记录](docs/validation.md)。

## 从源码构建

需 Windows、.NET Framework 4.8 和 WPF。在仓库根目录打开命令提示符，运行 `build.cmd test`，生成的程序位于 `bin\KFBExport.exe`。测试默认使用模拟输入。只编译时运行 `build.cmd`。编译后在 PowerShell 运行 `.\tools\Package.ps1`，即可在 `dist` 目录生成界面压缩包及 SHA-256 校验文件。

[贡献指南](CONTRIBUTING.md) · [反馈问题](https://github.com/Blite02/kfb-export/issues) · [引用本软件](CITATION.cff)

## 署名和许可

[Blite02](https://github.com/Blite02) 和 [ttzccccc](https://github.com/ttzccccc) 共同创作 KFB Export。感谢 ChatGPT（OpenAI）在界面实现、测试验证和双语文档编写方面提供的帮助。

新增程序代码和原创文档采用 [MIT 许可](LICENSE)。实际图像转换由外部 KFbio 转换器完成。公开包未包含原脚本、转换器、DLL 或运行库安装程序。详见[原作者贡献与第三方组件说明](THIRD_PARTY.md)。
