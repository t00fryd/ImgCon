$ErrorActionPreference = "Stop"
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"
$src = Join-Path $PSScriptRoot "Program.cs"
$out = Join-Path $PSScriptRoot "ImgCon.exe"
$icon = Join-Path $PSScriptRoot "app.ico"

$iconArg = @()
if (Test-Path $icon) {
    $iconArg = @("/win32icon:`"$icon`"")
}

& $csc /nologo /target:winexe /optimize+ /platform:anycpu `
    /out:$out `
    $iconArg `
    /reference:"$wpf\PresentationCore.dll" `
    /reference:"$wpf\WindowsBase.dll" `
    /reference:"System.Drawing.dll" `
    /reference:"System.Windows.Forms.dll" `
    /reference:"System.Xaml.dll" `
    /reference:"Microsoft.VisualBasic.dll" `
    $src

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Built: $out"
