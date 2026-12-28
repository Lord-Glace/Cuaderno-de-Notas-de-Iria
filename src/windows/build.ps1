$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build | Out-Null
$c="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
. ./helloRefs.ps1
& $c /nologo /target:winexe /optimize+ /define:PROTECTED /r:System.Security.dll /r:System.Web.Extensions.dll /win32icon:Buho.ico "/out:build\Cuaderno de notas de Iria.exe" Iria152Priv.cs WindowsPassword.cs UpdateClient.cs Moucho.cs Sync150.cs @hello
if($LASTEXITCODE){throw "Error de compilación"}
