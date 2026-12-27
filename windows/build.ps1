$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$root = Split-Path $PSScriptRoot
$shared = "$root\shared"
$src = Get-ChildItem "$PSScriptRoot\*.cs", "$shared\*.cs" | ForEach-Object { $_.FullName }
$help = Get-ChildItem "$shared\help\*.png" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
foreach ($folder in Get-ChildItem "$shared\help" -Directory) {
    $help += Get-ChildItem "$($folder.FullName)\*.png" | ForEach-Object { "/resource:$($_.FullName),$($folder.Name).$($_.Name)" }
}
$help += Get-ChildItem "$shared\lang\*.txt" | ForEach-Object { "/resource:$($_.FullName),lang.$($_.Name)" }
& $csc /nologo /codepage:65001 /target:winexe /optimize+ "/win32icon:$shared\app.ico" "/out:$root\UO Dye Tub.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll $help "/resource:$shared\app.ico,app.ico" "/resource:$shared\discord.png,discord.png" "/resource:$shared\welcome.png,welcome.png" "/resource:$shared\anims.png,anims.png" "/resource:$PSScriptRoot\launcher\readme.ico,readme.ico" $src
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $csc /nologo /codepage:65001 /target:winexe /optimize+ "/win32icon:$PSScriptRoot\launcher\readme.ico" "/out:$root\README.exe" /r:System.Windows.Forms.dll "$PSScriptRoot\launcher\Readme.cs"
exit $LASTEXITCODE
