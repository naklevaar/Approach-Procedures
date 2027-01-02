$root = "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets"
Get-ChildItem -Path $root -Filter "*.meta" -Recurse | ForEach-Object {
    $firstTwo = Get-Content $_.FullName -TotalCount 2
    if ($firstTwo -match "18af097cbba99774ba1c0aad7a067be9") {
        Write-Host "Found anim meta: $($_.FullName)"
    }
}
