$scenePath = 'C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity'
$content = Get-Content $scenePath -Raw
$blocks = $content -split "(?m)(?=^--- !u!)"

foreach ($b in $blocks) {
    if ($b -match '^--- !u!\d+ &330747424\r?\n') {
        Write-Host "================ 330747424 ================"
        Write-Host $b
    }
}
