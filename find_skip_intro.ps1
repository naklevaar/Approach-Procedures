$baseDir = "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scripts"

$files = Get-ChildItem -Path $baseDir -Filter "*.cs" -Recurse

foreach ($f in $files) {
    $lines = Get-Content $f.FullName
    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        if ($line -match 'SkipIntro' -or $line -match 'FinishIntro' -or $line -match 'introPanel' -or $line -match 'SetSlide1PanelVisible') {
            Write-Host "$($f.Name):$($i+1) -> $($line.Trim())"
        }
    }
}
