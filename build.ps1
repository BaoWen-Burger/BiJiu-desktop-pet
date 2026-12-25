[CmdletBinding()]
param(
    [switch]$Test,
    [string]$ISCC,
    [string]$ChineseFile
)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
    if (!(Test-Path -LiteralPath $compiler)) { throw '需要 Windows .NET Framework 4.x 编译器。' }
    New-Item -ItemType Directory -Force -Path dist | Out-Null
    $common = @('/nologo', '/codepage:65001', '/platform:anycpu', '/optimize+',
        '/win32manifest:src\Bijiu.manifest', '/reference:System.Windows.Forms.dll',
        '/reference:System.Drawing.dll')
    & $compiler @common /target:winexe /win32icon:src\Bijiu.ico /resource:src\elephant.png,elephant.png /out:dist\鼻啾桌宠.exe src\Bijiu.cs
    if ($LASTEXITCODE -ne 0) { throw '主程序编译失败。' }

    if ($Test) {
        & $compiler @common /out:dist\Test.exe tests\Test.cs
        if ($LASTEXITCODE -ne 0) { throw '测试程序编译失败。' }
        Push-Location dist
        try {
            & .\Test.exe
            if ($LASTEXITCODE -ne 0) { throw '桌宠测试失败。' }
        } finally { Pop-Location }
    }

    Compress-Archive -LiteralPath 'dist\鼻啾桌宠.exe','使用说明.txt' -DestinationPath 'dist\鼻啾桌宠-免安装版.zip' -Force
    if ($ISCC) {
        if (!$ChineseFile) { $ChineseFile = Join-Path (Split-Path $ISCC) 'Languages\ChineseSimplified.isl' }
        $language = (Resolve-Path -LiteralPath $ChineseFile).Path
        & $ISCC /Q "/DChineseFile=$language" 'installer\setup.iss'
        if ($LASTEXITCODE -ne 0) { throw '安装程序编译失败。' }
    }
} finally { Pop-Location }
