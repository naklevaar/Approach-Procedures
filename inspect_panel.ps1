$scenePath = 'C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity'
$content = Get-Content $scenePath -Raw
$blocks = $content -split "(?m)(?=^--- !u!)"

$blockMap = @{}
foreach ($b in $blocks) {
    if ($b -match '^--- !u!(\d+) &(\d+)') {
        $blockMap[$matches[2]] = $b
    }
}

foreach ($b in $blocks) {
    if ($b -match '^--- !u!1 &1251520464\r?\n') {
        Write-Host "================ Panel GO 1251520464 ================"
        Write-Host $b
    }
}
