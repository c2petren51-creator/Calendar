$ErrorActionPreference = 'Stop'
if (Get-Process -Name 'ShtilCalendar' -ErrorAction SilentlyContinue) { throw 'Сначала выйдите из календаря через значок рядом с часами.' }
$answer = Read-Host 'Удалить программу? Данные задач будут сохранены. Введите YES для подтверждения'
if ($answer -ne 'YES') { Write-Host 'Отменено.'; exit }
$runPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if(Test-Path $runPath){Remove-ItemProperty -LiteralPath $runPath -Name 'ShtilCalendar' -ErrorAction SilentlyContinue}
foreach($folder in @([Environment]::GetFolderPath('DesktopDirectory'),[Environment]::GetFolderPath('Programs'))) {
    if (-not [string]::IsNullOrWhiteSpace($folder)) {
        $link=Join-Path $folder 'Рабочий календарь.lnk'
        if(Test-Path $link){Remove-Item -LiteralPath $link -Force}
    }
}
$appDir=Join-Path $env:LOCALAPPDATA 'ShtilCalendar\App'
# Remove only this app's installed files. Keep the uninstaller itself until a future install.
foreach($file in @('ShtilCalendar.exe')) {
    $path=Join-Path $appDir $file
    if(Test-Path $path){Remove-Item -LiteralPath $path -Force}
}
Write-Host 'Программа удалена. Файлы задач остались в %LOCALAPPDATA%\ShtilCalendar\Data.'
