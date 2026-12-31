param([switch]$Tests,[ValidateSet('0.12.0','0.12.1')][string]$TrialVersion,[string]$TrialFolder)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force -Path app,tests | Out-Null
$fx = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$csc = Join-Path (Join-Path $env:ProgramFiles 'dotnet\sdk') ((dotnet --version).Trim() + '\Roslyn\bincore\csc.dll')
$refs = 'Microsoft.VisualBasic','mscorlib','System','System.Core','System.Xml','System.Xaml','System.Drawing','System.Windows.Forms','System.Web.Extensions','System.IO.Compression','Microsoft.CSharp','PresentationCore','PresentationFramework','WindowsBase','System.Net.Http','System.Security','System.Runtime.Serialization' | ForEach-Object { '/r:'+(Join-Path $fx ($_+'.dll')) }
$src = @((Get-ChildItem src\*.cs).FullName)
$resources = @(Get-ChildItem src\*.xaml,src\*.swp,src\*.bmp | ForEach-Object { '/resource:'+$_.FullName+','+$_.Name })
$resources+='/resource:src\Strings.tsv,Strings.tsv'
foreach($size in 'normal','small','large'){$resources+="/resource:brand\icons\$size\I_Zouma.bmp,Zouma.$size.bmp"}
$dest=if($Tests){'tests\Suite.exe'}else{'app\Zouma.exe'}
$flag=if($Tests){'/define:CHECKS'}else{'/define:RELEASE'}
if($TrialVersion){
 $trialRoot=[IO.Path]::GetFullPath($TrialFolder)
 if(!$trialRoot.StartsWith((Join-Path $PSScriptRoot 'tests\Upgrade'),[StringComparison]::OrdinalIgnoreCase)){throw 'isolated test folder only'}
 $dir=Join-Path $trialRoot $TrialVersion
 New-Item -Type Directory $dir|Out-Null
 (Get-Content src/Boot.cs -Raw).Replace('0.12.0',$TrialVersion)|Set-Content "$dir/Boot.cs" -Encoding utf8
 $src=@($src|Where-Object {$_ -notlike '*\Boot.cs'})+@("$dir/Boot.cs")
 $dest="$dir/Zouma.exe"; $flag='/define:UPDATE_TRIAL'
}
dotnet $csc $flag /deterministic+ /utf8output /win32icon:src\Zouma.ico /main:Boot /nologo /noconfig /nostdlib+ /langversion:latest /target:winexe /platform:anycpu /optimize+ "/out:$dest" @refs @resources @src
if($LASTEXITCODE){throw 'Build failed'}
Get-Item $dest | Select-Object Name,Length

