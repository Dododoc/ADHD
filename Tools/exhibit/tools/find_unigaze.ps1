param([string]$BuildDir = $PSScriptRoot)
# ADHD 전시: 이 PC의 시선 추적 폴더(unity_worker.py가 든 UniGazeRuntime / ModelComparison)를 찾아 exe 옆 unigaze_path.txt에 적는다.
$ErrorActionPreference = 'SilentlyContinue'
$BuildDir = $BuildDir.TrimEnd('\')
Write-Host ''
Write-Host '시선 추적 폴더를 찾는 중이에요. 몇 분 걸릴 수 있어요...' -ForegroundColor Cyan
$skip = 'Windows|Program Files|ProgramData|\$Recycle\.Bin|System Volume Information|node_modules|Library\\PackageCache'
$found = @()
foreach ($d in (Get-PSDrive -PSProvider FileSystem | Where-Object { $_.Free -ne $null })) {
    Write-Host ("  " + $d.Root + " 살펴보는 중")
    $found += Get-ChildItem -Path $d.Root -Filter 'unity_worker.py' -Recurse -Depth 8 -File |
        Where-Object { $_.FullName -notmatch $skip }
}
if ($found.Count -eq 0) {
    Write-Host ''
    Write-Host '찾지 못했어요. 팀원에게 시선 추적 폴더(UniGazeRuntime) 위치를 물어보세요.' -ForegroundColor Red
    exit 1
}
# UniGazeRuntime 이름 > 파이썬이 같이 든 폴더 > 나머지
$best = $found | Sort-Object @{e={ if ($_.Directory.Name -eq 'UniGazeRuntime') {0} elseif (Test-Path (Join-Path $_.DirectoryName 'python\python.exe')) {1} else {2} }}, @{e={$_.LastWriteTime}; Descending=$true} | Select-Object -First 1
$root = $best.DirectoryName
[IO.File]::WriteAllText((Join-Path $BuildDir 'unigaze_path.txt'), $root)
Write-Host ''
Write-Host ('찾음: ' + $root) -ForegroundColor Green
if ($found.Count -gt 1) {
    Write-Host '다른 후보:'
    $found | Where-Object { $_.DirectoryName -ne $root } | ForEach-Object { Write-Host ('  ' + $_.DirectoryName) }
    Write-Host '(다른 것을 쓰려면 unigaze_path.txt 내용을 그 경로로 바꾸면 돼요)'
}
Write-Host ''
Write-Host '이제 ADHD.exe를 실행하면 돼요.'
