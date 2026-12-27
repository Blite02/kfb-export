# KFB Export

[简体中文](README.zh-CN.md) · [Download for Windows](https://github.com/Blite02/kfb-export/releases) · [Setup](docs/setup.md) · [Validation](docs/validation.md)

**Co-created by [Blite02](https://github.com/Blite02) and [ttzccccc](https://github.com/ttzccccc)**

Batch export KFB whole-slide images to SVS on Windows. Drop a folder, preview the proposed output paths and track each slide through the queue. The interface opens in English and can switch to Simplified Chinese without clearing the queue.

**Our thanks to [mjiansun](https://github.com/mjiansun)** for sharing [kfb2svs](https://github.com/mjiansun/kfb2svs). Its batch script automated the task of calling KFbioConverter once per slide in a folder. This desktop application builds on that workflow.

![English interface with three example slides, proposed output paths and export settings](docs/en.png)

## First export

1. On the [Releases page](https://github.com/Blite02/kfb-export/releases), download **KFB-Export-GUI-1.0.0-Windows.zip** and extract the whole folder. The GUI is already compiled.
2. **Supply the converter separately.** Copy your authorized `KFbioConverter.exe`, `ImageOperationLib.dll` and `turbojpeg.dll` into the included `x86` folder. Check [required runtimes and folder layout](docs/setup.md).
3. Double-click `KFBExport.exe` and drop files or folders into the window. **Add files** and **Add folder** work too.
4. Check the output paths. By default, a new `SVS` subfolder is used under the first source folder. Choose **Browse** to change it.
5. Select **Start export**. Choose **Open folder** to review the results in a slide viewer such as QuPath. Keep your source slides.

## Common tasks

| Goal | Control |
| --- | --- |
| Process a directory tree | Enable **Include subfolders** before adding a folder. Select **Keep subfolders** to preserve the relative paths. Repeated paths are ignored. |
| Protect existing files | **Skip** keeps existing files. **Rename** adds numbers such as `(2)`. A matching filename does not prove that two slides are the same. |
| Change the pyramid request | Choose 2–9 levels. The default is 9. Choose a fresh folder or **Rename** if a previous output exists. |
| Stop and continue | **Stop** keeps completed slides. **Resume batch** starts the interrupted slide again. After closing the app, re-add the same folder and use **Skip**. |
| Check failures | Double-click a row for details. **Retry failed** processes failed entries with the same settings. Changing settings or editing the queue creates a new plan. |
| Save the queue | **Save CSV** records paths, sizes, requested levels and results. Remove identifying information before sharing any report. |

The interface processes slides locally one at a time. A temporary output is moved into place after checking the exit code and basic TIFF structure. This does not validate every pixel. See [what we checked on three slides](docs/validation.md).

## Build from source

Windows with .NET Framework 4.8 and WPF is required. From the repository root in Command Prompt, run `build.cmd test`. The application is written to `bin\KFBExport.exe`. Tests use synthetic inputs by default. To build the GUI without tests, run `build.cmd`. To prepare a GUI release after building, run `.\tools\Package.ps1` in PowerShell. It writes the ZIP and SHA-256 checksum to `dist`.

[Contributing](CONTRIBUTING.md) · [Report an issue](https://github.com/Blite02/kfb-export/issues) · [How to cite](CITATION.cff)

## Credit and license

[Blite02](https://github.com/Blite02) and [ttzccccc](https://github.com/ttzccccc) co-created KFB Export. ChatGPT (OpenAI) assisted with interface implementation, testing and bilingual documentation.

The [MIT license](LICENSE) covers the new application code and original documentation. Image conversion is performed by the external KFbio converter. The original batch script, converter, DLLs and runtime installers are excluded from the public packages. See [original author and third-party credits](THIRD_PARTY.md).
