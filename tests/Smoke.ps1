$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
Add-Type -AssemblyName PresentationFramework
$asm=[Reflection.Assembly]::LoadFrom((Resolve-Path '../app/Zouma.exe').Path)
if($asm.GetType('ModelDouble') -or $asm.GetType('Desk+ModelDouble')){throw 'unexpected checks in release'}
$root=Join-Path $PSScriptRoot ("Smoke"+[guid]::NewGuid().ToString("N"))
$db=[Activator]::CreateInstance($asm.GetType("Store"),[object[]]@([string]$root))
$method=$asm.GetType("Boot").GetMethod("StartPanel",[Reflection.BindingFlags]'Static,NonPublic')
foreach($mode in 'default','/panel','/swpanel'){
 $inputArgs=New-Object 'object[]' 2
 $inputArgs[0]=$db.PSObject.BaseObject
 $inputArgs[1]=[string[]]@($mode)
 if($mode -eq 'default'){$inputArgs[1]=[string[]]@()}
 $quick=$method.Invoke($null,$inputArgs)
 $win=$quick.window
 if(!$win.Title.EndsWith(" "+$asm.GetName().Version.ToString(3)) -or $win.FindName("AssemblyStorage").Visibility -ne "Collapsed"){throw "release title / initial storage"}
 "Release title: "+$win.Title
 $combo=$win.FindName("Platform")
 if($combo.SelectedIndex -ne [int]($mode -eq '/swpanel') -or $win.IsVisible -or $null -eq $win.FindName('Library')){throw $mode}
 $win.FindName('Search').Text='M8x35'
 $win.FindName('CoordTab').RaiseEvent((New-Object Windows.RoutedEventArgs([Windows.Controls.Button]::ClickEvent)))
 if($win.FindName('Len').Text -ne '35' -or !$win.FindName('Apply').IsEnabled){throw 'release controls'}
 "$mode " + $win.FindName('FileName').Text +" OK"
 $win.Close()
}
$desk=[Activator]::CreateInstance($asm.GetType("Desk"),[object[]]@($db.PSObject.BaseObject,$false))
if($desk.w.FindName('Insert') -or !$desk.w.FindName('Return') -or !$desk.w.FindName('Save')){throw 'management'}
$desk.w.Close()
'Release management controls OK'

