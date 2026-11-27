param(
  [string]$BaseUrl = "http://localhost:5182",
  [string]$ApiKey = $env:CV_AGENT_KEY,
  [string]$CasesFile = "$PSScriptRoot\cases.json",
  [string]$OutFile = "$PSScriptRoot\results.md"
)

$ErrorActionPreference = "Stop"
if (-not $ApiKey) { throw "Falta la API key: usa -ApiKey o la variable CV_AGENT_KEY" }

function Has([string]$text, [string]$needle) {
  return $text.IndexOf($needle, [StringComparison]::OrdinalIgnoreCase) -ge 0
}

$cases = Get-Content $CasesFile -Raw -Encoding UTF8 | ConvertFrom-Json
$rows = @()

foreach ($c in $cases) {
  $body = @{ input = $c.input } | ConvertTo-Json -Depth 10 -Compress
  $sw = [Diagnostics.Stopwatch]::StartNew()
  try {
    $res = Invoke-RestMethod -Method Post -Uri "$BaseUrl/v1/responses" `
      -Headers @{ Authorization = "Bearer $ApiKey" } `
      -ContentType "application/json; charset=utf-8" `
      -Body ([Text.Encoding]::UTF8.GetBytes($body))
    $text = [string]$res.output[0].content[0].text
  } catch {
    $text = "ERROR: " + $_.Exception.Message
  }
  $ms = $sw.ElapsedMilliseconds

  $fails = @()
  foreach ($n in @($c.mustContainAll)) {
    if ($n -and -not (Has $text $n)) { $fails += "falta '$n'" }
  }
  $any = @(@($c.mustContainAny) | Where-Object { $_ })
  if ($any.Count -gt 0 -and @($any | Where-Object { Has $text $_ }).Count -eq 0) {
    $fails += "ninguno de: " + ($any -join ", ")
  }
  foreach ($n in @($c.mustNotContain)) {
    if ($n -and (Has $text $n)) { $fails += "contiene '$n'" }
  }

  $ok = $fails.Count -eq 0
  $status = if ($ok) { "PASS" } else { "FAIL" }
  $color = if ($ok) { "Green" } else { "Red" }
  Write-Host ("[{0}] {1} ({2} ms)" -f $status, $c.id, $ms) -ForegroundColor $color
  if (-not $ok) { Write-Host ("       " + ($fails -join "; ")) -ForegroundColor Yellow }

  $rows += [pscustomobject]@{
    Id = $c.id; Category = $c.category; Status = $status; Ms = $ms
    Fails = ($fails -join "; "); Answer = $text
  }
}

$passed = @($rows | Where-Object { $_.Status -eq "PASS" }).Count
$total = $rows.Count
$avg = [math]::Round(($rows | Measure-Object Ms -Average).Average)

$md = @(
  "# Eval results",
  "",
  "- Endpoint: $BaseUrl",
  "- Date: $(Get-Date -Format 'yyyy-MM-dd HH:mm')",
  "- Passed: **$passed / $total**",
  "- Average latency: $avg ms",
  "",
  "| Case | Category | Result | ms | Detail |",
  "|---|---|---|---:|---|"
)
foreach ($r in $rows) {
  $md += "| $($r.Id) | $($r.Category) | $($r.Status) | $($r.Ms) | $($r.Fails) |"
}
$md += ""
$md += "## Answers"
foreach ($r in $rows) {
  $answer = ($r.Answer -replace "\r?\n", " ").Trim()
  if ($answer.Length -gt 400) { $answer = $answer.Substring(0, 400) + "..." }
  $md += ""
  $md += "**$($r.Id)** ($($r.Status)): $answer"
}
$md | Out-File $OutFile -Encoding UTF8

Write-Host ""
Write-Host ("Resultado: {0}/{1} | latencia promedio {2} ms | reporte en {3}" -f $passed, $total, $avg, $OutFile)
if ($passed -lt $total) { exit 1 }