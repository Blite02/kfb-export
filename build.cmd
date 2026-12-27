@echo off
setlocal
pushd "%~dp0"
set "NET=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%NET%\csc.exe" (
  echo Missing .NET Framework compiler.
  popd
  exit /b 1
)
if not exist bin\x86 mkdir bin\x86
set "args=/nologo /optimize+ /platform:anycpu /codepage:65001 /r:"%NET%\WPF\WindowsBase.dll" /r:"%NET%\WPF\PresentationCore.dll" /r:"%NET%\WPF\PresentationFramework.dll" /r:System.Xaml.dll /resource:src\Main.xaml,Main.xaml"
"%NET%\csc.exe" /nologo /r:System.Drawing.dll /out:bin\IconBuilder.exe tools\Icon.cs
if errorlevel 1 goto error
bin\IconBuilder.exe
if errorlevel 1 goto error
"%NET%\csc.exe" %args% /target:winexe /win32icon:bin\KFBExport.ico /out:bin\KFBExport.exe src\*.cs
if errorlevel 1 goto error
if /i "%~1"=="test" (
  "%NET%\csc.exe" %args% /target:exe /main:KfbExport.Tests /out:bin\Tests.exe src\*.cs tests\Tests.cs
  if errorlevel 1 goto error
  bin\Tests.exe
  if errorlevel 1 goto error
)
popd
exit /b 0
:error
popd
exit /b 1
