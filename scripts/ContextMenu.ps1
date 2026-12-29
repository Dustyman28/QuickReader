param([switch]$Remove)
$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'QuickReader.exe'
if (!$Remove -and !(Test-Path -LiteralPath $exe -PathType Leaf)) { throw "找不到 $exe" }
$targets = @('Directory','Directory\Background','SystemFileAssociations\.md','SystemFileAssociations\.markdown','SystemFileAssociations\.mkd','SystemFileAssociations\.mdown')
$root = [Microsoft.Win32.Registry]::CurrentUser
foreach ($target in $targets) {
    $key = "Software\Classes\$target\shell\QuickReader"
    if ($Remove) {
        $existing = $root.OpenSubKey("$key\command")
        if ($null -eq $existing) { continue }
        try { $command = $existing.GetValue('') } finally { $existing.Dispose() }
        if ($command -eq ('"{0}" "%1"' -f $exe) -or $command -eq ('"{0}" "%V\."' -f $exe)) {
            $root.DeleteSubKeyTree($key, $false)
        }
        continue
    }
    $arg = if ($target -eq 'Directory\Background') { '%V\.' } else { '%1' }
    $verb = $root.CreateSubKey($key)
    try {
        $verb.SetValue('', '通过 QuickReader 打开')
        $verb.SetValue('Icon', ('"{0}",0' -f $exe))
        $commandKey = $verb.CreateSubKey('command')
        try { $commandKey.SetValue('', ('"{0}" "{1}"' -f $exe,$arg)) }
        finally { $commandKey.Dispose() }
    } finally { $verb.Dispose() }
}
if (!('QuickReaderShell' -as [type])) {
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class QuickReaderShell {
    [DllImport("shell32.dll")]
    public static extern void SHChangeNotify(int eventId, uint flags, IntPtr item1, IntPtr item2);
}
"@
}
[QuickReaderShell]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)
