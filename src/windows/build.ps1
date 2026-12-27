$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build | Out-Null
$c="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
foreach($edition in 'Std','Priv'){
 $extra=@()
 if($edition -eq 'Priv'){$extra=@('/define:PROTECTED','Moucho.cs')}
 & $c /nologo /target:winexe /optimize+ /r:System.Security.dll /r:System.Web.Extensions.dll /win32icon:Buho.ico "/out:build\Iria-$edition.exe" "Iria146$edition.cs" UpdateClient.cs @extra
 if($LASTEXITCODE){throw "Error de compilación ($edition)"}
}
