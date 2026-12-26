# Rebuild only from a reviewed snapshot. Store the official filename and branch, never a remote command.
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$ota = @{}
foreach ($m in (Get-Content ui/firmware.json -Raw -Encoding utf8 | ConvertFrom-Json)) {
    if ($m.o -eq 'mi') { $ota[$m.sku+'-'+$m.r]=$m }
}
$seen=@{}
$rows=@(foreach ($block in ((Get-Content deps/latest.yml -Raw -Encoding utf8) -split '(?m)^- android: ')) {
    if ($block -notmatch '(?m)^  method: Fastboot\r?$') { continue }
    $e=@{}
    foreach ($line in $block.Split([char]10)) {
        if ($line -match '^  ([a-z0-9]+): (.+)') { $e[$Matches[1]]=$Matches[2].Trim().Trim("'") }
    }
    if ($e.branch -cne 'Stable' -or $e.version -cnotmatch '^(?:OS|V)\d+(?:\.\d+){2,4}\.[A-Z0-9]{3}([A-Z]{2})XM$') { continue }
    $key=$e.codename+'-'+$Matches[1]
    $pair=$ota[$key]
    if (!$pair -or $pair.sku -cne $e.codename -or $e.link -cnotmatch '^https://cdnorg\.d\.miui\.com/([A-Za-z0-9_.-]+)/([A-Za-z0-9_.-]+_([0-9a-f]{10})\.tgz)$') { continue }
    $file=$Matches[2]
    if ($Matches[1] -cne $e.version -or !$file.StartsWith($pair.sku+'_images_'+$e.version+'_',[StringComparison]::Ordinal)) { continue }
    $md5=$Matches[3]
    if ($e.md5 -cmatch '^[0-9a-f]{32}$') {
        if (!$e.md5.StartsWith($md5)) { continue }
        $md5=$e.md5
    }
    if ($seen[$key]) { throw "Duplicate $key" }
    $seen[$key]=$true
    [ordered]@{ sku=$pair.sku;r=$pair.r;v=$e.version;d=$e.date;s=$e.size;file=$file;digest=$md5 }
})
if ($rows.Count -lt 200) {throw 'Missing Fastboot data'}
$rows | ConvertTo-Json -Depth 3 -Compress | Set-Content ui/fastboot.json -Encoding utf8NoBOM
"Fastboot $($rows.Count), CN $(($rows | Where-Object { $_['r'] -eq 'CN' }).Count), full MD5 $(($rows | Where-Object { $_['digest'].Length -eq 32 }).Count)"
