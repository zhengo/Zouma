$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
foreach($doc in Get-ChildItem manual/*.md){
$html=(ConvertFrom-Markdown -LiteralPath $doc.FullName).Html -replace '\.md"', '.html"'
$css='body{max-width:880px;margin:auto;padding:30px 6%;font:16px/1.85 "Microsoft YaHei UI",sans-serif;color:#152f43}nav{background:#112c3a;padding:14px 18px;color:white;border-radius:8px}nav a{color:#5fe6cf;margin-right:14px;display:inline-block}img{max-width:100%;height:auto;box-shadow:0 6px 24px #16304321}a{color:#007865}h2{margin-top:44px;border-top:1px solid #cde1e3;padding-top:24px}td,th{border:1px solid #b9cdd9;padding:8px}table{border-collapse:collapse;display:block;overflow:auto}li{margin:12px 0}code{overflow-wrap:anywhere;background:#f0f5f7;padding:3px}h1{line-height:1.35} @media print{nav{display:none}img{max-height:440px}h2,h3{break-after:avoid}}'
$top='<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>走马 · '+$doc.BaseName+'</title><style>'+$css+'</style><nav>走马 ZOUMA　<a href="CATIA.html">CATIA V5</a><a href="SOLIDWORKS.html">SOLIDWORKS</a><a href="使用说明.html">使用说明</a><a href="CATIA参考.html">技术参考</a></nav>'
($top+$html+'</html>')|Set-Content ("manual/"+$doc.BaseName+".html") -Encoding utf8
}
