$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$root=Join-Path $pwd ('Lang'+(Get-Date -Format 'HHmmssfff'))
New-Item -ItemType Directory -Path $root|Out-Null
$root|Set-Content last-language-test.txt
$env:ZTEST_ROOT=$root
[IO.File]::WriteAllText("$root\update-opt-in.txt","0")
[IO.File]::WriteAllText("$root\platform.txt","SW")
[IO.File]::WriteAllText("$root\assembly.txt","fixed")
function Test-ZoumaUi([string]$name,[string]$display,[string]$expected,[int]$pick,[string]$mode){
 $env:ZTEST_CASE=$name;$env:ZTEST_UI=$display;$env:ZTEST_EXPECT=$expected;$env:ZTEST_PICK="$pick"
 $a=@{FilePath=(Resolve-Path ./Suite.exe).Path;WindowStyle="Hidden";PassThru=$true}
 if($mode){$a.ArgumentList=$mode}
 $p=Start-Process @a
 if(!$p.WaitForExit(35000)){throw "timeout $name $($p.Id)"}
 Get-Content "$root\run.log" -Tail 2
 if($p.ExitCode -or (Get-Content "$root\run.log" -Tail 1) -ne "$name PASS"){throw "failed $name"}
}
$catalog=Join-Path $root 'catalog.json'
[IO.File]::WriteAllText($catalog,'[{"code":"TEST20","name":"旧库测试 20","standard":"REF","source":"test","layers":[{"label":"主体","shape":"round","width":20,"height":20}]}]')
$oldHash=(Get-FileHash $catalog).Hash
$expect=if((Get-UICulture).TwoLetterISOLanguageName -eq 'zh'){'zh-Hans'}else{'en'}
Test-ZoumaUi Native '' $expect -1 ''
Test-ZoumaUi Chinese zh-CN zh-Hans 2 '/panel'
Test-ZoumaUi OverrideEnglish zh-CN en 0 ''
Test-ZoumaUi FollowChinese zh-HK zh-Hans -1 ''
Test-ZoumaUi English en-GB en 1 '/swpanel'
Test-ZoumaUi OverrideChinese en-US zh-Hans 0 ''
Test-ZoumaUi Japanese ja-JP en -1 ''
[IO.File]::WriteAllText("$root\language.txt","invalid")
Test-ZoumaUi Invalid fr-FR en -1 ''
if([IO.File]::ReadAllText("$root\platform.txt") -ne "SW" -or [IO.File]::ReadAllText("$root\assembly.txt") -ne "fixed" -or [IO.File]::ReadAllText("$root\update-opt-in.txt") -ne "0"){throw "profile changed"}
if($oldHash -ne (Get-FileHash $catalog).Hash){throw 'library changed'}
"Existing preferences and catalog SHA-256 preserved"
Get-Content "$root\run.log"|Select-String 'width review'|Select-Object -First 15
