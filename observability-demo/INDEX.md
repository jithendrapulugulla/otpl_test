# 📑 Observability Demo - File Index & Navigation Guide

## 🎯 START HERE

**New to this project?** Start with these in order:

1. **[START-HERE.md](START-HERE.md)** ← Read this first (5 min read)
   - Quick overview
   - Architecture at a glance
   - Getting started in 3 steps

2. **[README.md](README.md)** ← Then this (15 min read)
   - Comprehensive guide
   - All features explained
   - Troubleshooting section

3. **[QUICKREF.md](QUICKREF.md)** ← Keep this handy
   - Command reference
   - Service URLs
   - Common queries
   - Troubleshooting table

---

## 📚 Documentation Map

### Quick References
| Document | Purpose | Read Time |
|----------|---------|-----------|
| **START-HERE.md** | Project overview | 5 min |
| **QUICKREF.md** | Command reference | 5 min |
| **PROJECT-DELIVERY.md** | Delivery summary | 5 min |

### Comprehensive Guides
| Document | Purpose | Read Time |
|----------|---------|-----------|
| **README.md** | Full guide with architecture | 15 min |
| **IMPLEMENTATION.md** | Technical details | 10 min |
| **TAIL-SAMPLING-EXPLAINED.md** | Sampling deep dive | 15 min |

### Checklists & Scripts
| Document | Purpose | |
|----------|---------|---|
| **COMPLETION-CHECKLIST.md** | Verification of requirements | ✓ All met |
| **COMMANDS.sh** | Command reference script | Executable |

---

## 🗂️ File Organization

### Code Files
```
dotnet-api/
├── Program.cs                    OpenTelemetry + Serilog setup
├── Controllers/
│   └── ObservabilityController.cs 5 demo endpoints
├── ObservabilityDemo.csproj      NuGet packages
└── Dockerfile                     Multi-stage build
```

### Configuration Files
```
otel-collector-config/
└── otel-collector.yaml           Collector pipelines + sampling

prometheus-config/
└── prometheus.yaml               Prometheus scrape config

grafana-config/provisioning/datasources/
└── datasources.yaml              Grafana provisioning
```

### Infrastructure Files
```
docker-compose.yaml               7 services orchestrated
generate-traffic.sh               Load generation script
```

### Documentation Files
```
START-HERE.md                     ← Start here
README.md                         ← Full guide
QUICKREF.md                       ← Keep handy
IMPLEMENTATION.md                 ← Deep technical
TAIL-SAMPLING-EXPLAINED.md        ← Sampling details
COMPLETION-CHECKLIST.md           ← Verification
PROJECT-DELIVERY.md               ← Delivery summary
INDEX.md                          ← This file
```

### Support Files
```
.gitignore                        Version control
COMMANDS.sh                       Command reference
```

---

## 🚀 Quick Navigation by Task

### "I want to RUN the project"
1. Read: **START-HERE.md** (5 min)
2. Run: `docker-compose up --build`
3. Generate: `./generate-traffic.sh`
4. Visit: `http://localhost:3000`

### "I want to UNDERSTAND the sampling"
1. Read: **QUICKREF.md** - Sampling section (2 min)
2. Read: **README.md** - Sampling section (5 min)
3. Deep dive: **TAIL-SAMPLING-EXPLAINED.md** (15 min)

### "I want to TROUBLESHOOT an issue"
1. Check: **QUICKREF.md** - Troubleshooting table
2. Check: **README.md** - Troubleshooting section
3. Run: Commands from **COMMANDS.sh**

### "I want to LEARN the architecture"
1. Read: **START-HERE.md** - Architecture section
2. Read: **IMPLEMENTATION.md** - Full details
3. Explore: Code in `dotnet-api/Program.cs`

### "I want to VERIFY completion"
1. Check: **COMPLETION-CHECKLIST.md**
2. All items are ✅ checked

### "I want to MODIFY configuration"
1. Read: **README.md** - Performance Tuning section
2. Edit: `otel-collector-config/otel-collector.yaml`
3. Restart: `docker-compose restart otel-collector`

### "I want to VIEW my data"
1. Traces: **README.md** - "Viewing Data" section
2. Metrics: **QUICKREF.md** - Prometheus Queries
3. Logs: **QUICKREF.md** - Loki Queries
4. Dashboard: **README.md** - Grafana section

---

## 📊 Services & URLs

### Access Points
```
Grafana:       http://localhost:3000 (admin/admin) ← Start here
Jaeger:        http://localhost:16686              ← View traces
Prometheus:    http://localhost:9090               ← View metrics
API:           http://localhost:8080               ← Test endpoints
Health:        http://localhost:8080/health        ← Status check
```

### Internal Services
```
Collector:     localhost:4317 (OTLP gRPC)
Collector:     localhost:4318 (OTLP HTTP)
Collector:     localhost:8888 (Prometheus metrics)
Loki:          localhost:3100 (Log storage)
```

---

## 🧪 Test Endpoints

### Direct Testing
```bash
# Success (10% sampled)
curl http://localhost:8080/api/observability/success

# Error (100% sampled)
curl http://localhost:8080/api/observability/error

# Slow (100% sampled, >1s)
curl http://localhost:8080/api/observability/slow

# HTTP Call (10% sampled)
curl http://localhost:8080/api/observability/http-call

# Chain (10% sampled)
curl http://localhost:8080/api/observability/chain

# Health (not instrumented)
curl http://localhost:8080/health
```

### Automated Testing
```bash
./generate-traffic.sh     # Full test suite
```

---

## 📋 Key Concepts

### Tail-Based Sampling
See: **TAIL-SAMPLING-EXPLAINED.md** or **QUICKREF.md**

**TL;DR**: Decision made AFTER trace completes
- Errors: 100% kept
- Success: 10% kept
- Slow (>1s): 100% kept

### Semantic Conventions
See: **README.md** - Semantic Conventions section

**TL;DR**: Standardized tag names across all services
- http.method, http.route, http.status_code
- service.name, service.version
- exception.type, exception.message

### Trace Correlation
See: **README.md** - Grafana Requirements section

**TL;DR**: Same trace_id across logs/traces/metrics
- Click trace_id in log → jumps to Jaeger trace
- See related logs from trace details
- View metrics during trace window

### OpenTelemetry Pipeline
See: **IMPLEMENTATION.md** - Architecture section

**TL;DR**: API → Collector → Backend
- Receiver: OTLP (gRPC + HTTP)
- Processor: Memory limit, batch, tail-sample
- Exporter: Jaeger, Prometheus, Loki

---

## 🛠️ Common Commands

See **COMMANDS.sh** for full reference, or run it:
```bash
bash COMMANDS.sh
```

### Essential Commands
```bash
# Start
docker-compose up --build

# Generate traffic
./generate-traffic.sh

# Stop
docker-compose down

# View logs
docker-compose logs -f

# Health check
curl http://localhost:8080/health
```

---

## 📈 Monitoring Queries

### Prometheus
See **QUICKREF.md** - Prometheus Queries

```promql
rate(otel_http_server_request_duration_count[5m])
histogram_quantile(0.95, rate(otel_http_server_request_duration_bucket[5m]))
```

### Loki
See **QUICKREF.md** - Loki Queries

```logql
{service_name="observability-demo-api"}
{service_name="observability-demo-api"} | json | level="Error"
```

---

## 🔍 Finding Information

### By Topic

**OpenTelemetry Setup**
- Code: `dotnet-api/Program.cs`
- Guide: **README.md** - OpenTelemetry Configuration
- Checklist: **COMPLETION-CHECKLIST.md** - OpenTelemetry section

**Sampling**
- Quick: **QUICKREF.md** - Sampling Policies table
- Detailed: **TAIL-SAMPLING-EXPLAINED.md** (entire file)
- Config: `otel-collector-config/otel-collector.yaml`

**API Endpoints**
- Code: `dotnet-api/Controllers/ObservabilityController.cs`
- Guide: **README.md** - API Endpoints section
- Test: **QUICKREF.md** - Test Endpoints

**Correlation**
- Config: `grafana-config/provisioning/datasources/datasources.yaml`
- Guide: **README.md** - Viewing Data section
- Details: **IMPLEMENTATION.md** - Correlation Features

**Troubleshooting**
- Quick table: **QUICKREF.md** - Troubleshooting
- Detailed: **README.md** - Troubleshooting section
- Commands: **COMMANDS.sh** - Debugging section

### By Document

**START-HERE.md**
- Project overview
- Quick start
- Architecture diagram
- File summary

**README.md**
- Comprehensive reference
- All features
- Troubleshooting
- Performance tuning
- Production considerations

**QUICKREF.md**
- Command reference
- Service URLs
- Test endpoints
- Prometheus queries
- Loki queries
- Troubleshooting table

**IMPLEMENTATION.md**
- Architecture details
- Data flow examples
- Learning points
- Production readiness
- Next steps

**TAIL-SAMPLING-EXPLAINED.md**
- Sampling theory
- Real-world examples
- Debugging tips
- Advanced policies
- Tuning guidance

**COMPLETION-CHECKLIST.md**
- Requirement verification
- All features listed
- Status for each item

---

## 🎓 Learning Path

### Beginner (30 min)
1. Read: **START-HERE.md** (5 min)
2. Read: **QUICKREF.md** - Overview (5 min)
3. Run: `docker-compose up --build` (10 min)
4. Run: `./generate-traffic.sh` (5 min)
5. Explore: http://localhost:3000 (5 min)

### Intermediate (1 hour)
1. Read: **README.md** (15 min)
2. Read: **QUICKREF.md** - Full (10 min)
3. Explore: Code in `dotnet-api/Program.cs` (10 min)
4. Explore: Config in `otel-collector-config/otel-collector.yaml` (10 min)
5. Test: Different queries in Prometheus/Loki/Jaeger (15 min)

### Advanced (2 hours)
1. Read: **IMPLEMENTATION.md** (15 min)
2. Read: **TAIL-SAMPLING-EXPLAINED.md** (20 min)
3. Study: Code in `dotnet-api/Controllers/ObservabilityController.cs` (15 min)
4. Modify: `otel-collector-config/otel-collector.yaml` (15 min)
5. Create: Custom dashboard in Grafana (15 min)

---

## ✅ Verification Checklist

Before claiming success:

- [ ] `docker-compose up --build` completes
- [ ] All 7 services show "healthy" in `docker-compose ps`
- [ ] `curl http://localhost:8080/health` returns 200
- [ ] `./generate-traffic.sh` runs without errors
- [ ] Jaeger shows service "observability-demo-api"
- [ ] Prometheus shows metrics from otel-collector
- [ ] Grafana shows 3 datasources configured
- [ ] Can click trace_id in Loki log to jump to Jaeger
- [ ] Read **COMPLETION-CHECKLIST.md** and all items are ✅

---

## 📞 What to Do Now

1. **Just arrived?** → Read **START-HERE.md**
2. **Ready to run?** → Run `docker-compose up --build`
3. **Need commands?** → See **QUICKREF.md**
4. **Want to learn?** → Read **README.md**
5. **Deep dive?** → Read **IMPLEMENTATION.md** + **TAIL-SAMPLING-EXPLAINED.md**
6. **Troubleshooting?** → See **README.md** or **QUICKREF.md**
7. **Verify complete?** → Check **COMPLETION-CHECKLIST.md**

---

## 🎉 You're All Set!

Everything you need is here:
- ✅ Complete code
- ✅ Complete configuration
- ✅ Complete documentation
- ✅ Complete examples
- ✅ Complete instructions

**Next step: `docker-compose up --build`** 🚀

---

*Navigation Guide - Use this when you need to find something specific*
*Last Updated: 2026-02-04*
