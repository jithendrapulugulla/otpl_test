#!/bin/bash

# Observability Demo - Traffic Generation Script
# This script generates various types of traffic to populate traces, metrics, and logs

set -e

API_BASE="http://localhost:8080/api/observability"
HEALTH_CHECK="http://localhost:8080/health"

echo "🚀 Starting observability demo traffic generation..."
echo "📊 Target: $API_BASE"
echo ""

# Function to make requests
make_request() {
    local endpoint=$1
    local name=$2
    local count=${3:-5}
    
    echo "📍 Testing: $name ($endpoint)"
    for i in $(seq 1 $count); do
        curl -s "$endpoint" > /dev/null
        echo "  ✓ Request $i/$count"
        sleep 0.5
    done
    echo ""
}

# Health check
echo "🏥 Checking API health..."
if curl -s "$HEALTH_CHECK" | grep -q "healthy"; then
    echo "✅ API is healthy"
    echo ""
else
    echo "❌ API is not responding"
    exit 1
fi

# Generate various traces
echo "📈 Generating success traces (will be sampled at 10%)..."
make_request "$API_BASE/success" "Success Endpoint" 10

echo "❌ Generating error traces (will be sampled at 100% - error-first)..."
make_request "$API_BASE/error" "Error Endpoint" 5

echo "🌐 Generating HTTP call traces..."
make_request "$API_BASE/http-call" "HTTP Call Endpoint" 3

echo "⏱️  Generating slow traces (>1s - will be sampled at 100% - latency policy)..."
make_request "$API_BASE/slow" "Slow Endpoint" 3

echo "🔗 Generating chained operation traces..."
make_request "$API_BASE/chain" "Chained Operations" 3

# Continuous load (optional)
echo ""
echo "🔄 Generating continuous load for 30 seconds..."
echo "   (Press Ctrl+C to stop)"
echo ""

end_time=$(($(date +%s) + 30))

while [ $(date +%s) -lt $end_time ]; do
    endpoint=$((RANDOM % 4))
    
    case $endpoint in
        0)
            curl -s "$API_BASE/success" > /dev/null 2>&1
            echo "✓ success"
            ;;
        1)
            curl -s "$API_BASE/slow" > /dev/null 2>&1
            echo "✓ slow"
            ;;
        2)
            curl -s "$API_BASE/http-call" > /dev/null 2>&1
            echo "✓ http-call"
            ;;
        3)
            curl -s "$API_BASE/error" > /dev/null 2>&1
            echo "✓ error"
            ;;
    esac
    
    sleep 0.5
done

echo ""
echo "✅ Traffic generation complete!"
echo ""
echo "📊 View your data at:"
echo "   🔍 Jaeger:     http://localhost:16686"
echo "   📈 Prometheus: http://localhost:9090"
echo "   📋 Grafana:    http://localhost:3000 (admin/admin)"
echo ""
echo "💡 Try searching for:"
echo "   - Service: observability-demo-api"
echo "   - Operation: ProcessSuccessRequest, ProcessErrorRequest, etc."
echo "   - Tag: error.triggered=true"
