$root = "C:\Users\affan\Downloads\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\AIRCRAFT NATIONALITY AND REGISTRATION MARKS\Assets"
Get-ChildItem -Path $root -Filter "*.meta" -Recurse | ForEach-Object {
    $firstTwo = Get-Content $_.FullName -TotalCount 2
    if ($firstTwo -match "bce1ce391cdc41642aa503e4279b1659") {
        Write-Host "Found controller meta: $($_.FullName)"
    }
    if ($firstTwo -match "f15748e29d8e8734196b26fc15d00db5") {
        Write-Host "Found sprite meta: $($_.FullName)"
    }
}
