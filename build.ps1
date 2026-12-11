$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'O compilador do .NET Framework 4.x de 64 bits nao foi encontrado.'
}

$sources = @('Program.cs', 'FixMicWindow.cs', 'MicrophoneLock.cs', 'StartupTask.cs') |
    ForEach-Object { Join-Path $PSScriptRoot $_ }

& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /warnaserror+ /codepage:65001 `
    /reference:System.Drawing.dll,System.Windows.Forms.dll,Microsoft.CSharp.dll `
    "/win32manifest:$PSScriptRoot\app.manifest" "/win32icon:$PSScriptRoot\FixMic.ico" `
    "/out:$PSScriptRoot\Fix Mic.exe" $sources
if ($LASTEXITCODE -ne 0) {
    throw "Falha na compilacao (codigo $LASTEXITCODE)."
}
