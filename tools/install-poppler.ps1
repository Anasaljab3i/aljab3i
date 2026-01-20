$ErrorActionPreference = 'Stop'
Write-Output "Starting Poppler install script..."
if (Get-Command choco -ErrorAction SilentlyContinue) {
    Write-Output "Chocolatey detected — installing poppler via choco..."
    choco install poppler -y
    $ErrorActionPreference = 'Stop'
    Write-Output "Starting Poppler install script..."

    if (Get-Command choco -ErrorAction SilentlyContinue) {
        Write-Output "Chocolatey detected — installing poppler via choco..."
        choco install poppler -y
        exit 0
    } elseif (Get-Command scoop -ErrorAction SilentlyContinue) {
        Write-Output "Scoop detected — installing poppler via scoop..."
        scoop install poppler
        exit 0
    }

    Write-Output "No choco/scoop found — downloading latest Poppler release from GitHub..."
    $api = Invoke-RestMethod -Headers @{ 'User-Agent' = 'expressbooks-installer' } -Uri 'https://api.github.com/repos/oschwartz10612/poppler-windows/releases/latest'
    $asset = $api.assets | Where-Object { $_.name -match 'poppler.*(x86_64|x64|win64).*\\.zip' } | Select-Object -First 1
    if (-not $asset) { $asset = $api.assets | Where-Object { $_.name -match '\\.zip$' } | Select-Object -First 1 }
    if (-not $asset) { Write-Error 'No zip asset found in latest release'; exit 1 }

    $tmp = Join-Path $env:TEMP 'expressbooks-poppler.zip'
    Write-Output "Downloading $($asset.name) to $tmp ..."
    Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tmp -UseBasicParsing

    $dest = Join-Path (Get-Location) 'tools\poppler'
    if (-not (Test-Path $dest)) { New-Item -ItemType Directory -Path $dest | Out-Null }
    Write-Output "Extracting to $dest ..."
    Expand-Archive -Path $tmp -DestinationPath $dest -Force
    Remove-Item $tmp

    $bin = Get-ChildItem -Path $dest -Recurse -Filter 'pdftotext.exe' | Select-Object -First 1
    if ($bin) {
        $binDir = $bin.DirectoryName
        $env:Path = $binDir + ';' + $env:Path
        Write-Output "Installed pdftotext to: $binDir"
        Write-Output "To persist PATH for future sessions, add $binDir to your user PATH environment variable."
    } else {
        Write-Error 'pdftotext.exe not found after extraction'
        exit 1
    }
