$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$src=Join-Path $root 'Browser.cs'
$bridge=Join-Path $root 'Bridge.cs'
$extra=Join-Path $root 'LocalVerification28Final.cs'
$regular=Join-Path $root 'Regular619.cs'
# Получение проверенного SDK Microsoft WebView2
  $deps=Join-Path $root '.sdk'
  $zip=Join-Path $root 'webview.zip'
  if(!(Test-Path $zip)){Invoke-WebRequest -UseBasicParsing 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.1774.30/microsoft.web.webview2.1.0.1774.30.nupkg' -OutFile $zip}
  if((Get-FileHash $zip).Hash -ne '8d1dc470e35e0bed847083f9a067d395950381512e237ddc3ac413470d589655'){throw 'SDK checksum mismatch'}
  Expand-Archive -LiteralPath $zip -DestinationPath $deps -Force
  Copy-Item "$deps/lib/net45/*.dll" $deps -Force
  Copy-Item "$deps/runtimes/win-x64/native/WebView2Loader.dll" $deps -Force
$build=Join-Path $root ('build-'+(Get-Date -Format yyyyMMdd-HHmmssfff))
$exe=Join-Path $build 'NeonaBrowser.exe'
$receipt=Join-Path $build 'result.json'
$o=[ordered]@{success=$false;exe=$exe;compile_exit=$null;browser_untouched=$true}
function Sha([string]$p){(Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash.ToLowerInvariant()}
try{
 foreach($p in @($src,$bridge,$extra,$regular,(Join-Path $root "Tunnel.cs"))){if(!(Test-Path -LiteralPath $p -PathType Leaf)){throw "Missing source: $p"}}
 if(Test-Path -LiteralPath $build){throw "Existing build directory, refusing overwrite"}
 [void][IO.Directory]::CreateDirectory($build)
 foreach($n in @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.Wpf.dll','WebView2Loader.dll')){Copy-Item -LiteralPath (Join-Path $deps $n) -Destination (Join-Path $build $n)}
 $fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
 $vs=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
   $csc=(& $vs -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' | Select-Object -First 1)
   if(!$csc){$csc=Get-ChildItem 'C:/Program Files*/Microsoft Visual Studio/*/*/MSBuild/Current/Bin/Roslyn/csc.exe' | Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName}
   if(!$csc){throw 'Install Visual Studio Build Tools with Roslyn'}
 $refs=@((Join-Path $build 'Microsoft.Web.WebView2.Core.dll'),(Join-Path $build 'Microsoft.Web.WebView2.Wpf.dll'),(Join-Path $fw 'mscorlib.dll'),(Join-Path $fw 'System.dll'),(Join-Path $fw 'System.Windows.Forms.dll'),(Join-Path $fw 'System.Security.dll'),(Join-Path $fw 'System.Core.dll'),(Join-Path $fw 'System.Drawing.dll'),(Join-Path $fw 'System.Xaml.dll'),(Join-Path $fw 'System.Web.Extensions.dll'),(Join-Path $fw 'WPF\PresentationFramework.dll'),(Join-Path $fw 'WPF\PresentationCore.dll'),(Join-Path $fw 'WPF\WindowsBase.dll'))
 $args2=@('/noconfig','/nostdlib+','/target:winexe',('/resource:'+(Join-Path $root 'Brand625.png')+',Brand625.png'),('/win32icon:'+(Join-Path $root 'Neona624.ico')),'/platform:x64',('/out:'+$exe))
 foreach($ref in $refs){if(!(Test-Path -LiteralPath $ref -PathType Leaf)){throw "Missing compiler reference: $ref"};$args2+=('/reference:'+$ref)}
 $args2+=@($src,$bridge,$extra,$regular,(Join-Path $root "Tunnel.cs"))
 $ErrorActionPreference='Continue'
 $compilerOutput=@(& $csc @args2 2>&1)
 $rc=$LASTEXITCODE
 $ErrorActionPreference='Stop'
 $compilerOutput|Out-File -LiteralPath (Join-Path $build 'compile.log') -Encoding UTF8
 $o['compile_exit']=$rc
 if($rc -ne 0){throw "Compiler failed with exit $rc"}
 if(!(Test-Path -LiteralPath $exe -PathType Leaf)){throw 'Build exe missing'}
 $o['exe_sha256']=Sha $exe
 $o['success']=$true
}catch{$o['error']=$_.Exception.Message}
$o|ConvertTo-Json -Depth 5|Set-Content -LiteralPath $receipt -Encoding UTF8
if(!$o.success){exit 1}

[IO.File]::WriteAllText((Join-Path $build 'NeonaBrowser.sha256'),(Sha $exe),[Text.Encoding]::ASCII)
  foreach($n in @('server.py','video63.pyw','Voice','Install.cmd','Start-MCP.cmd','README.md','LICENSE')){Copy-Item (Join-Path $root $n) $build -Recurse}
  foreach($n in @('LICENSE.txt','NOTICE.txt')){Copy-Item (Join-Path $deps $n) (Join-Path $build ('WebView2-'+$n))}
  Write-Host $build
  