$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$bundle='release/Zouma011BilingualFix7'
$zip='release/Zouma011BilingualFix7.zip'
$source='archive/Zouma011BilingualFix7Source.zip'
foreach($f in @($bundle,$zip,$source)){if(Test-Path -LiteralPath $f){throw "Existing release: $f"}}
& ./build.ps1
& ./manuals.ps1
New-Item -ItemType Directory -Path 'archive',"$bundle/CAD/SOLIDWORKS","$bundle/manual","$bundle/docs" -Force|Out-Null
New-Item -ItemType Directory -Path "$bundle/CAD/CATIA" -Force|Out-Null
Copy-Item -Recurse brand/icons "$bundle/CAD/CATIA"
Copy-Item app/Zouma.exe,LICENSE,版本说明.md,manual/快速上手.txt $bundle
Copy-Item src/Zouma011.swp,src/Zouma011.bmp "$bundle/CAD/SOLIDWORKS"
$guide=@('CATIA','SOLIDWORKS','使用说明','CATIA参考','Language')
foreach($n in $guide){Copy-Item "manual/$n.html" "$bundle/manual"}
$images=@('group','combined','combinedGrid','swcombined','flip','warning','color','catpart','entry','quick','solidworks','xyz','swxyz','array','grid','desk','updates','holes','swap','bom','language-en','language-zh','batch-en')
foreach($n in $images){Copy-Item "docs/$n.png" "$bundle/docs"}
Copy-Item docs/index.html "$bundle/docs"
Compress-Archive -LiteralPath $bundle -DestinationPath $zip
$root=$PSScriptRoot
$inputs=@('README.md','版本说明.md','LICENSE','build.ps1','manuals.ps1','pack.ps1','.gitignore','.gitattributes','manual/快速上手.txt','docs/index.html','brand/README.md','brand/build.py','brand/flange.py','brand/CatiaIcons.cs','brand/icons/small/I_Zouma.bmp','brand/icons/normal/I_Zouma.bmp','brand/icons/large/I_Zouma.bmp','tests/Language.ps1','tests/Smoke.ps1')
$inputs+=$guide|ForEach-Object {"manual/$_.md"}
$inputs+=$images|ForEach-Object {"docs/$_.png"}
$inputs+=Get-ChildItem src/*.cs,src/*.tsv,src/*.xaml,src/Zouma.ico,src/Zouma011.swb,src/Zouma011.swp,src/Zouma011.bmp,brand/*.png,brand/*.svg -File|ForEach-Object {[IO.Path]::GetRelativePath($root,$_.FullName).Replace('\','/')}
$arc=[IO.Compression.ZipFile]::Open((Join-Path $root $source),[IO.Compression.ZipArchiveMode]::Create)
try{foreach($f in ($inputs|Sort-Object -Unique)){[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($arc,(Resolve-Path -LiteralPath $f).Path,$f)|Out-Null}}finally{$arc.Dispose()}
foreach($file in $zip,$source){
  $sum=(Get-FileHash -LiteralPath $file).Hash.ToLowerInvariant()
  "$sum  $([IO.Path]::GetFileName($file))"|Set-Content "$file.sha256" -Encoding ascii
  Get-Content "$file.sha256"
}
