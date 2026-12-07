# POST a sample crossover signal to the local LiveWire API (Phase 2).
# Compatible with Windows PowerShell 5.1 and PowerShell 7+.
$ErrorActionPreference = "Stop"

$BaseUrl = if ($env:LIVEWIRE_BASE_URL) { $env:LIVEWIRE_BASE_URL } else { "http://localhost:5241" }
$ApiKey = if ($env:LIVEWIRE_API_KEY) { $env:LIVEWIRE_API_KEY } else { "dev-test-key" }

$bar = (Get-Date).ToUniversalTime().AddMinutes(-2)
$barTime = $bar.ToString("yyyy-MM-ddTHH:mm:00Z")
$sentAt = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.fffZ")

$body = @{
    platform          = "NinjaTrader"
    symbol            = "ES 03-27"
    timeframe         = "1m"
    direction         = "bullish"
    price             = 6012.25
    ema20             = 6010.84
    ema50             = 6010.31
    barTimeUtc        = $barTime
    sentAtUtc         = $sentAt
    indicatorVersion  = "1.0.0"
} | ConvertTo-Json

Write-Host "POST $BaseUrl/api/v1/signals"

try {
    # -UseBasicParsing: required on Windows PowerShell 5.1 (no IE engine).
    # Do not use -SkipHttpErrorCheck (PowerShell 7+ only).
    $response = Invoke-WebRequest `
        -Uri "$BaseUrl/api/v1/signals" `
        -Method POST `
        -Headers @{ "X-Api-Key" = $ApiKey } `
        -ContentType "application/json" `
        -Body $body `
        -UseBasicParsing

    Write-Host "HTTP $([int]$response.StatusCode)"
    Write-Host $response.Content
}
catch {
    $webResponse = $_.Exception.Response
    if ($null -eq $webResponse) {
        throw
    }

    $statusCode = [int]$webResponse.StatusCode
    $stream = $webResponse.GetResponseStream()
    $reader = New-Object System.IO.StreamReader($stream)
    $content = $reader.ReadToEnd()
    $reader.Close()

    Write-Host "HTTP $statusCode"
    Write-Host $content
}
