# Contributing to KFB Export

English and Simplified Chinese reports are welcome. 欢迎用中文或英文反馈。

## Report a problem

Check [the setup guide](docs/setup.md) and [existing issues](https://github.com/Blite02/kfb-export/issues) first. Describe the expected behavior, Windows version, application version and selected options. A short reproduction using invented names is ideal. If you are requesting a feature, describe which export step would become easier.

Keep clinical data out of public issues, pull requests and build logs. Do not upload slides, label images, patient or sample identifiers, private paths, raw CSV exports, executables, or third-party converter components. Redact window titles and directory names from screenshots.

## Test a change

1. Run `build.cmd test` in Windows. Use a clean working copy for the tests that run without the converter.
2. Keep English and Simplified Chinese labels in sync. Check both languages at the minimum window size.
3. Use synthetic fixtures for tests. Keep the default behavior of preserving source slides and existing output files.
4. Describe the change and the tests you ran. Distinguish interface tests from any separate local checks with the vendor converter.

The GitHub workflow builds the desktop application, runs synthetic tests and checks the GUI package. It has read-only repository access and does not publish releases.

## 中文提示

提交问题前请先核对 [安装说明](docs/setup.md)。请描述复现步骤、软件版本、Windows 版本和参数。不要上传真实切片、标签图、患者资料、编号、完整路径、原始 CSV 或第三方程序。截图也请检查窗口标题和目录名。

提交修改前请运行 `build.cmd test`，并检查中英文界面、文件冲突和原始文件保护。请在说明里区分模拟测试及另行完成的真实切片测试。
