# Observability Demo - Quick Reference

## 🚀 Get Started in 3 Commands

```bash
cd observability-demo
docker-compose up --build
./generate-traffic.sh  # in another terminal
```

## 📍 Service URLs

| Service | URL | Credentials |
|---------|-----|-------------|
| **API** | http://localhost:8080 | N/A |
| **Jaeger UI** | http://localhost:16686 | N/A |
| **Prometheus** | http://localhost:9090 | N/A |
| **Grafana** | http://localhost:3000 | admin/admin |
| **Collector OTLP gRPC** | localhost:4317 | Internal |
| **Collector OTLP HTTP** | localhost:4318 | Internal |
| **Loki API** | localhost:3100 | Internal |

## 🔗 Trace Correlation

**Flow**:
1. API generates trace with `trace_id` and `span_id`
2. Trace sent to Collector via OTLP
3. Collector tail-samples based on policy
4. Traces exported to Jaeger
5. Logs exported to Loki (includes trace_id)
6. Metrics exported to Prometheus

**Correlation in Grafana**:
- Loki log with `trace_id` field
- Click trace_id → Jaeger shows full trace
- Jaeger span duration → Prometheus metrics query
- Correlate logs/metrics/traces in single view

## 📊 Sampling Policies

| Policy | Rule | Sample Rate |
|--------|------|------------|
| Error Traces | `status_code=ERROR` | **100%** |
| Success Traces | Random | **10%** |
| Slow Traces | `duration > 1000ms` | **100%** |

**Result**: 100% error visibility + 90% success load reduction

## 🧪 Test Endpoints

```bash
# Success (10% sampled)
curl http://localhost:8080/api/observability/success

# Error (100% sampled)
curl http://localhost:8080/api/observability/error

# Slow (100% sampled, >1s)
curl http://localhost:8080/api/observability/slow

# HTTP Call
curl http://localhost:8080/api/observability/http-call

# Chained Spans
curl http://localhost:8080/api/observability/chain

# Health
curl http://localhost:8080/health
```

## 🔍 Find Your Data

### Jaeger
1. Select service: `observability-demo-api`
2. Look for operations: `ProcessSuccessRequest`, `ProcessErrorRequest`, etc.
3. Filter by tags:
   - `error.triggered=true` → error traces
   - `request.type=slow` → slow operations
   - `http.status_code=500` → failures

### Prometheus Queries
```promql
# Request rate (RPS)
rate(otel_http_server_request_duration_count[5m])

# P95 latency
histogram_quantile(0.95, rate(otel_http_server_request_duration_bucket[5m]))

# Error rate
rate(otel_http_server_request_duration_count{http_status_code="500"}[5m])

# Request by route
rate(otel_http_server_request_duration_count[5m]) by (http_route)
```

### Loki Queries (in Grafana)
```logql
# All logs
{service_name="observability-demo-api"}

# Errors only
{service_name="observability-demo-api"} | json | level="Error"

# By trace
{trace_id="<paste-trace-id-here>"}

# Info logs
{service_name="observability-demo-api"} | json | level="Information"
```

## 📝 Key Architecture Points

### .NET API (Program.cs)
- Serilog structured logging with JSON output
- OpenTelemetry SDK initialization
- ASP.NET Core instrumentation
- HTTP client instrumentation
- OTLP gRPC export to Collector
- NO client-side sampling (collector handles it)

### OpenTelemetry Collector (otel-collector.yaml)
```yaml
receivers:   [OTLP gRPC + HTTP from API]
    ↓
processors:  [Memory Limiter, Tail-Sampling, Batch]
    ↓
exporters:   [Jaeger, Prometheus, Loki]
```

### Tail-Based Sampling
- **Decision point**: AFTER trace completes
- **Advantage**: Can see if error occurred
- **Policies**: Error-first + 10% success + latency-based
- **Result**: Keep all errors, sample success, keep slow requests

### Grafana Correlation
- Datasources: Prometheus + Loki + Jaeger
- Trace ID field in logs links to Jaeger
- Jaeger spans link back to Loki logs
- View metrics/logs/traces from single pane

## 🛠️ Common Operations

### View Collector Metrics
```bash
curl http://localhost:8888/metrics | grep otel
```

### Restart API Only
```bash
docker-compose restart dotnet-api
```

### Restart Collector (affects sampling)
```bash
docker-compose restart otel-collector
```

### Check Log Output
```bash
docker-compose logs -f dotnet-api
docker-compose logs -f otel-collector
```

### Clean All Data
```bash
docker-compose down -v
```

### Check if Services Healthy
```bash
curl http://localhost:8080/health
curl http://localhost:16686/api/services
curl http://localhost:9090/-/healthy
curl http://localhost:3100/ready
```

## 📚 Semantic Conventions

All spans include:
- `service.name` = `observability-demo-api`
- `service.version` = `1.0.0`
- `environment` = `demo`
- `team` = `platform`

HTTP spans include:
- `http.method` (GET, POST, etc.)
- `http.route` (/api/observability/*)
- `http.status_code` (200, 500, etc.)

Error spans include:
- `exception.type`
- `exception.message`
- `exception.stacktrace`

## ⚙️ Performance Tuning

### Reduce Resource Usage
Edit `otel-collector.yaml`:
```yaml
memory_limiter:
  limit_mib: 256      # was 512
  spike_limit_mib: 64 # was 128
```

### Reduce Success Trace Volume
Edit `otel-collector.yaml`:
```yaml
probabilistic:
  sampling_percentage: 5  # was 10
```

### Increase Batch Size
Edit `otel-collector.yaml`:
```yaml
batch:
  send_batch_size: 200  # was 100
  timeout: 15s          # was 10s
```

## 🚨 Troubleshooting

| Issue | Check | Fix |
|-------|-------|-----|
| No traces in Jaeger | `docker-compose logs otel-collector` | Restart: `docker-compose restart otel-collector` |
| No metrics | Check Prometheus targets: `http://localhost:9090/targets` | Ensure collector metrics endpoint exposed |
| No logs | Check Loki: `curl http://localhost:3100/ready` | Verify Loki is running |
| High memory | Check `docker stats` | Lower `memory_limiter` in collector config |
| API not responding | `curl http://localhost:8080/health` | Check logs: `docker-compose logs dotnet-api` |

## 📖 Documentation Links

- [OpenTelemetry .NET Docs](https://opentelemetry.io/docs/instrumentation/net/)
- [Tail-Based Sampling](https://github.com/open-telemetry/opentelemetry-collector-contrib/blob/main/processor/tailsamplingprocessor/README.md)
- [Jaeger Architecture](https://www.jaegertracing.io/docs/latest/architecture/)
- [Prometheus Querying](https://prometheus.io/docs/prometheus/latest/querying/basics/)
- [Loki LogQL](https://grafana.com/docs/loki/latest/logql/)
- [Grafana Correlations](https://grafana.com/docs/grafana/latest/datasources/manage-datasources/#correlation)

## 💡 What You're Seeing

When you generate traffic:
1. API receives HTTP request
2. ASP.NET Core instrumentation creates root span
3. Controller method creates nested spans
4. Serilog logs include trace_id + span_id
5. Entire trace buffered in collector
6. Tail-sampling policy evaluates trace outcome
7. If ERROR: exported to Jaeger immediately
8. If SUCCESS: random 10% exported to Jaeger
9. Metrics exported continuously
10. Logs exported batched to Loki
11. Grafana queries all three sources with correlations

---

**Start here**: Run `docker-compose up --build`, then `./generate-traffic.sh`, then visit Jaeger at http://localhost:16686 🎉
