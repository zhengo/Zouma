param([switch]$Tests)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
New-Item -ItemType Directory -Force -Path app,tests | Out-Null
$fx = "${env:ProgramFiles(x86)}\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
$csc = Join-Path (Join-Path $env:ProgramFiles 'dotnet\sdk') ((dotnet --version).Trim() + '\Roslyn\bincore\csc.dll')
$refs = 'Microsoft.VisualBasic','mscorlib','System','System.Core','System.Xml','System.Xaml','System.Drawing','System.Windows.Forms','System.Web.Extensions','System.IO.Compression','Microsoft.CSharp','PresentationCore','PresentationFramework','WindowsBase','System.Net.Http','System.Security','System.Runtime.Serialization' | ForEach-Object { '/r:'+(Join-Path $fx ($_+'.dll')) }
$src = @((Get-ChildItem src\*.cs).FullName)
$resources = @(Get-ChildItem src\*.xaml,src\*.swp,src\*.bmp | ForEach-Object { '/resource:'+$_.FullName+','+$_.Name })
$resources+='/resource:src\Strings.tsv,Strings.tsv'
$dest=if($Tests){'tests\Suite.exe'}else{'app\Zouma.exe'}
$flag=if($Tests){'/define:CHECKS'}else{'/define:RELEASE'}
dotnet $csc $flag /deterministic+ /utf8output /win32icon:src\Zouma.ico /main:Boot /nologo /noconfig /nostdlib+ /langversion:latest /target:winexe /platform:anycpu /optimize+ "/out:$dest" @refs @resources @src
if($LASTEXITCODE){throw 'Build failed'}
Get-Item $dest | Select-Object Name,Length

