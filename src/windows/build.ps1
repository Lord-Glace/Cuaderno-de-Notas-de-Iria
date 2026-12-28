$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force build | Out-Null
$c="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
foreach($edition in 'Std','Priv'){
 $source="Iria146Std.cs"; $extra=@()
 if($edition -eq 'Priv'){$source="Iria147Priv.cs"; $extra=@("/define:PROTECTED","Moucho.cs","Sync147.cs")}
 & $c /nologo /target:winexe /optimize+ /r:System.Security.dll /r:System.Web.Extensions.dll /win32icon:Buho.ico "/out:build\Iria-$edition.exe" $source UpdateClient.cs @extra
 if($LASTEXITCODE){throw "Error de compilación ($edition)"}
}

