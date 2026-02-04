# Observability Demo: Complete End-to-End OpenTelemetry Project

A production-grade .NET 8 Web API demonstrating complete observability with OpenTelemetry, Jaeger, Prometheus, Loki, and Grafana.

## Quick Start

```bash
# 1. Clone/enter project directory
cd observability-demo

# 2. Start all services
docker-compose up --build

# 3. Generate traffic (in another terminal)
./generate-traffic.sh

# 4. View dashboards
- Grafana:    http://localhost:3000 (admin/admin)
- Jaeger:     http://localhost:16686
- Prometheus: http://localhost:9090
- API:        http://localhost:8080
```

---

## Architecture Overview

```
┌─────────────────┐
│   .NET 8 API    │
│  with OpenTel   │
│   Serilog       │
└────────┬────────┘
         │ OTLP (gRPC)
         ▼
┌──────────────────────────────────┐
│  OpenTelemetry Collector         │
│  ├─ Receivers: OTLP (gRPC+HTTP) │
│  ├─ Processors:                  │
│  │  ├─ Memory Limiter            │
│  │  ├─ Tail-Sampling (ERROR+10%) │
│  │  └─ Batch                     │
│  └─ Exporters:                   │
│     ├─→ Jaeger (traces)          │
│     ├─→ Prometheus (metrics)     │
│     └─→ Loki (logs)              │
└──────────────────────────────────┘
    ▲          ▲          ▲
    │          │          │
┌──────┐  ┌────────┐  ┌──────┐
│Jaeger│  │Prometheus│  │Loki │
└──────┘  └────────┘  └──────┘
    ▲          ▲          ▲
    └──────────┴──────────┘
            ▼
       ┌─────────┐
       │ Grafana │
       └─────────┘
```

---

## Project Structure

```
observability-demo/
├── dotnet-api/
│   ├── Program.cs                 # OpenTelemetry + Serilog setup
│   ├── Controllers/
│   │   └── ObservabilityController.cs  # Demo endpoints
│   ├── ObservabilityDemo.csproj   # .NET 8 project file
│   └── Dockerfile                 # Multi-stage build
│
├── otel-collector-config/
│   └── otel-collector.yaml        # Collector config with tail-sampling
│
├── prometheus-config/
│   └── prometheus.yaml            # Prometheus scrape config
│
├── grafana-config/
│   └── provisioning/
│       └── datasources/
│           └── datasources.yaml   # Datasource provisioning
│
├── docker-compose.yaml            # Complete stack orchestration
├── generate-traffic.sh            # Load generation script
├── README.md                       # This file
└── .gitignore
```

---

## API Endpoints

### 1. `/api/observability/success` (GET)
- ✅ Generates a successful trace
- Sampled: 10% (probabilistic)
- Tags: `request.type=success`

### 2. `/api/observability/error` (GET)
- ❌ Generates an error trace with exception
- Sampled: 100% (error-first sampling)
- Includes exception recording and log correlation
- Status: 500 Internal Server Error

### 3. `/api/observability/http-call` (GET)
- 🌐 Makes an HTTP call to httpbin.org
- Generates HTTP client instrumentation
- Tags: `external.api=httpbin.org`

### 4. `/api/observability/slow` (GET)
- ⏱️ Slow operation (2 second delay)
- Sampled: 100% (latency-based sampling >1s)
- Tags: `duration.ms=2000`

### 5. `/api/observability/chain` (GET)
- 🔗 Three chained operations
- Creates span hierarchy
- Demonstrates child span relationships

### 6. `/health` (GET)
- 🏥 Health check (not instrumented)
- Returns `{"status":"healthy"}`

---

## Tail-Based Sampling Strategy

### How It Works in This Setup

The OpenTelemetry Collector uses **tail-based sampling** to make intelligent decisions about which traces to keep:

```yaml
tail_sampling:
  policies:
    - name: error-traces
      type: status_code
      status_codes: [ERROR]           # Always keep ERROR traces
    
    - name: success-traces-sample
      type: probabilistic
      sampling_percentage: 10          # Keep 10% of successful traces
    
    - name: longer-traces
      type: latency
      threshold_ms: 1000               # Keep all traces > 1 second
```

### Sampling Logic

1. **ERROR Traces**: 100% kept (policy: `error-traces`)
   - Ensures all errors are captured for debugging
   - Critical for SRE/Platform teams

2. **Successful Traces**: 10% kept (policy: `success-traces-sample`)
   - Reduces storage/ingestion load
   - Provides statistical visibility into normal operations

3. **Long-Running Traces**: 100% kept (policy: `longer-traces`)
   - Captures potential performance bottlenecks
   - Threshold: 1000ms

### Why Tail-Based (Not Head-Based)?

- **Head-based**: Decision made when trace starts → decisions without knowing if error will occur
- **Tail-based**: Decision made when trace completes → knows entire trace outcome
- **Result**: Error-first sampling works because we wait for the complete trace

### Impact on Data

- **Error rate**: 100% captured → accurate SLO tracking
- **Success traffic**: 90% dropped → 90% less disk/network
- **Performance issues**: 100% captured → latency anomalies detected

---

## OpenTelemetry Configuration Details

### Program.cs Setup

**Resource Definition**:
```csharp
ResourceBuilder.CreateDefault()
    .AddService(serviceName, serviceVersion)
    .AddAttributes(new Dictionary<string, object>
    {
        { "environment", "demo" },
        { "team", "platform" }
    })
```

**Tracing**:
- ASP.NET Core instrumentation (request/response)
- HTTP client instrumentation (outbound calls)
- Exception recording enabled
- Health check excluded from instrumentation

**Metrics**:
- ASP.NET Core metrics (request count, duration, etc.)
- HTTP client metrics

**Logging**:
- Serilog structured logging
- JSON formatting
- Trace ID and Span ID correlation
- Exported via OTLP to Collector

### Semantic Conventions Applied

All spans tagged with:
- `http.method` - HTTP method (GET, POST, etc.)
- `http.route` - Route pattern
- `http.status_code` - Response status
- `service.name` - Service identifier
- `exception.*` - Exception details (type, message, stacktrace)

---

## Generating Traffic

### Option 1: Automated Script

```bash
chmod +x generate-traffic.sh
./generate-traffic.sh
```

### Option 2: Manual cURL

```bash
# Success trace (10% sampled)
curl http://localhost:8080/api/observability/success

# Error trace (100% sampled)
curl http://localhost:8080/api/observability/error

# HTTP call trace
curl http://localhost:8080/api/observability/http-call

# Slow trace (100% sampled, >1s)
curl http://localhost:8080/api/observability/slow

# Chained trace
curl http://localhost:8080/api/observability/chain

# Health check
curl http://localhost:8080/health
```

### Option 3: Load Testing

```bash
# With ab (Apache Bench)
ab -n 100 -c 10 http://localhost:8080/api/observability/success

# With wrk (if installed)
wrk -t4 -c100 -d30s http://localhost:8080/api/observability/success
```

---

## Viewing Data

### Jaeger (Traces)

1. Open http://localhost:16686
2. Select service: `observability-demo-api`
3. View:
   - Trace list (filtered by sampling policies)
   - Full trace waterfall (spans hierarchy)
   - Span details (tags, events, logs)
   - Exception information and stacktraces

**Key Features**:
- Error traces highlighted in red
- Latency breakdown per span
- Service dependency map
- Log correlation

### Prometheus (Metrics)

1. Open http://localhost:9090
2. Query examples:

```promql
# Request rate
rate(otel_http_server_request_duration_count[5m])

# Request duration (p95)
histogram_quantile(0.95, rate(otel_http_server_request_duration_bucket[5m]))

# Error rate
rate(otel_http_server_request_duration_count{http_status_code="500"}[5m])

# HTTP client calls
rate(otel_http_client_request_duration_count[5m])
```

### Loki (Logs)

1. Open Grafana: http://localhost:3000
2. Explore → Loki
3. Query examples (LogQL):

```logql
# All logs from service
{service_name="observability-demo-api"}

# Error logs only
{service_name="observability-demo-api"} | json | level="Error"

# Logs with specific trace
{trace_id="<trace-id>"}

# Request logs
{service_name="observability-demo-api"} | json | level="Information"
```

### Grafana (Dashboard)

1. Open http://localhost:3000 (admin/admin)
2. Explore section shows:
   - Prometheus metrics
   - Loki logs with trace correlation
   - Jaeger traces
3. Correlation features:
   - Click trace ID in log → jumps to Jaeger
   - Click external link in Jaeger → shows related logs

---

## Building and Running

### Prerequisites

- Docker and Docker Compose
- Or: .NET 8 SDK (if running without Docker)

### Option 1: Docker Compose (Recommended)

```bash
# Build and start
docker-compose up --build

# View logs
docker-compose logs -f

# Stop services
docker-compose down

# Clean everything
docker-compose down -v
```

### Option 2: Manual Build (.NET SDK Required)

```bash
# Build .NET API
cd dotnet-api
dotnet build

# Run (requires collector running separately)
dotnet run
```

---

## Troubleshooting

### Traces not appearing in Jaeger

**Check**:
1. API is running: `curl http://localhost:8080/health`
2. Collector logs: `docker-compose logs otel-collector`
3. API logs for OTLP errors: `docker-compose logs dotnet-api`
4. Collector has Jaeger endpoint reachable: `docker-compose exec otel-collector ping jaeger`

**Fix**:
```bash
# Restart collector
docker-compose restart otel-collector

# Regenerate traffic
curl http://localhost:8080/api/observability/success
```

### Metrics not in Prometheus

**Check**:
1. Collector Prometheus endpoint: `curl http://localhost:8888/metrics`
2. Prometheus scrape config: http://localhost:9090/config
3. Target status: http://localhost:9090/targets

### Logs not in Loki

**Check**:
1. Loki is running: `docker-compose exec loki loki --version`
2. Test push: 
```bash
curl -X POST http://localhost:3100/loki/api/v1/push \
  -H "Content-Type: application/json" \
  -d '{"streams":[{"stream":{"test":"demo"},"values":[["'$(date +%s%N)'","test"]]}]}'
```

### High memory usage

**Tune** memory_limiter in `otel-collector.yaml`:
```yaml
memory_limiter:
  check_interval: 1s
  limit_mib: 256      # Lower limit
  spike_limit_mib: 64 # Lower spike
```

---

## Performance Tuning

### Batch Processor

Tune batch processor in collector config:
```yaml
batch:
  send_batch_size: 100    # Lower = more frequent sends
  timeout: 10s            # Higher = wait longer for batches
```

### Memory Limiter

For resource-constrained environments:
```yaml
memory_limiter:
  check_interval: 1s
  limit_mib: 256
  spike_limit_mib: 64
```

### Sampling Rate

Adjust in collector tail_sampling:
```yaml
sampling_percentage: 5  # 5% of successful traces
```

---

## Semantic Conventions Used

| Tag | Value | When |
|-----|-------|------|
| `service.name` | `observability-demo-api` | All spans |
| `http.method` | GET, POST, etc. | HTTP requests |
| `http.route` | `/api/observability/*` | HTTP requests |
| `http.status_code` | 200, 500, etc. | HTTP responses |
| `request.type` | success/error/slow/etc. | Custom controller tags |
| `exception.type` | Exception class name | On errors |
| `exception.message` | Error message | On errors |
| `error.triggered` | true | When error endpoint hit |

---

## Production Considerations

1. **Sampling Strategy**: Keep error-first, adjust success % based on traffic
2. **Storage**: Prometheus/Loki need disk space; use retention policies
3. **Network**: OTLP can consume significant bandwidth; batch sizing critical
4. **Alerting**: Set up alerts in Prometheus for errors/latency
5. **Security**: 
   - Use TLS for OTLP in production
   - Secure Grafana with strong passwords
   - Restrict collector access with network policies

---

## Files Manifest

| File | Purpose |
|------|---------|
| `dotnet-api/Program.cs` | OpenTelemetry setup, Serilog config |
| `dotnet-api/Controllers/ObservabilityController.cs` | Demo API endpoints |
| `dotnet-api/ObservabilityDemo.csproj` | .NET 8 project with OTel packages |
| `dotnet-api/Dockerfile` | Multi-stage Docker build |
| `otel-collector-config/otel-collector.yaml` | Collector pipelines + tail-sampling |
| `prometheus-config/prometheus.yaml` | Prometheus scrape targets |
| `grafana-config/provisioning/datasources/datasources.yaml` | Datasource config + trace linking |
| `docker-compose.yaml` | Complete infrastructure stack |

---

## Key Features Demonstrated

✅ OpenTelemetry instrumentation for .NET 8
✅ Tail-based sampling with error-first strategy
✅ Structured logging with Serilog + JSON
✅ Trace-log correlation (trace_id in logs)
✅ OTLP gRPC export
✅ Jaeger distributed tracing
✅ Prometheus metrics collection
✅ Loki log aggregation
✅ Grafana multi-signal dashboard
✅ HTTP client instrumentation
✅ Exception recording
✅ Custom activity spans
✅ Production-ready Dockerfile
✅ Docker Compose orchestration

---

## Next Steps

1. **Explore sampling**: Modify `otel-collector.yaml` tail_sampling policies
2. **Add custom metrics**: Use `System.Diagnostics.Metrics` in API
3. **Test in high load**: Use load generation tools
4. **Add APM dashboards**: Create custom Grafana dashboards
5. **Deploy to Kubernetes**: Use OpenTelemetry Operator
6. **Integrate alerts**: Set up Prometheus alerting rules

---

## Support & Resources

- [OpenTelemetry .NET](https://github.com/open-telemetry/opentelemetry-dotnet)
- [OpenTelemetry Collector](https://github.com/open-telemetry/opentelemetry-collector)
- [Jaeger Documentation](https://www.jaegertracing.io/docs/)
- [Prometheus Documentation](https://prometheus.io/docs/)
- [Grafana Documentation](https://grafana.com/docs/grafana/)
- [Loki Documentation](https://grafana.com/docs/loki/)
