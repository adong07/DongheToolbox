param([switch]$Preview,[switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$nu="$PSScriptRoot\deps\webview2"
if (!$Test -and !(Test-Path "$nu\lib\net462\Microsoft.Web.WebView2.Core.dll")) {
  New-Item -ItemType Directory -Path "$PSScriptRoot\deps" -Force | Out-Null
  $package="$PSScriptRoot\deps\webview2.zip"
  Invoke-WebRequest 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.4402.50/microsoft.web.webview2.1.0.4402.50.nupkg' -OutFile $package
  if ((Get-FileHash $package).Hash -ne 'CE932A5FC2E49A050839434EEC3D31F8FF0B7CB8E2FFCC79CB541B256F4B1F2B') {throw 'SDK hash mismatch'}
  Expand-Archive -LiteralPath $package -DestinationPath $nu -Force
}
if (!(Test-Path ui/donghe.ico)) { & "$PSScriptRoot\icon.ps1" }
$name='donghe17'
if($Preview){$name+='Preview'}
if($Test){$name='Tests'}
$d="$PSScriptRoot\dist\$name"
New-Item -ItemType Directory -Force -Path $d | Out-Null
$shared=@('/nologo','/codepage:65001','/platform:x64','/optimize+','/r:System.Net.Http.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll','/r:System.Web.Extensions.dll','/resource:ui\links.json,links.json','/resource:ui\catalog.json,catalog.json','src\Android.cs','src\Flashing.cs','src\Network.cs','src\Workbench.cs','src\Domestic.cs','src\Firmware.cs','/resource:ui\oneplus.json,oneplus.json','/resource:ui\firmware.json,firmware.json')
$shared+=@('/r:System.Management.dll','/r:System.Xml.dll','src\Rescue.cs','src\Factory.cs','/resource:ui\fastboot.json,fastboot.json','src\ConsoleDesk.cs','src\ToolHub.cs','src\DeepExtract.cs','/resource:ui\bundles.json,bundles.json')
if($Test){
  & $compiler "/out:$d\tests.exe" @shared 'tests\Tests.cs' 'tests\RescueTests.cs' 'tests\DeskTests.cs'
  if($LASTEXITCODE){throw 'test compile failed'}
  & "$d\tests.exe"
  if($LASTEXITCODE){throw 'tests failed'}
  return
}
foreach ($lib in 'Core','WinForms'){
  $dll="Microsoft.Web.WebView2.$lib.dll"
  Copy-Item -LiteralPath "$nu\lib\net462\$dll" -Destination $d -Force
  $shared+="/r:$d\$dll"
}
Copy-Item -LiteralPath "$nu\runtimes\win-x64\native\WebView2Loader.dll","$nu\LICENSE.txt","$nu\NOTICE.txt" -Destination $d -Force
$shared+=@('/win32icon:ui\donghe.ico','/resource:ui\avatarIcon.png,avatar.png','/resource:ui\rescue.js,rescue.js','src\Main.cs')
foreach($file in 'index.html','app.js','style.css','workshop.png','three.min.js','helper.js','domestic.js','deep.js','desk.js'){$shared+="/resource:ui\$file,$file"}
Copy-Item -LiteralPath ui/THREE-LICENSE.txt -Destination $d -Force
if ($Preview){$shared+=@('/define:PREVIEW','tests\Preview.cs')}
$exe="$d\donghe.exe"
& $compiler /target:winexe "/out:$exe" @shared
if($LASTEXITCODE){throw 'compile failed'}
if(Test-Path -LiteralPath README.md){Copy-Item -LiteralPath README.md -Destination "$d\使用说明.txt" -Force}
Copy-Item -LiteralPath ui/catalog.json,ui/oneplus.json -Destination $d -Force
if(!$Preview){
  # Bundle verified platform-tools so shared package works offline out of the box
  $ptZip="$PSScriptRoot\deps\platform-tools.zip"
  if((Test-Path -LiteralPath $ptZip) -and ((Get-FileHash $ptZip -Algorithm SHA256).Hash.ToLower() -eq '89d108360a3bf2924d3bea837239edaccc22fd6ff5befd3787c4348a9fe4f09d')){
    $ptDst="$d\platform-tools"
    if(Test-Path -LiteralPath $ptDst){Remove-Item -LiteralPath $ptDst -Recurse -Force}
    New-Item -ItemType Directory -Force -Path $ptDst | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip=[IO.Compression.ZipFile]::OpenRead($ptZip)
    try{
      foreach($f in 'adb.exe','fastboot.exe','AdbWinApi.dll','AdbWinUsbApi.dll','NOTICE.txt','source.properties'){
        $entry=$zip.GetEntry("platform-tools/$f")
        if($entry){[IO.Compression.ZipFileExtensions]::ExtractToFile($entry,"$ptDst\$f",$true)}
      }
    }finally{$zip.Dispose()}
  }
  # Bundle verified payload-dumper-go, edl-ng, and antumbra so all offline extraction works out of the box
  $toolsDst="$d\tools"
  New-Item -ItemType Directory -Force -Path $toolsDst | Out-Null
  $pdgTar="$PSScriptRoot\deps\payload-dumper-go_2.1.0_windows_amd64.tar.gz"
  if((Test-Path -LiteralPath $pdgTar) -and ((Get-FileHash $pdgTar -Algorithm SHA256).Hash.ToLower() -eq '45483c54bdd9219b8dcdb757256e7ce7a2bf9552d0e43f32e03389a1f0c55b15')){
    & tar -xzf $pdgTar -C $toolsDst payload-dumper-go.exe LICENSE
    if(Test-Path -LiteralPath "$toolsDst\LICENSE"){Move-Item -LiteralPath "$toolsDst\LICENSE" -Destination "$toolsDst\PAYLOAD-DUMPER-LICENSE.txt" -Force}
  }
  $edlZip="$PSScriptRoot\deps\edl-ng-windows-x64.zip"
  if((Test-Path -LiteralPath $edlZip) -and ((Get-FileHash $edlZip -Algorithm SHA256).Hash.ToLower() -eq '8b935fa5525b9faaccba2640a7721053c2dfd39b02211bd7c938ccd635eeb413')){
    $edlDst="$toolsDst\edl-ng"
    New-Item -ItemType Directory -Force -Path $edlDst | Out-Null
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $ez=[IO.Compression.ZipFile]::OpenRead($edlZip)
    try{
      foreach($f in 'edl-ng.exe','libusb-1.0.dll','LICENSE'){
        $entry=$ez.GetEntry($f)
        if($entry){[IO.Compression.ZipFileExtensions]::ExtractToFile($entry,"$edlDst\$f",$true)}
      }
    }finally{$ez.Dispose()}
  }
  $antExe="$PSScriptRoot\deps\antumbra.exe"
  if((Test-Path -LiteralPath $antExe) -and ((Get-FileHash $antExe -Algorithm SHA256).Hash.ToLower() -eq 'adc18d2a21a74a29946361da4896e414f5a6d1a2e0fe41e9c862962a666a13b2')){
    Copy-Item -LiteralPath $antExe -Destination "$toolsDst\antumbra.exe" -Force
  }
  # Bundle Qualcomm & MTK device/chip resource packs if present
  $resSrc="$PSScriptRoot\deps\resources"
  if(Test-Path -LiteralPath $resSrc){
    $resDst="$d\resources"
    New-Item -ItemType Directory -Force -Path $resDst | Out-Null
    foreach($rz in 'qc_edl.zip','mtk_edl.zip'){
      if(Test-Path -LiteralPath "$resSrc\$rz"){Copy-Item -LiteralPath "$resSrc\$rz" -Destination "$resDst\$rz" -Force}
    }
  }
  # Create portable standalone colorful CMD launcher right next to donghe.exe
  $cmdLines=@(
    '@echo off',
    'chcp 65001 >nul',
    'title donghe ADB / Fastboot CMD',
    'color 07',
    'if exist "%~dp0platform-tools\adb.exe" set "PATH=%~dp0platform-tools;%PATH%"',
    'if exist "%LOCALAPPDATA%\DongheToolbox\platform-tools\adb.exe" set "PATH=%LOCALAPPDATA%\DongheToolbox\platform-tools;%PATH%"',
    'if exist "%~dp0tools\payload-dumper-go.exe" set "PATH=%~dp0tools;%PATH%"',
    'if exist "%~dp0tools\edl-ng\edl-ng.exe" set "PATH=%~dp0tools\edl-ng;%PATH%"',
    'for /f %%A in (''echo prompt $E^| cmd'') do set "E=%%A"',
    'cls',
    'echo %E%[92mADB        %E%[97madb devices                     %E%[0m列出设备',
    'echo            %E%[97madb reboot recovery             %E%[0m重启到recovery模式',
    'echo            %E%[97madb reboot bootloader           %E%[0m重启到fastboot模式',
    'echo %E%[97m=%E%[93m---------------------------------------------------------------------%E%[97m=%E%[0m',
    'echo %E%[92mFASTBOOT   %E%[97mfastboot reboot                 %E%[0m重启设备',
    'echo            %E%[97mfastboot devices                %E%[0m列出设备',
    'echo            %E%[97mfastboot oem edl                %E%[0m重启9008模式',
    'echo            %E%[97mfastboot erase data             %E%[0m清除data分区(格式化data)',
    'echo            %E%[97mfastboot flash boot             %E%[0m刷入boot分区',
    'echo            %E%[97mfastboot set_active a/b         %E%[0m切换ab分区启动',
    'echo            %E%[97mfastboot flash modem_ab         %E%[0m修复基带NV',
    'echo            %E%[97mfastboot flash init_boot        %E%[0m刷入init_boot分区',
    'echo            %E%[97mfastboot flash recovery         %E%[0m刷入TWRP',
    'echo            %E%[97mfastboot reboot recovery        %E%[0m重启到recovery模式',
    'echo            %E%[97mfastboot reboot bootloader      %E%[0m重启到fastboot模式',
    'echo            %E%[97mfastboot oem lks                %E%[0m联发科BL1表示未解锁0表示已解锁',
    'echo            %E%[97mfastboot oem device-info        %E%[0m高通查看BLfalse未解锁true已解锁',
    'echo %E%[97m=%E%[96m---------------------------------------------------------------------%E%[97m=%E%[0m',
    'prompt $E[93m[命令] $E[0m',
    'cmd /k'
  )
  [IO.File]::WriteAllText("$d\独立CMD命令行.cmd", ($cmdLines -join "`r`n")+"`r`n", [Text.UTF8Encoding]::new($false))
}
Write-Output $exe
