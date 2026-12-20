param([string]$BuildDir = $PSScriptRoot, [string]$RuntimeRoot = '', [switch]$NoScan)
# ADHD 전시: 실제 실행에 필요한 시선 런타임을 확인한 후에만 unigaze_path.txt를 갱신한다.
$ErrorActionPreference = 'Stop'
$BuildDir = [IO.Path]::GetFullPath($BuildDir)
$required = @(
    'unity_worker.py',
    'flow_visitor.py',
    'visitor_track.py',
    'FlowFinalOriginal\unity_worker.py',
    'FriendOriginal\unity_worker.py'
)

function Get-MissingRuntimeFiles([string]$Root) {
    $missing = @()
    foreach ($relative in $required) {
        $path = Join-Path $Root $relative
        if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or
            (Get-Item -LiteralPath $path -ErrorAction SilentlyContinue).Length -eq 0) {
            $missing += $relative
        }
    }
    # Portable Python is preferred. The development venv is only usable on
    # a PC with its original base interpreter (see UniGazeUnityClient.cs).
    $python = Join-Path $Root 'python\python.exe'
    if (-not (Test-Path -LiteralPath $python -PathType Leaf)) {
        $venvExe = Join-Path $Root '.venv\Scripts\python.exe'
        $venvCfg = Join-Path $Root '.venv\pyvenv.cfg'
        $home = $null
        if (Test-Path -LiteralPath $venvCfg -PathType Leaf) {
            $line = Get-Content -LiteralPath $venvCfg | Where-Object { $_ -match '^home\s*=\s*' } | Select-Object -First 1
            if ($line) { $home = ($line -replace '^home\s*=\s*', '').Trim() }
        }
        if (-not ((Test-Path -LiteralPath $venvExe -PathType Leaf) -and $home -and
                  (Test-Path -LiteralPath (Join-Path $home 'python.exe') -PathType Leaf))) {
            $missing += 'python\python.exe (또는 이 PC에서 동작하는 .venv)'
        }
    }
    # Check the known B16 model/checkpoints when the installed source
    # explicitly references them; do not assume that every backend uses B16.
    $adapter = Join-Path $Root 'unigaze_adapter.py'
    if ((Test-Path -LiteralPath $adapter -PathType Leaf) -and
        (Select-String -LiteralPath $adapter -SimpleMatch 'unigaze_b16_joint.safetensors' -Quiet)) {
        $relative = 'models\unigaze_b16_joint.safetensors'
        if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) { $missing += $relative }
    }
    $worker = Join-Path $Root 'unity_worker.py'
    if (Test-Path -LiteralPath $worker -PathType Leaf) {
        foreach ($module in @('unigaze_adapter', 'one_pass_calibration')) {
            if ((Select-String -LiteralPath $worker -SimpleMatch ("from " + $module + " import") -Quiet) -and
                -not (Test-Path -LiteralPath (Join-Path $Root ($module + '.py')) -PathType Leaf)) {
                $missing += ($module + '.py')
            }
        }
        foreach ($name in @('2DFAN4-11f355bf06.pth.tar', 's3fd-619a316812.pth')) {
            if (Select-String -LiteralPath $worker -SimpleMatch $name -Quiet) {
                $relative = Join-Path '.cache\torch\hub\checkpoints' $name
                if (-not (Test-Path -LiteralPath (Join-Path $Root $relative) -PathType Leaf)) { $missing += $relative }
            }
        }
    }
    return $missing
}

function Register-Runtime([string]$Root) {
    $path = Join-Path $BuildDir 'unigaze_path.txt'
    [IO.File]::WriteAllText($path, $Root, [System.Text.UTF8Encoding]::new($false))
    Write-Host ('찾음: ' + $Root) -ForegroundColor Green
    Write-Host '필수 파일 확인 완료. ADHD.exe에서 1번을 눌러 실제 9점 보정을 테스트하세요.'
}

$seen = @{}
$rejected = [System.Collections.Generic.List[string]]::new()

function Test-Candidate([string]$Candidate) {
    if (-not $Candidate) { return $null }
    try { $root = [IO.Path]::GetFullPath($Candidate) } catch { return $null }
    if ($seen.ContainsKey($root)) { return $null }
    $seen[$root] = $true
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { return $null }
    $missing = @(Get-MissingRuntimeFiles $root)
    if ($missing.Count -eq 0) { return $root }
    $rejected.Add($root + ' — 누락: ' + ($missing -join ', '))
    return $null
}

Write-Host ''
Write-Host '시선 추적 런타임을 확인하는 중...' -ForegroundColor Cyan

# First check explicit/nearby locations, avoiding a whole-drive scan on normal builds.
$candidates = @()
if ($RuntimeRoot) {
    $candidates += $RuntimeRoot
} else {
    $candidates += (Join-Path $BuildDir 'UniGazeRuntime')
    $candidates += (Join-Path $BuildDir 'ModelComparison')
    $candidates += $env:UNIGAZE_MODEL_ROOT
    $config = Join-Path $BuildDir 'unigaze_path.txt'
    if (Test-Path -LiteralPath $config -PathType Leaf) {
        $saved = Get-Content -LiteralPath $config -Raw
        if ($saved) { $candidates += $saved.Trim() }
    }
    $parent = Split-Path -Parent $BuildDir.TrimEnd('\')
    if ($parent) {
        $candidates += (Join-Path $parent 'UniGazeRuntime')
        $candidates += (Join-Path $parent 'ModelComparison')
    }
}
foreach ($candidate in $candidates) {
    $root = Test-Candidate $candidate
    if ($root) { Register-Runtime $root; exit 0 }
}

# Keep the original search fallback, but never select a nested worker directory.
if (-not $RuntimeRoot -and -not $NoScan) {
    Write-Host '주변 폴더에서 찾지 못했어요. 드라이브를 검색합니다.'
    $skip = 'Windows|Program Files|ProgramData|\$Recycle\.Bin|System Volume Information|node_modules|Library\\PackageCache'
    foreach ($d in (Get-PSDrive -PSProvider FileSystem | Where-Object { $_.Free -ne $null })) {
        Write-Host ('  ' + $d.Root + ' 살펴보는 중')
        $found = Get-ChildItem -Path $d.Root -Filter 'unity_worker.py' -Recurse -Depth 8 -File -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -notmatch $skip }
        foreach ($f in $found) {
            $candidate = $f.DirectoryName
            if ($f.Directory.Name -in @('FlowFinalOriginal', 'FriendOriginal')) {
                $candidate = $f.Directory.Parent.FullName
            }
            $root = Test-Candidate $candidate
            if ($root) { Register-Runtime $root; exit 0 }
        }
    }
}
Write-Host ''
Write-Host '사용 가능한 전체 시선 런타임을 찾지 못했습니다.' -ForegroundColor Red
foreach ($failure in $rejected) { Write-Host ('  ' + $failure) -ForegroundColor Yellow }
Write-Host '작동하는 PC에서 UniGazeRuntime 폴더를 통째로 복사해 ADHD.exe 옆에 두세요.'
Write-Host '기존 unigaze_path.txt는 변경하지 않았습니다. 누락 파일이 있으면 시선 모드가 작동하지 않습니다.'
exit 1
