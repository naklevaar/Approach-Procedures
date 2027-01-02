$scenePath = "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity"
$lines = [System.IO.File]::ReadAllLines($scenePath, [System.Text.Encoding]::UTF8)

# Find all GameObjects with ImagePlateVOButton
$buttonGos = @()
for ($i = 0; $i -lt $lines.Length; $i++) {
    if ($lines[$i] -match 'm_EditorClassIdentifier: Assembly-CSharp::ImagePlateVOButton') {
        for ($j = $i; $j -ge [Math]::Max(0, $i - 15); $j--) {
            if ($lines[$j] -match 'm_GameObject: \{fileID: (\d+)\}') {
                $buttonGos += $matches[1]
                break
            }
        }
    }
}

foreach ($goId in $buttonGos) {
    # Find GameObject name and father
    $name = ""
    $father = ""
    for ($i = 0; $i -lt $lines.Length; $i++) {
        if ($lines[$i] -match "^--- !u!1 &$goId\b") {
            for ($k = $i; $k -lt [Math]::Min($lines.Length, $i + 35); $k++) {
                if ($lines[$k] -match '^\s*m_Name:\s*(.*)') {
                    $name = $matches[1]
                    break
                }
            }
        }
        if ($lines[$i] -match "^--- !u!224 &\d+\b" -or $lines[$i] -match "^--- !u!4 &\d+\b") {
            if ($i + 15 -lt $lines.Length) {
                $block = $lines[$i..($i + 15)] -join "`n"
                if ($block -match "m_GameObject: \{fileID: $goId\}") {
                    if ($block -match "m_Father: \{fileID: (\d+)\}") {
                        $father = $matches[1]
                    }
                }
            }
        }
    }
    Write-Host "Btn $goId ($name) -> Father: $father"
}
