$baseDir = "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets"

Write-Host "=== Search 1: Slide01IntroDirector ==="
Get-ChildItem -Path $baseDir -Filter "*IntroDirector*.cs" -Recurse | ForEach-Object {
    Write-Host $_.FullName
}

Write-Host "=== Search 2: Scripts with 'Identification' or 'Plate' or 'Slide08' ==="
Get-ChildItem -Path $baseDir -Filter "*.cs" -Recurse | Where-Object { $_.FullName -notmatch "Plugins" } | Select-String -Pattern '(Slide08|Slide 8|Step 8|Identification|identification)' | Select-Object Path, LineNumber, Line -First 25 | ForEach-Object {
    Write-Host "$($_.Path):$($_.LineNumber) -> $($_.Line.Trim())"
}
