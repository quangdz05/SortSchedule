$ErrorActionPreference = 'Stop'

$inputPath = "d:\SortSchedule\SortSchedule\seed_data_1.json"
$outputPath = "d:\SortSchedule\SortSchedule\seed_data.json"

Write-Host "Reading seed_data_1.json..."
$json = Get-Content $inputPath -Raw | ConvertFrom-Json

# 1. Update Student Groups
Write-Host "Updating Student Groups..."
foreach ($group in $json.studentGroups) {
    if ($group.name -match '-Y(\d)$') {
        $group.year = [int]$matches[1]
        $group.name = $group.name -replace '-Y\d$', ''
    } else {
        $group.year = 2
    }
}

# 2. Update Teachers
Write-Host "Updating Teachers..."
foreach ($teacher in $json.teachers) {
    $teacher.maxSlotsPerWeek = 40
}

# 3. Clean up Available Windows (Restore but remove duplicates)
Write-Host "Cleaning up Available Windows..."
if ($null -ne $json.availableWindows) {
    $uniqueWindows = $json.availableWindows | Sort-Object entityId, dayOfWeek, startTime, endTime -Unique
    
    # Re-assign IDs sequentially
    $idCounter = 1
    foreach ($w in $uniqueWindows) {
        $w.id = $idCounter++
    }
    
    $json.availableWindows = @($uniqueWindows)
}

# 4. Distribute CourseSections balanced among ALL groups
Write-Host "Re-distributing Course Sections..."
$groups = $json.studentGroups
$sections = $json.courseSections | Sort-Object CourseId

for ($i = 0; $i -lt $sections.Count; $i++) {
    $groupIndex = $i % $groups.Count
    $targetGroupId = $groups[$groupIndex].id
    
    $sections[$i].studentGroupsId = @($targetGroupId)
}

# Save output
Write-Host "Saving to $outputPath..."
$json | ConvertTo-Json -Depth 10 | Set-Content $outputPath -Encoding UTF8

Write-Host "Done!"
