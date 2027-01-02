$scenePath = 'C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity'
$content = Get-Content $scenePath -Raw
$blocks = $content -split "(?m)(?=^--- !u!)"

foreach ($b in $blocks) {
    if ($b -match 'ScreenToWorldSnapManager' -and $b -match 'welcomePageIndex: 7') {
        Write-Host "================ Step 8 ScreenToWorldSnapManager ================"
        Write-Host $b
    }
}
