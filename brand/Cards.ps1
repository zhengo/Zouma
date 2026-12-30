$ErrorActionPreference='Stop'
$edge="${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe"
$folder=Join-Path (Split-Path -Parent $PSScriptRoot) ('tests\brand-'+[guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $folder|Out-Null
function Get-ZoumaSvg([string]$file){'data:image/svg+xml;base64,'+[Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $PSScriptRoot "$file.svg")))}
$flange=Get-ZoumaSvg 'flange'
$brand=Get-ZoumaSvg 'duorb-gold'
$horse=Get-ZoumaSvg 'zouma'
foreach($row in @('1500,470,banner','1280,640,cover','1080,1440,poster')){
 $w,$h,$name=$row.Split(',')
 $source="$folder\$name.html"
 $out="$folder\$name.png"
 @"
<!doctype html><html lang="zh-CN"><meta charset="utf-8"><style>
*{box-sizing:border-box}html{background:#102B3A}body{height:100vh;width:100vw;margin:0;overflow:hidden;background:radial-gradient(ellipse at 74% 60%,#174856 0%,#102b3a 38%,#081b28 100%);color:#fff;font:600 2.1vw 'Microsoft YaHei UI',sans-serif}
header{position:absolute;top:6vh;left:6vw;right:6vw;display:flex;justify-content:space-between;align-items:center}
header div{display:flex;align-items:center;gap:.8vw}header img{height:3.1vw}
header div+div{font-size:1.35vw;color:#CEB38A}header div+div img{height:2vw}
main{position:absolute;left:6vw;top:29vh}
i{font:600 1.14vw Arial;color:#FFB156;letter-spacing:.21vw}
h1{font-size:5.1vw;margin:2.4vh 0 2.2vh;line-height:1.18;letter-spacing:-.17vw}b{color:#22D5B5}
p{font-weight:400;font-size:1.6vw;color:#C2D7DF;margin:1vh 0}
figure{position:absolute;margin:0;right:4vw;top:10vh;width:47vw;height:88vh}figure img{width:100%;height:100%;object-fit:contain}
@media(min-aspect-ratio:5/2){figure{width:39vw;right:8vw}h1{font-size:4.5vw}main{top:30vh}}
@media(max-aspect-ratio:5/2){b{display:block}}
@media(orientation:portrait){body{font-size:4vw}header img{height:5vw}header div+div{font-size:2.45vw}header div+div img{height:3.3vw}main{top:16vh}i{font-size:2.6vw}h1{font-size:8vw}b{display:inline}p{font-size:3.4vw}figure{width:96vw;height:61vh;top:37vh;right:2vw}}
</style><header><div><img src="$horse">走马 ZOUMA</div><div><img src="$brand">合璧 duorb 出品</div></header>
<main><i>CATIA V5　/　SOLIDWORKS</i><h1>一推即合，<b>万件随行。</b></h1><p>智能零件库与快速装配工具</p></main><figure><img src="$flange"></figure></html>
"@ |Set-Content -Encoding utf8 -LiteralPath $source
 $url=([uri]$source).AbsoluteUri
 $job=Start-Process -FilePath $edge -WindowStyle Hidden -PassThru -ArgumentList @('--headless','--disable-gpu','--disable-background-networking','--disable-sync','--no-first-run','--no-default-browser-check','--force-device-scale-factor=1',('--user-data-dir="'+$folder+'\edge"'),"--window-size=$w,$h",('--screenshot="'+$out+'"'),$url)
 if(!$job.WaitForExit(30000) -or !(Test-Path $out)){throw "Card failed: $name"}
 Copy-Item -LiteralPath $out -Destination "$PSScriptRoot\$name.png" -Force
}
