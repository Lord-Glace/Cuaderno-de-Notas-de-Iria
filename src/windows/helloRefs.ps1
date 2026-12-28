$fw="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$meta="$env:windir\System32\WinMetadata"
$hello=@("Hello.cs","/r:$fw\System.Runtime.WindowsRuntime.dll","/r:$meta\Windows.Foundation.winmd","/r:$meta\Windows.Security.winmd")

$hello+="/r:$((Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll" | Select-Object -First 1).FullName)"
$hello+="/r:$((Get-ChildItem "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Threading.Tasks\*\System.Threading.Tasks.dll" | Select-Object -First 1).FullName)"
