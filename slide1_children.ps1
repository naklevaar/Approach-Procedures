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
    if ($b -match '^--- !u!224 &(\d+)\r?\nRectTransform:' -and $b -match 'm_Father: \{fileID: 274779320\}') {
        $rtId = $matches[1]
        if ($b -match 'm_GameObject: \{fileID: (\d+)\}') {
            $goId = $matches[1]
            $goBlock = $blockMap[$goId]
            if ($goBlock -match 'm_Name: ([^\r\n]+)') {
                Write-Host "Child of Slide1: $($matches[1]) (GO $goId, RT $rtId)"
            }
        }
    }
}
