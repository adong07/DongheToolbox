<?php
// Zero-dependency PHP alternative backend for 宝塔面板 / Nginx / Apache PHP sites.
// Place public/* in site root alongside api.php, config.json, data/, downloads/ (and protect config.json & data/ in Nginx!).
header('X-Content-Type-Options: nosniff');
$ROOT = __DIR__;
$CFG_FILE = $ROOT . '/config.json';
$DATA_DIR = $ROOT . '/data';
$STATS_FILE = $DATA_DIR . '/stats.json';
$DL_DIR = $ROOT . '/downloads';
if (!is_dir($DATA_DIR)) @mkdir($DATA_DIR, 0755, true);

function read_cfg($f) { return json_decode(file_get_contents($f), true) ?: []; }
function write_json_atomic($f, $arr) {
  $tmp = $f . '.tmp';
  file_put_contents($tmp, json_encode($arr, JSON_UNESCAPED_UNICODE | JSON_PRETTY_PRINT), LOCK_EX);
  rename($tmp, $f);
}
function read_stats($f) {
  if (!file_exists($f)) return ['total'=>0,'byFile'=>['win64'=>0,'source'=>0],'byDay'=>[],'uniqueHashes'=>[],'recent'=>[]];
  return json_decode(file_get_contents($f), true) ?: ['total'=>0,'byFile'=>['win64'=>0,'source'=>0],'byDay'=>[],'uniqueHashes'=>[],'recent'=>[]];
}
function out_json($code, $data) {
  http_response_code($code);
  header('Content-Type: application/json; charset=utf-8');
  header('Cache-Control: no-store');
  echo json_encode($data, JSON_UNESCAPED_UNICODE);
  exit;
}
function check_admin($cfg) {
  $got = $_SERVER['HTTP_X_ADMIN_PASSWORD'] ?? '';
  $exp = $cfg['adminPassword'] ?? '';
  return $got !== '' && $exp !== '' && hash_equals($exp, $got);
}
function get_ip() {
  $fwd = $_SERVER['HTTP_X_FORWARDED_FOR'] ?? '';
  if ($fwd !== '') return trim(explode(',', $fwd)[0]);
  return $_SERVER['REMOTE_ADDR'] ?? '0.0.0.0';
}
function mask_ip($ip) {
  if (strpos($ip, '.') !== false) {
    $p = explode('.', $ip);
    return count($p) === 4 ? "{$p[0]}.{$p[1]}.*.*" : $ip;
  }
  return substr($ip, 0, 10) . '::*';
}
function detect_os($ua) {
  if (preg_match('/Windows NT 1[01]/i', $ua)) return 'Windows 10/11';
  if (stripos($ua, 'Windows') !== false) return 'Windows';
  if (stripos($ua, 'Android') !== false) return 'Android';
  if (preg_match('/iPhone|iPad/i', $ua)) return 'iOS';
  if (stripos($ua, 'Mac OS X') !== false) return 'macOS';
  if (stripos($ua, 'Linux') !== false) return 'Linux';
  return '其他设备';
}

$action = $_GET['action'] ?? 'stats';
$cfg = read_cfg($CFG_FILE);

if ($action === 'stats') {
  $st = read_stats($STATS_FILE);
  out_json(200, [
    'total' => $st['total'] ?? 0,
    'byFile' => $st['byFile'] ?? [],
    'version' => $cfg['version'] ?? 'v1.7.0',
    'releaseDate' => $cfg['releaseDate'] ?? '',
    'githubUrl' => $cfg['githubUrl'] ?? '',
    'qq' => $cfg['qq'] ?? '201880645',
    'xianyu' => $cfg['xianyu'] ?? '东禾OoO',
    'files' => $cfg['files'] ?? []
  ]);
}

if ($action === 'download') {
  $id = $_GET['id'] ?? 'win64';
  $meta = $cfg['files'][$id] ?? null;
  if (!$meta) out_json(404, ['error' => '未知下载包']);
  $st = read_stats($STATS_FILE);
  $day = date('Y-m-d');
  $ip = get_ip();
  $hash = substr(hash('sha256', 'donghe:' . $ip), 0, 16);
  $st['total'] = ($st['total'] ?? 0) + 1;
  $st['byFile'][$id] = ($st['byFile'][$id] ?? 0) + 1;
  $st['byDay'][$day] = ($st['byDay'][$day] ?? 0) + 1;
  if (!in_array($hash, $st['uniqueHashes'] ?? [], true)) $st['uniqueHashes'][] = $hash;
  array_unshift($st['recent'], [
    'time' => date('Y-m-d H:i:s'),
    'file' => $id === 'win64' ? 'Windows x64 正式版' : '完整源码包',
    'maskedIp' => mask_ip($ip),
    'os' => detect_os($_SERVER['HTTP_USER_AGENT'] ?? ''),
    'referer' => substr($_SERVER['HTTP_REFERER'] ?? '', 0, 120)
  ]);
  $st['recent'] = array_slice($st['recent'], 0, 100);
  write_json_atomic($STATS_FILE, $st);

  if (!empty($meta['externalUrl']) && preg_match('/^https?:\/\//i', $meta['externalUrl'])) {
    header('Location: ' . $meta['externalUrl'], true, 302);
    exit;
  }
  $path = $DL_DIR . '/' . basename($meta['filename']);
  if (!file_exists($path)) {
    header('Content-Type: text/html; charset=utf-8');
    echo '<!doctype html><meta charset="utf-8"><p>下载已统计。请上传 ' . htmlspecialchars($meta['filename']) . ' 到 downloads/ 目录，或在 <a href="/admin.html">后台</a> 配置外部直链。</p>';
    exit;
  }
  header('Content-Type: application/zip');
  header('Content-Length: ' . filesize($path));
  header("Content-Disposition: attachment; filename*=UTF-8''" . rawurlencode($meta['filename']));
  readfile($path);
  exit;
}

if ($action === 'admin/stats') {
  if (!check_admin($cfg)) out_json(401, ['error' => '后台密码错误']);
  $st = read_stats($STATS_FILE);
  $daily14 = [];
  for ($i = 13; $i >= 0; $i--) {
    $k = date('Y-m-d', strtotime("-{$i} days"));
    $daily14[] = ['date' => $k, 'count' => $st['byDay'][$k] ?? 0];
  }
  $last7 = array_sum(array_column(array_slice($daily14, -7), 'count'));
  $safeCfg = $cfg; unset($safeCfg['adminPassword']);
  out_json(200, [
    'total' => $st['total'] ?? 0,
    'today' => $st['byDay'][date('Y-m-d')] ?? 0,
    'last7Days' => $last7,
    'uniqueIps' => count($st['uniqueHashes'] ?? []),
    'byFile' => $st['byFile'] ?? [],
    'daily14' => $daily14,
    'recent' => $st['recent'] ?? [],
    'config' => $safeCfg
  ]);
}

if ($action === 'admin/config' && $_SERVER['REQUEST_METHOD'] === 'POST') {
  if (!check_admin($cfg)) out_json(401, ['error' => '后台密码错误']);
  $body = json_decode(file_get_contents('php://input'), true) ?: [];
  if (!empty($body['version'])) $cfg['version'] = substr($body['version'], 0, 32);
  if (!empty($body['qq'])) $cfg['qq'] = substr($body['qq'], 0, 32);
  if (!empty($body['xianyu'])) $cfg['xianyu'] = substr($body['xianyu'], 0, 40);
  if (isset($body['githubUrl'])) $cfg['githubUrl'] = substr($body['githubUrl'], 0, 260);
  if (isset($body['win64ExternalUrl'])) $cfg['files']['win64']['externalUrl'] = substr($body['win64ExternalUrl'], 0, 500);
  if (isset($body['srcExternalUrl'])) $cfg['files']['source']['externalUrl'] = substr($body['srcExternalUrl'], 0, 500);
  if (!empty($body['newPassword']) && strlen($body['newPassword']) >= 6) $cfg['adminPassword'] = substr($body['newPassword'], 0, 128);
  write_json_atomic($CFG_FILE, $cfg);
  out_json(200, ['ok' => true]);
}

out_json(404, ['error' => 'Unknown action']);
