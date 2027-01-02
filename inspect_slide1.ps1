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
    if ($b -match '^--- !u!1 &(\d+)\r?\nGameObject:' -and $b -match 'm_Name: Slide1\r?\n') {
        $slide1Id = $matches[1]
        Write-Host "Found Slide1 (ID $slide1Id)"
        # Find its RectTransform
        foreach ($b2 in $blocks) {
            if ($b2 -match "^--- !u!224 &(\d+)\r?\nRectTransform:" -and $b2 -match "m_GameObject: \{fileID: $slide1Id\}") {
                Write-Host "Slide1 RectTransform:"
                Write-Host $b2
            }
        }
    }
}
