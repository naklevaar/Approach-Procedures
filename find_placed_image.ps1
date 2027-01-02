$scenePath = 'C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity'
$content = Get-Content $scenePath -Raw
$blocks = $content -split "(?m)(?=^--- !u!)"

foreach ($b in $blocks) {
    if ($b -match '^--- !u!1 &892070639\r?\n') {
        Write-Host "================ GameObject 892070639 ================"
        Write-Host $b
    }
}
