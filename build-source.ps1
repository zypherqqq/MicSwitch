$net="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
Set-Location $PSScriptRoot
& "$net\csc.exe" /nologo /target:winexe /optimize+ /win32icon:mic.ico /out:MicSwitch.exe /r:"$net\WPF\WindowsBase.dll" /r:"$net\WPF\PresentationCore.dll" /r:System.Web.Extensions.dll MicSwitch.cs RawShift.cs Updates.cs Admin.cs /r:Microsoft.CSharp.dll




