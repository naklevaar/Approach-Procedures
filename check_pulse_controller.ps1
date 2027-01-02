$filePath = 'C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scripts\Nationality_NextButtonPulseController.cs'
$lines = Get-Content $filePath
for ($i = 0; $i -lt $lines.Length; $i++) {
    $line = $lines[$i]
    if ($line -match 'intro' -or $line -match 'Panel' -or $line -match 'Slide1' -or $line -match 'Skip') {
        Write-Host "$($i+1): $($line.Trim())"
    }
}
