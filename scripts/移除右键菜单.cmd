@powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0ContextMenu.ps1" -Remove
@if errorlevel 1 pause
