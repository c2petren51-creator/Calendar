param([string]$Destination = (Join-Path $PSScriptRoot 'build'), [switch]$Test)
$ErrorActionPreference = 'Stop'
# Windows 10/11 normally ships with .NET Framework 4.x and its C# compiler.
$frameworks = @(
    (Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'),
    (Join-Path $env:windir 'Microsoft.NET\Framework\v4.0.30319')
)
$framework = $frameworks | Where-Object { Test-Path (Join-Path $_ 'csc.exe') } | Select-Object -First 1
if (-not $framework) { throw 'Компилятор .NET Framework не найден. Установите .NET Framework 4.8 или используйте Visual Studio с проектом ShtilCalendar.csproj.' }
$csc = Join-Path $framework 'csc.exe'
function Resolve-Reference([string]$name) {
    foreach ($directory in @($framework, (Join-Path $framework 'WPF'))) {
        $p = Join-Path $directory $name
        if (Test-Path $p) { return $p }
    }
    throw "Не найдена стандартная сборка .NET Framework: $name"
}
$destinationFull = [IO.Path]::GetFullPath($Destination)
New-Item -ItemType Directory -Force -Path $destinationFull | Out-Null
if ($Test) {
    $out = Join-Path $destinationFull 'CalendarTests.exe'
    $references = @('System.dll','System.Core.dll','System.Runtime.Serialization.dll','System.Xml.dll')
    $sources = @((Join-Path $PSScriptRoot 'src\Models.cs'), (Join-Path $PSScriptRoot 'tests\CalendarTests.cs'))
    $compileArgs = @('/nologo','/noconfig','/target:exe','/langversion:5','/codepage:65001',('/out:' + $out))
} else {
    $out = Join-Path $destinationFull 'ShtilCalendar.exe'
    $references = @('System.dll','System.Core.dll','System.Xml.dll','System.Runtime.Serialization.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Xaml.dll','WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll')
    $sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | Sort-Object Name | ForEach-Object { $_.FullName })
    $compileArgs = @('/nologo','/noconfig','/target:winexe','/optimize+','/platform:anycpu','/langversion:5','/codepage:65001',('/out:' + $out),('/win32icon:' + (Join-Path $PSScriptRoot 'src\Calendar.ico')),('/win32manifest:' + (Join-Path $PSScriptRoot 'src\app.manifest')))
}
foreach($reference in $references) { $compileArgs += ('/reference:' + (Resolve-Reference $reference)) }
$compileArgs += $sources
Write-Host 'Компиляция C#...' -ForegroundColor Cyan
& $csc @compileArgs
if ($LASTEXITCODE -ne 0 -or -not (Test-Path $out)) { throw "Компиляция не завершилась успешно (код $LASTEXITCODE)." }
if ($Test) {
    & $out
    if ($LASTEXITCODE -ne 0) { throw 'Проверка логики не пройдена.' }
} else { Write-Host "Готово: $out" -ForegroundColor Green }
