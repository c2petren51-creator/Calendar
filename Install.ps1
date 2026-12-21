$ErrorActionPreference = 'Stop'
$appRoot = Join-Path $env:LOCALAPPDATA 'ShtilCalendar'
$appDir = Join-Path $appRoot 'App'
$installed = Join-Path $appDir 'ShtilCalendar.exe'
if (Get-Process -Name 'ShtilCalendar' -ErrorAction SilentlyContinue) {
    throw 'Календарь запущен. Нажмите правой кнопкой на значок рядом с часами, выберите «Выйти из приложения» и запустите установку снова.'
}
$stage = Join-Path ([IO.Path]::GetTempPath()) ('ShtilCalendar-' + [Guid]::NewGuid().ToString('N'))
try {
    # Run model tests before installing the application.
    & (Join-Path $PSScriptRoot 'Build.ps1') -Destination $stage -Test
    & (Join-Path $PSScriptRoot 'Build.ps1') -Destination $stage
    New-Item -ItemType Directory -Force -Path $appDir | Out-Null
    Copy-Item -LiteralPath (Join-Path $stage 'ShtilCalendar.exe') -Destination $installed -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Uninstall.ps1') -Destination (Join-Path $appDir 'Uninstall.ps1') -Force
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Uninstall.cmd') -Destination (Join-Path $appDir 'Uninstall.cmd') -Force
    $shell = New-Object -ComObject WScript.Shell
    $desktop = [Environment]::GetFolderPath('DesktopDirectory')
    $programs = [Environment]::GetFolderPath('Programs')
    foreach($folder in @($desktop,$programs)) {
        if (-not [string]::IsNullOrWhiteSpace($folder)) {
            New-Item -ItemType Directory -Force -Path $folder | Out-Null
            $link = $shell.CreateShortcut((Join-Path $folder 'Рабочий календарь.lnk'))
            $link.TargetPath = $installed
            $link.WorkingDirectory = $appDir
            $link.IconLocation = $installed + ',0'
            $link.Description = 'Задачи, календарь и повторные напоминания'
            $link.Save()
        }
    }
    Write-Host 'Установка завершена. Запускаем календарь.' -ForegroundColor Green
    Start-Process -FilePath $installed
} finally {
    if (Test-Path $stage) { Remove-Item -LiteralPath $stage -Force -Recurse }
}
