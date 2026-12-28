$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
$refs = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
if (!(Test-Path $csc)) { throw 'Se necesita el compilador .NET Framework de Windows.' }
if (!(Test-Path (Join-Path $refs 'System.Speech.dll'))) { throw 'Instalá el .NET Framework 4.8 Developer Pack en el equipo de compilación.' }
New-Item -ItemType Directory -Path dist -Force | Out-Null
$app = Join-Path $PWD 'dist\VerticeSky.exe'
$setup = Join-Path $PWD 'dist\Vertice-Sky-Setup.exe'
$logo = Join-Path $PWD 'assets\logo.png'
$libraries = @('mscorlib.dll','System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Net.Http.dll','System.Web.Extensions.dll','System.Security.dll','System.Speech.dll')
$argsApp = @('/nologo','/noconfig','/nostdlib+','/target:winexe','/platform:x64','/optimize+','/codepage:65001',"/out:$app", "/resource:$logo,logo.png")
$argsApp += $libraries | ForEach-Object { "/reference:$(Join-Path $refs $_)" }
$argsApp += 'src\Sky.cs'
& $csc @argsApp
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de la aplicación.' }
$argsSetup = @('/nologo','/target:winexe','/platform:x64','/optimize+','/codepage:65001',"/out:$setup","/resource:$app,VerticeSky.exe",'/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:Microsoft.CSharp.dll','src\Setup.cs')
& $csc @argsSetup
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del instalador.' }
foreach ($exe in @($app,$setup)) {
    $test = Start-Process -FilePath $exe -ArgumentList '--self-test' -Wait -PassThru
    if ($test.ExitCode -ne 0) { throw "Falló la prueba de $exe ($($test.ExitCode))" }
}
Get-FileHash $setup -Algorithm SHA256
