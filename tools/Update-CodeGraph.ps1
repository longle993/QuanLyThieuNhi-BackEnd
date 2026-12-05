#Requires -Version 7.0

param(
    [string] $Python = 'python'
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$graphRoot = Join-Path $env:LOCALAPPDATA 'QLTN-Graphify'
$snapshot = Join-Path $graphRoot ('quanlythieunhi-' + [Guid]::NewGuid().ToString('N'))
$startedAtUtc = [DateTimeOffset]::UtcNow.ToString('o')
$commit = git -C $repo rev-parse HEAD
if ($LASTEXITCODE -ne 0) { throw 'Không đọc được commit nguồn.' }
$status = @(git -C $repo status --porcelain=v1 --untracked-files=normal)
if ($LASTEXITCODE -ne 0) { throw 'Không đọc được trạng thái Git.' }
$paths = git -C $repo -c core.quotePath=false ls-files --cached --others --exclude-standard -- '*.cs'
if ($LASTEXITCODE -ne 0) { throw 'Không đọc được danh sách file C# từ Git.' }

$previousEncoding = $env:PYTHONUTF8
try {
    $env:PYTHONUTF8 = '1'
    & $Python -m graphify --help | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Python này chưa có Graphify. Cài gói graphifyy rồi thử lại.' }

    $orderedPaths = [Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
    foreach ($path in $paths) { [void]$orderedPaths.Add($path) }
    $sources = foreach ($path in $orderedPaths) {
        if ($path -match '/Migrations/') { continue }
        $source = Join-Path $repo $path
        if (!(Test-Path -LiteralPath $source -PathType Leaf)) { continue }
        $target = Join-Path $snapshot $path
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target))
        Copy-Item -LiteralPath $source -Destination $target
        [ordered]@{
            path = $path
            sha256 = (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    if (!$sources) { throw 'Không tìm thấy mã nguồn C# để lập đồ thị.' }
    $fingerprintInput = ($sources | ForEach-Object { "$($_.sha256)  $($_.path)" }) -join "`n"
    $fingerprint = [Convert]::ToHexString(
        [Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($fingerprintInput))
    ).ToLowerInvariant()

    & $Python -m graphify extract $snapshot --code-only --max-workers 4
    if ($LASTEXITCODE -ne 0) { throw 'Graphify không trích xuất được đồ thị.' }
    & $Python -m graphify cluster-only $snapshot --no-label
    if ($LASTEXITCODE -ne 0) { throw 'Graphify không tạo được báo cáo.' }

    $graphDirectory = Join-Path $snapshot 'graphify-out'
    $completedAtUtc = [DateTimeOffset]::UtcNow.ToString('o')
    $latest = [ordered]@{
        completedAtUtc = $completedAtUtc
        graphDirectory = $graphDirectory
        graphJson = Join-Path $graphDirectory 'graph.json'
        graphHtml = Join-Path $graphDirectory 'graph.html'
        report = Join-Path $graphDirectory 'GRAPH_REPORT.md'
        manifest = Join-Path $graphDirectory 'source-manifest.json'
    }
    foreach ($key in 'graphJson', 'graphHtml', 'report') {
        if (!(Test-Path -LiteralPath $latest[$key] -PathType Leaf)) {
            throw "Graphify thiếu kết quả $($latest[$key])."
        }
    }

    [ordered]@{
        repositoryPath = $repo
        commit = $commit
        isDirty = $status.Count -gt 0
        startedAtUtc = $startedAtUtc
        completedAtUtc = $completedAtUtc
        fileCount = @($sources).Count
        fingerprintSha256 = $fingerprint
        files = @($sources)
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $latest.manifest -Encoding utf8

    # Publish the pointer only after Graphify and the source manifest are complete.
    $latestPath = Join-Path $graphRoot 'latest-quanlythieunhi.json'
    $pendingLatest = Join-Path $snapshot 'latest-quanlythieunhi.json.tmp'
    $latest | ConvertTo-Json | Set-Content -LiteralPath $pendingLatest -Encoding utf8
    [IO.File]::Move($pendingLatest, $latestPath, $true)

    Write-Output $graphDirectory
}
finally {
    $env:PYTHONUTF8 = $previousEncoding
}
