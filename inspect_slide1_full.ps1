$scenePath = 'C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity'
$content = Get-Content $scenePath -Raw
$blocks = $content -split "(?m)(?=^--- !u!)"

foreach ($b in $blocks) {
    if ($b -match '^--- !u!1 &(\d+)\r?\nGameObject:[\s\S]*?m_Name: Slide1\r?\n') {
        Write-Host "================ Slide1 ================"
        Write-Host $b
    }
}
