# Running the API Locally (Without Docker)

## ✅ Status: API Running

The .NET observability demo API is now running at **http://localhost:5000**

```
Listening on: http://localhost:5000
```

---

## 🔌 Testing the API Locally

### 1. Health Check
```powershell
curl http://localhost:5000/health
```

Response:
```json
{
  "status": "healthy"
}
```

### 2. Success Endpoint
```powershell
curl http://localhost:5000/api/observability/success
```

### 3. Error Endpoint
```powershell
curl http://localhost:5000/api/observability/error
```

### 4. Slow Endpoint
```powershell
curl http://localhost:5000/api/observability/slow
```

### 5. HTTP Call Endpoint
```powershell
curl http://localhost:5000/api/observability/http-call
```

---

## 🌍 Connecting to Remote Telemetry Backends

### Option A: Use Public Demo Instances

The API is configured to send telemetry to `http://otel-collector:4317` by default, but you can override this:

#### With Local Collector (Docker)
```powershell
# In the root directory, start just the backend services (without the API)
docker compose up -d otel-collector jaeger prometheus loki grafana
```

#### With Remote Collector
Set the environment variable before running:
```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT="http://your-remote-collector:4317"
cd c:\workspace\observability-demo\dotnet-api
dotnet run
```

### Option B: Use Grafana Cloud (Free Tier)

1. Sign up: https://grafana.com/auth/sign-up/create-account
2. Create a stack in Grafana Cloud
3. Get your OTLP endpoint (typically: `https://otlp-gateway-<region>.grafana.net/otlp`)
4. Set environment variables:

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT="https://otlp-gateway-<region>.grafana.net/otlp"
$env:OTEL_EXPORTER_OTLP_HEADERS="Authorization=Basic <base64-encoded-credentials>"
cd c:\workspace\observability-demo\dotnet-api
dotnet run
```

### Option C: Send to Jaeger Only (Direct)

```powershell
$env:OTEL_EXPORTER_OTLP_ENDPOINT="http://localhost:14250"
cd c:\workspace\observability-demo\dotnet-api
dotnet run
```

---

## 📊 Viewing Telemetry Without Backend

The API is generating telemetry even without a collector. To see what's being generated:

1. **Check Structured Logs** - The API logs everything to console as JSON
2. **Use the Console Output** - Watch for structured log entries with trace IDs

Example log output:
```json
{
  "@t": "2026-02-04T06:50:58.8750368Z",
  "@mt": "Processing successful request",
  "service.name": "observability-demo-api",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

---

## 🚀 Next Steps

### To get full visibility:

**Option 1: Setup local stack (fastest)**
```powershell
# Terminal 1: Start backend services
cd c:\workspace\observability-demo
docker compose up -d otel-collector jaeger prometheus loki grafana

# Terminal 2: Run the API
cd c:\workspace\observability-demo\dotnet-api
dotnet run

# Terminal 3: Generate traffic
bash ./generate-traffic.sh  # or use curl in a loop
```

**Option 2: Generate traffic to current API**
```powershell
# Generate some requests
for ($i = 1; $i -le 10; $i++) {
    Write-Host "Request $i"
    curl http://localhost:5000/api/observability/success
    Start-Sleep -Milliseconds 500
}
```

**Option 3: Use public Grafana Cloud**
- Sign up for free tier
- Configure OTLP endpoint
- Run API with proper credentials
- View dashboards in Grafana Cloud

---

## 📝 Configuration Reference

### Environment Variables
```powershell
# OTLP Collector Endpoint
$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://otel-collector:4317"

# For authentication (if needed)
$env:OTEL_EXPORTER_OTLP_HEADERS = "Authorization=Bearer <token>"

# Protocol (default: grpc)
$env:OTEL_EXPORTER_OTLP_PROTOCOL = "grpc"  # or "http/protobuf"
```

### API Configuration (Program.cs)
- **Service Name**: `observability-demo-api`
- **Service Version**: `1.0.0`
- **Environment**: `demo`
- **Team**: `platform`

---

## 🔧 Troubleshooting

### API won't start
```powershell
# Check if port 5000 is in use
netstat -ano | findstr :5000

# Kill the process if needed (replace PID)
taskkill /PID <PID> /F

# Try different port
$env:ASPNETCORE_URLS = "http://+:8080"
dotnet run
```

### Telemetry not being sent
- Check `OTEL_EXPORTER_OTLP_ENDPOINT` is correct
- Verify collector is accessible
- Check firewall rules
- Look for errors in console output (they'll be logged)

### Jaeger showing no traces
- Ensure collector is configured to export to Jaeger
- Check Jaeger service is running on port 16686
- Verify OTLP receiver is enabled in collector config

---

## 📚 Additional Resources

- [OpenTelemetry .NET Docs](https://opentelemetry.io/docs/instrumentation/net/)
- [Serilog Documentation](https://github.com/serilog/serilog/wiki)
- [OTEL Collector Configuration](https://opentelemetry.io/docs/collector/configuration/)
- [Jaeger UI](http://localhost:16686)
- [Prometheus UI](http://localhost:9090)
- [Grafana Dashboards](http://localhost:3000)
