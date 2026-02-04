#!/usr/bin/env pwsh

# Observability Demo - Local API Test Script
# Tests the API endpoints without Docker

$API_BASE = "http://localhost:8080/api/observability"
$HEALTH_CHECK = "http://localhost:8080/health"

Write-Host "🚀 Testing Observability Demo API (Local)" -ForegroundColor Green
Write-Host "📍 Base URL: $API_BASE"
Write-Host ""

# Function to test endpoints
function Test-Endpoint {
    param(
        [string]$endpoint,
        [string]$name
    )
    
    Write-Host "Testing: $name" -ForegroundColor Cyan
    try {
        $response = Invoke-WebRequest -Uri $endpoint -UseBasicParsing -ErrorAction Stop
        $content = $response.Content | ConvertFrom-Json
        
        Write-Host "  ✅ Status: $($response.StatusCode)"
        Write-Host "  📊 Response: $($content | ConvertTo-Json)" -ForegroundColor Yellow
        Write-Host ""
    }
    catch {
        Write-Host "  ❌ Error: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host ""
    }
}

# Health check
Write-Host "🏥 Health Check" -ForegroundColor Cyan
try {
    $health = Invoke-WebRequest -Uri $HEALTH_CHECK -UseBasicParsing
    if ($health.StatusCode -eq 200) {
        Write-Host "✅ API is healthy" -ForegroundColor Green
    }
}
catch {
    Write-Host "❌ API is not responding" -ForegroundColor Red
    exit 1
}

Write-Host ""

# Test endpoints
Test-Endpoint "$API_BASE/success" "Success Endpoint"
Test-Endpoint "$API_BASE/error" "Error Endpoint"
Test-Endpoint "$API_BASE/slow" "Slow Endpoint"
Test-Endpoint "$API_BASE/http-call" "HTTP Call Endpoint"

Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Cyan
Write-Host "✅ All tests completed!" -ForegroundColor Green
Write-Host ""
Write-Host "📊 Next Steps:" -ForegroundColor Yellow
Write-Host "  1. Check console logs above for trace IDs" 
Write-Host "  2. Set up backend stack (Jaeger, Prometheus, Loki, Grafana)"
Write-Host "  3. Configure OTLP collector to receive telemetry"
Write-Host ""
Write-Host "💡 To see telemetry backend setup:" -ForegroundColor Yellow
Write-Host "  cat LOCAL-SETUP.md"
