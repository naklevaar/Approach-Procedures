$baseDir = "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets"

$files = Get-ChildItem -Path $baseDir -Filter "*.cs" -Recurse | Where-Object { $_.FullName -notmatch "Plugins" }

foreach ($f in $files) {
    $lines = Get-Content $f.FullName
    for ($i = 0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        if ($line -match 'nextButton\.onClick' -or $line -match 'btnNext\.onClick' -or $line -match 'Btn_Next') {
            Write-Host "$($f.Name):$($i+1) -> $($line.Trim())"
        }
    }
}
