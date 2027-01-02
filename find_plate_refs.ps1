$baseDir = "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets"

Write-Host "=== Search scripts for IronPlate or Planbodymark ==="
Get-ChildItem -Path $baseDir -Filter "*.cs" -Recurse | Where-Object { $_.FullName -notmatch "Plugins" } | Select-String -Pattern '(IronPlate|Planbodymark|892070639|1752698992|130179378)' | ForEach-Object {
    Write-Host "$($_.Path):$($_.LineNumber) -> $($_.Line.Trim())"
}

Write-Host "=== Search scene for 892070639 or 1752698992 ==="
$scenePath = "$baseDir\Scenes\AIRCRAFT NATIONALITY AND REGISTRATION MARKS.unity"
Select-String -Path $scenePath -Pattern '(892070639|1752698992)' -Context 1,1 | ForEach-Object {
    Write-Host "$($_.LineNumber): $($_.Line.Trim())"
}
