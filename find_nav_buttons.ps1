$scenePath = 'C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity'
$content = Get-Content $scenePath -Raw
$blocks = $content -split "(?m)(?=^--- !u!)"

foreach ($b in $blocks) {
    if ($b -match 'PageNavigationController') {
        Write-Host "================ PageNavigationController ================"
        $lines = $b -split "\r?\n"
        foreach ($l in $lines) {
            if ($l -match '(nextButton|previousButton|requiresInteraction|currentIndex)') {
                Write-Host "  $l"
            }
        }
    }
}
