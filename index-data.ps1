# Offline build helper. Run only after reviewing upstream data inside deps.
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$wiki=Get-Content deps/devices.html -Raw
$models=([System.Net.WebUtility]::UrlDecode([regex]::Match($wiki,"decodeURIComponent\('([^']+)'").Groups[1].Value) | ConvertFrom-Json -AsHashtable)
$op=@(foreach($v in $models.Values){
 if($v.vendor -ne 'OnePlus' -or $v.install_method -ne 'fastboot_nexus' -or !$v.models -or $v.name -match 'Mobile'){continue}
 if($v.custom_unlock_cmd -and $v.custom_unlock_cmd -ne 'fastboot flashing unlock'){continue}
 if($v.type -notin 'phone','foldable','tablet'){continue}
 $ids=@($v.models | Where-Object {$_ -match '^[A-Z0-9]{5,10}$'})
 if($ids.Count -eq 0){continue}
 [ordered]@{code=$v.codename;name=$v.name;ids=$ids;standard=($v.custom_unlock_cmd -eq 'fastboot flashing unlock')}
})
$op | ConvertTo-Json -Depth 4 -Compress | Set-Content ui/oneplus.json -Encoding utf8NoBOM
$seen=@{}
$mi=@(foreach($block in ((Get-Content deps/latest.yml -Raw) -split '(?m)^- android: ')){
 $el=@{}
 foreach($line in $block.Split([char]10)){
  if($line -match '^  ([a-z0-9]+): (.+)'){$el[$Matches[1]]=$Matches[2].Trim().Trim("'")}
 }
 if($el.branch -ne 'Stable' -or $el.method -ne 'Recovery' -or $el.link -notmatch '^https://cdnorg\.d\.miui\.com/[0-9a-zA-Z_.-]+/[a-zA-Z0-9_.-]+\.zip$'){continue}
 if($el.version -notmatch '^(?:OS|V)\d+(?:\.\d+){2,4}\.[A-Z0-9]{3}([A-Z]{2})XM$'){continue}
 $region=$Matches[1]
 if($el.codename -notmatch '^[a-z0-9_]+$' -or !$el.link.Contains('/'+$el.version+'/')){continue}
 if($el.name -notmatch 'Xiaomi|Redmi|Mi |POCO|MIX|Pad'){continue}
 $code=$el.codename -replace '(?:_[a-z]{2,4})?_global$',''
 if($code -notmatch '^[a-z0-9_]+$'){continue}
 $key=$el.codename+'-'+$region
 if($seen[$key]){throw "duplicate $key"}
 $seen[$key]=$true
 [ordered]@{o='mi';c=$code;sku=$el.codename;r=$region;n=$el.name;v=$el.version;d=$el.date;s=$el.size;u=$el.link}
})
$cn=@(foreach($data in (Get-ChildItem deps/oneplus/*.txt)){
 $lines=Get-Content $data.FullName -Raw
 $version=[regex]::Match($lines,'版本名称: ([^\r\n]+)').Groups[1].Value.Trim()
 $id=$version.Split('_')[0]
 if($id -notmatch '^[A-Z0-9]{5,10}$' -or $lines -notmatch '查询地区: CN|\(CN01\)'){continue}
 $href=[regex]::Match($lines,'ROM 下载链接: ([^\r\n]+)').Groups[1].Value.Trim()
 if($href -notmatch '^https://gauss-componentotacostmanual-cn\.allawnfs\.com/remove-[a-f0-9]+/component-ota/[0-9/]+/[a-f0-9]+\.zip$'){$href=''}
 $date=[regex]::Match($lines,'发布时间: ([\d/]+)').Groups[1].Value.Replace('/','-')
 $match=$models.Values|Where-Object {$_['vendor'] -eq 'OnePlus' -and $_['models'] -contains $id}|Select-Object -First 1
 [ordered]@{o='op';c=if($match){$match.codename}else{$id};sku=$id;r='CN';n=$data.BaseName;v=$version;d=$date;s='';u=$href}
})
if($mi.Count -lt 200 -or $cn.Count -lt 20){throw 'Incomplete data'}
($cn+$mi) | ConvertTo-Json -Depth 3 -Compress | Set-Content ui/firmware.json -Encoding utf8NoBOM
"MI $($mi.Count), CN $(($mi | Where-Object {$_['r'] -eq 'CN'}).Count), OP $($cn.Count), standard unlock $(($op | Where-Object {$_['standard']}).Count), legacy $(($op|Where-Object {!$_['standard']}).Count)"
