param([Parameter(Mandatory)][string]$BaseZip,[string[]]$Cases=@('success','banner','corrupt','rollback','unsafe','ambiguous','locked','wrongversion','macro','nodigest','redirect'))
$ErrorActionPreference='Stop'
$BaseZip=(Resolve-Path $BaseZip).Path
Set-Location $PSScriptRoot
$work=Join-Path $PSScriptRoot ('Upgrade'+(Get-Date -Format 'HHmmssfff'))
New-Item -ItemType Directory $work|Out-Null
$work|Set-Content ./last-upgrade-test.txt
function Assert-Trial($condition,[string]$reason){if(!$condition){throw $reason}}
function Run-TrialProgram($exe,$launchArgs){
 $run=@{FilePath=$exe;PassThru=$true;WindowStyle='Hidden';WorkingDirectory=(Split-Path $exe)}
 if($launchArgs){$run.ArgumentList=$launchArgs}
 $process=Start-Process @run
 if(!$process.WaitForExit(65000)){throw "Trial timeout $($process.Id)"}
 Assert-Trial ($process.ExitCode -eq 0) "exit $($process.ExitCode)"
}
foreach($build in '0.12.0','0.12.1'){
 & ../build.ps1 -TrialVersion $build -TrialFolder $work
 Set-Location $PSScriptRoot
}
function Hash-Trial($file){(Get-FileHash -LiteralPath $file).Hash}
$shell=New-Object -ComObject WScript.Shell
foreach($case in $Cases){
 $homeCase=Join-Path $work $case
 $env:ZOUMA_TRIAL=$homeCase
 $app=Join-Path $homeCase '走马 现用/Zouma0120'
 $profileCase=Join-Path $homeCase 'Library'
 $target=Join-Path $homeCase '模拟发布/Zouma0121'
 $zip=Join-Path $homeCase 'package.zip'
 Expand-Archive -LiteralPath $BaseZip -DestinationPath (Split-Path $app)
 New-Item -Type Directory -Path $profileCase,(Split-Path $target)|Out-Null
 Copy-Item -LiteralPath $app -Destination $target -Recurse
 $exe=Join-Path $app 'Zouma.exe'
 Copy-Item "$work/0.12.0/Zouma.exe" $exe -Force
 Copy-Item "$work/0.12.1/Zouma.exe" "$target/Zouma.exe" -Force
 $case|Set-Content "$homeCase/mode.txt"
 if($case -ne 'banner'){[IO.File]::WriteAllText("$profileCase/update-opt-in.txt",'0')}
 $language=if($case -eq 'banner'){'en'}else{'zh-Hans'}
 [IO.File]::WriteAllText("$profileCase/language.txt",$language)
 [IO.File]::WriteAllText("$profileCase/assembly.txt",'fixed')
 New-Item -Type Directory -Path "$app/标准件库" |Out-Null
 [IO.File]::WriteAllText("$app/标准件库/sample.CATPart",'isolated dummy')
 $sw="$app/CAD/SOLIDWORKS/Zouma.swp"
 $catDir="$profileCase\CAD\CATIA\Stable"
 New-Item -ItemType Directory $catDir|Out-Null
 Run-TrialProgram $exe ('--install-macro "'+$catDir+'"')
 $cat="$catDir/Zouma.CATScript"
 if($case -eq 'macro'){[IO.File]::WriteAllText($sw,'User customization')}
 if($case -eq 'wrongversion'){Copy-Item $exe "$target/Zouma.exe" -Force}
 $catHash=Hash-Trial $cat;$swHash=Hash-Trial $sw
 $lnk=Join-Path $homeCase '走马 ZOUMA.lnk'
 $link=$shell.CreateShortcut($lnk);$link.TargetPath=$exe;$link.WorkingDirectory=$app;$link.Save()
 if($case -eq 'banner'){
  $stale=Join-Path $homeCase 'Old/Zouma.exe'
  New-Item -Type Directory (Split-Path $stale)|Out-Null
  Copy-Item $exe $stale
  $link.TargetPath=$stale;$link.Save()
  [IO.File]::WriteAllLines("$profileCase/macro-stable.txt",@($catDir,$stale,'0.12.0'),[Text.Encoding]::Unicode)
 }
 $before=Hash-Trial $exe
 $beforeDoc=Hash-Trial "$app/版本说明.md"
 [IO.File]::WriteAllText("$target/版本说明.md",'SIMULATED 0.12.1')
 if($case -eq 'unsafe'){New-Item -Type Directory "$target/标准件库"|Out-Null;'blocked'|Set-Content "$target/标准件库/sample.CATPart"}
 Compress-Archive -LiteralPath $target -DestinationPath $zip
 $asset=@{name='Zouma-Windows-0.12.1.zip';digest=('sha256:'+(Hash-Trial $zip).ToLowerInvariant());size=(Get-Item $zip).Length;state='uploaded';browser_download_url='https://github.com/zhengo/Zouma/releases/download/windows/v0.12.1/Zouma-Windows-0.12.1.zip'}
 if($case -eq 'nodigest'){$asset.digest=$null}
 $items=@($asset);if($case -eq 'ambiguous'){$items+=$asset}
 $data=@(@{tag_name='windows/v0.12.9';draft=$false;prerelease=$true},@{tag_name='mac/v0.12.8';draft=$false;prerelease=$false},@{tag_name='windows/v0.12.1';draft=$false;prerelease=$false;assets=$items},@{tag_name='v0.12.0';draft=$false;prerelease=$false})
 ConvertTo-Json -InputObject $data -Depth 5 |Set-Content "$homeCase/release.json" -Encoding utf8
 if($case -eq 'locked'){$lock=[IO.File]::Open("$app/版本说明.md",'Open','Read','Read')}
 try{
  Run-TrialProgram $exe ''
  $ok=$case -in 'success','banner'
  $revert=$case -in 'rollback','locked'
  if($ok -or $revert){
   $kind=if($ok){'--zouma-restart'}else{'--zouma-restored'}
   for($j=0;$j -lt 260;$j++){
    Start-Sleep -Milliseconds 150
    if([IO.File]::ReadAllText("$homeCase/trial.log").Contains("END $kind")){break}
   }
   $result=(Get-ChildItem "$app/.ZoumaUpdates" -Recurse -Filter result.txt|Get-Content)-join ','
   Assert-Trial ($result -match $(if($ok){'UpdateDone'}else{'UpdateRestored'})) "result $case $result"
   $backup=(Get-ChildItem "$app/.ZoumaUpdates" -Directory|Select-Object -First 1).FullName
   Assert-Trial ((Hash-Trial "$backup/previous/Zouma.exe") -eq $before) 'missing backup'
   Assert-Trial ($j -lt 260) "restart timeout $case"
   Start-Sleep -Milliseconds 550
  }else{
   $log=Get-Content "$homeCase/trial.log" -Raw
   if($case -in 'ambiguous','nodigest'){Assert-Trial ($log.Contains('OFFER') -and !$log.Contains('GET github.com')) 'unsafe offer'}
   else{Assert-Trial $log.Contains('BLOCKED') 'expected rejection'}
  }
 }finally{if($case -eq 'locked'){$lock.Dispose()}}
 $expected=if($ok){'0.12.1'}else{'0.12.0'}
 Assert-Trial ((Hash-Trial $exe) -eq (Hash-Trial "$work/$expected/Zouma.exe")) 'wrong binary'
 Assert-Trial (((Hash-Trial "$app/版本说明.md") -eq $beforeDoc) -eq (!$ok)) 'doc rollback'
 Assert-Trial ((Hash-Trial $cat) -eq $catHash -and (Hash-Trial $sw) -eq $swHash) 'macro changed'
 Assert-Trial ([IO.File]::ReadAllText("$app/标准件库/sample.CATPart") -eq 'isolated dummy' -and [IO.File]::ReadAllText("$profileCase/assembly.txt") -eq 'fixed') 'user data changed'
 $receipt=-join ([regex]::Matches([IO.File]::ReadAllText($cat),'ChrW\((\d+)\)')|ForEach-Object {[char][int]$_.Groups[1].Value})
 $route=[IO.File]::ReadAllLines($receipt)
 $swExe=Join-Path (Split-Path (Split-Path (Split-Path $sw))) 'Zouma.exe'
 Assert-Trial ($route[1] -eq $exe -and $route[2] -eq $expected -and $swExe -eq $exe -and $shell.CreateShortcut($lnk).TargetPath -eq $exe) 'entry points'
 if($ok -or $revert){
  Run-TrialProgram $route[1] '/panel'
  Run-TrialProgram $swExe '/swpanel 98765'
  $log=Get-Content "$homeCase/trial.log" -Raw
  Assert-Trial ($log.Contains("START $expected /panel platform=0") -and $log.Contains("START $expected /swpanel 98765 platform=1")) 'CAD arguments'
 }
 "$case PASS $expected desktop / CATScript / SWP / data" |Tee-Object -FilePath "$work/results.txt" -Append
}
"Evidence $work"
