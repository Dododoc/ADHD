param([ValidateSet('cu128', 'cpu')][string]$Backend = 'cu128')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (-not [Environment]::Is64BitOperatingSystem) { throw 'Windows x64 is required.' }
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$runtimeRoot = $PSScriptRoot
$cache = Join-Path $runtimeRoot '.setup'
New-Item -ItemType Directory -Force $cache | Out-Null
$manifest = Get-Content (Join-Path $runtimeRoot 'downloads.json') -Raw | ConvertFrom-Json
function Get-Verified($Entry, $Target) {
    if ((Test-Path -LiteralPath $Target) -and ((Get-FileHash -LiteralPath $Target -Algorithm SHA256).Hash -ieq $Entry.sha256)) { return }
    $part = $Target + '.part'
    Invoke-WebRequest -UseBasicParsing -Uri $Entry.url -OutFile $part
    if ((Get-FileHash -LiteralPath $part -Algorithm SHA256).Hash -ine $Entry.sha256) { throw "SHA256 mismatch: $Target" }
    Move-Item -LiteralPath $part -Destination $Target -Force
}
$python = Join-Path $runtimeRoot 'python/python.exe'
if (-not (Test-Path -LiteralPath $python)) {
    $archive = Join-Path $cache 'python.zip'
    Get-Verified $manifest.python $archive
    Expand-Archive -LiteralPath $archive -DestinationPath (Join-Path $runtimeRoot 'python') -Force
    @('python312.zip', '.', 'Lib/site-packages', '..', 'import site') | Set-Content (Join-Path $runtimeRoot 'python/python312._pth') -Encoding ASCII
}
& $python -c "import sys; assert sys.version_info[:2] == (3,12), 'Python 3.12 required'"
if ($LASTEXITCODE -ne 0) { throw 'Python validation failed.' }
if (-not (Test-Path -LiteralPath (Join-Path $runtimeRoot 'python/Lib/site-packages/pip/__main__.py'))) {
    $wheel = Join-Path $cache 'pip.zip'
    Get-Verified $manifest.pip $wheel
    Expand-Archive -LiteralPath $wheel -DestinationPath (Join-Path $runtimeRoot 'python/Lib/site-packages') -Force
}
& $python -m pip install --disable-pip-version-check --no-deps --index-url "https://download.pytorch.org/whl/$Backend" "torch==2.11.0+$Backend" "torchvision==0.26.0+$Backend"
if ($LASTEXITCODE -ne 0) { throw 'PyTorch installation failed.' }
& $python -m pip install --disable-pip-version-check --index-url https://pypi.org/simple -r (Join-Path $runtimeRoot 'requirements-runtime.txt')
if ($LASTEXITCODE -ne 0) { throw 'Python dependency installation failed.' }
& $python -m pip check
if ($LASTEXITCODE -ne 0) { throw 'Python dependency consistency check failed.' }
& $python (Join-Path $runtimeRoot 'prepare_runtime.py')
if ($LASTEXITCODE -ne 0) { throw 'Model download/verification failed.' }
& $python (Join-Path $runtimeRoot 'verify_runtime.py')
if ($LASTEXITCODE -ne 0) { throw 'Real model startup failed.' }
Write-Host 'UniGaze ready. Open Unity and run the existing FlowFinal scene (including its 9-point calibration).'
