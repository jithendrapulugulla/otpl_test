# Tail-Based Sampling Deep Dive

## What Is Tail-Based Sampling?

**Tail-based sampling** is a sampling decision made **AFTER a complete trace is available**, allowing the sampling engine to evaluate the entire trace outcome before deciding whether to keep or discard it.

---

## Head-Based vs Tail-Based Sampling

### Head-Based Sampling (Traditional)
```
Time: T0                              T1 (trace complete)
│                                     │
├─ Span starts                        │
│  └─ Sampling decision made HERE ← Error doesn't happen yet!
│     "Keep this trace" or "Drop it"
│     Decision has no information about trace outcome
│
└─ Span continues...error occurs
```

**Problem**: Sampling decision made before we know if trace will be successful or fail

### Tail-Based Sampling (This Project)
```
Time: T0        T0.5       T1 (trace complete)
│               │          │
├─ Spans        │          │
│  └─ More spans│          │
│     └─ Error  │          │
│        └─────────────────┤
│                          └─ Sampling decision made HERE ✓
│                             "This trace had an ERROR"
│                             "Keep 100%"
```

**Advantage**: Sampling decision knows complete outcome

---

## This Project's Sampling Strategy

### Policy 1: Error-First (Always Keep Errors)
```yaml
- name: error-traces
  type: status_code
  status_code:
    status_codes: [ERROR]
```

**Logic**:
- If trace contains any ERROR status spans
- Keep 100% of the trace
- All error information, stacktraces, logs preserved

**Benefit**: SRE/Platform engineers see every failure

### Policy 2: Probabilistic Success Sampling
```yaml
- name: success-traces-sample
  type: probabilistic
  probabilistic:
    sampling_percentage: 10
```

**Logic**:
- If trace is successful (no errors)
- Keep only 10% randomly
- 90% dropped to reduce storage/bandwidth

**Benefit**: 90% cost reduction while maintaining visibility

### Policy 3: Latency-Based (Keep Slow Traces)
```yaml
- name: longer-traces
  type: latency
  latency:
    threshold_ms: 1000
```

**Logic**:
- If trace duration > 1000ms
- Keep 100% (even if successful)
- Captures performance issues

**Benefit**: Performance regressions visible

---

## Sampling Decision Flow

```
Trace Completes
       │
       ▼
    Evaluate Policies
       │
       ├─ Check Policy 1: "error-traces"
       │  └─ status_code == ERROR?
       │     ├─ YES → KEEP ✅ [100%]
       │     └─ NO → Continue to next policy
       │
       ├─ Check Policy 2: "success-traces-sample"
       │  └─ Random < 10%?
       │     ├─ YES → KEEP ✅ [10%]
       │     └─ NO → Continue to next policy
       │
       └─ Check Policy 3: "longer-traces"
          └─ duration > 1000ms?
             ├─ YES → KEEP ✅ [100%]
             └─ NO → DROP ❌ [0%]
```

---

## Real-World Example Scenarios

### Scenario 1: Successful Request

```
GET /api/observability/success
  ├─ Start: T=0ms
  ├─ HTTP Instrumentation span
  │  ├─ status: OK
  │  └─ duration: 25ms
  └─ End: T=25ms

Sampling Decision:
  1. error-traces policy: NO (status is OK)
  2. success-traces-sample: Random = 5%
     └─ 5% < 10%? YES → KEEP ✅

Result: Trace sent to Jaeger (lucky 10%)
```

### Scenario 2: Error Request

```
GET /api/observability/error
  ├─ Start: T=0ms
  ├─ HTTP Instrumentation span
  │  ├─ status: ERROR
  │  ├─ exception: InvalidOperationException
  │  ├─ stacktrace: [full stack]
  │  └─ duration: 45ms
  └─ End: T=45ms

Sampling Decision:
  1. error-traces policy: YES (status is ERROR)
     └─ KEEP ✅ [100%]

Result: Trace sent to Jaeger (guaranteed)
```

### Scenario 3: Slow Request

```
GET /api/observability/slow
  ├─ Start: T=0ms
  ├─ HTTP Instrumentation span
  │  ├─ status: OK
  │  ├─ duration: 2000ms
  └─ End: T=2000ms

Sampling Decision:
  1. error-traces policy: NO (status is OK)
  2. success-traces-sample: Random = 75%
     └─ 75% < 10%? NO → Continue
  3. longer-traces policy: duration > 1000ms? YES
     └─ KEEP ✅ [100%]

Result: Trace sent to Jaeger (slow request kept)
```

---

## Data Volume Impact

### Without Tail-Based Sampling (100% sampling)
```
Success requests: 1000/min    100% kept → 1000 traces
Error requests:   10/min      100% kept →    10 traces
Slow requests:    50/min      100% kept →    50 traces
                                        ————————————
                          Total: 1060 traces/min
                          Storage: ~100 KB/min
                          Cost: $$$
```

### With Tail-Based Sampling (Error-First)
```
Success requests: 1000/min     10% kept →   100 traces
Error requests:   10/min      100% kept →    10 traces
Slow requests:    50/min      100% kept →    50 traces
                                        ————————————
                          Total: 160 traces/min
                          Storage: ~15 KB/min
                          Cost: $ (85% reduction!)
```

---

## How the Collector Implements This

### Step 1: Receive (OTLP Receiver)
```yaml
receivers:
  otlp:
    protocols:
      grpc:  # Port 4317
      http:  # Port 4318
```
Receives traces from .NET API

### Step 2: Buffer (Memory Limiter + Batch)
```yaml
processors:
  memory_limiter:
    limit_mib: 512
  batch:
    send_batch_size: 100
    timeout: 10s
```
Accumulates traces, prevents OOM

### Step 3: Evaluate (Tail Sampling)
```yaml
  tail_sampling:
    policies: [...]  # Evaluate complete trace
```
Waits for complete trace, evaluates policies

### Step 4: Export
```yaml
exporters:
  jaeger: ...    # Send kept traces
```
Only exports traces that passed sampling

---

## Key Metrics to Monitor

### Sampling Effectiveness

**What to measure**:
- `otel_sampler_traces_received` - Total traces received
- `otel_sampler_traces_sampled` - Traces kept
- `otel_sampler_traces_dropped` - Traces dropped

**Expected ratios** (in this setup):
- Success traces: 10% kept, 90% dropped
- Error traces: 100% kept
- Overall: ~10-15% kept (depending on error rate)

### Queue Depth

**Watch for**:
- `otel_tail_sampling_queue_depth` - Traces waiting evaluation
- If constantly high: Need more memory or batch adjustment

### Processor Latency

**Monitor**:
- `otel_processor_duration_milliseconds` - Time to evaluate
- Should be < 100ms per trace

---

## Tuning Tail-Based Sampling

### Scenario: Too Many Traces Kept

**Symptom**: Storage filling up, Jaeger slow

**Fix**: Lower success sampling percentage
```yaml
tail_sampling:
  policies:
    - name: success-traces-sample
      probabilistic:
        sampling_percentage: 5  # was 10
```

### Scenario: Missing Success Traces

**Symptom**: Can't debug normal requests

**Fix**: Increase success sampling percentage or add specific policy
```yaml
tail_sampling:
  policies:
    - name: slow-success-traces
      type: latency
      latency:
        threshold_ms: 500  # Keep successful requests > 500ms
    - name: success-sample
      probabilistic:
        sampling_percentage: 10
```

### Scenario: Memory Usage High

**Symptom**: Collector crashes or is slow

**Fix**: Adjust memory limiter
```yaml
memory_limiter:
  check_interval: 1s
  limit_mib: 256      # Lower limit
  spike_limit_mib: 64 # Lower spike allowance
```

### Scenario: Latency Policy Not Working

**Symptom**: Some slow traces still dropped

**Fix**: Check policy order (first match wins)
```yaml
tail_sampling:
  policies:
    - name: error-traces        # Check errors first
      type: status_code
      ...
    - name: longer-traces       # Then check latency
      type: latency
      ...
    - name: success-traces      # Finally probabilistic
      type: probabilistic
      ...
```

---

## Comparing Sampling Strategies

| Strategy | Decision Point | Error Visibility | Cost | Latency |
|----------|---|---|---|---|
| **No Sampling** | All | 100% | $$$ | High |
| **Head-Based (10%)** | Trace start | ~10% | $ | Medium |
| **Tail-Based Error-First** | Trace complete | 100% | $$ | Low |
| **This Project** | Trace complete | 100% errors + 10% success | $ | Low |

---

## Real-World Application

### Typical B2B SaaS (1000 RPS, 0.1% error rate)

```
Incoming traffic: 1000 req/sec
  ├─ 999 successful (10% sampled) → 100 traces/sec
  ├─ 1 error (100% sampled) → 1 trace/sec
  └─ Total: 101 traces/sec

Storage: 101 traces × 50KB/trace = 5.05 MB/sec
Per day: 5 MB/s × 86400s = 435 GB/day

WITH 100% sampling:
Storage: 1000 traces × 50KB = 50 MB/sec
Per day: 50 MB/s × 86400s = 4.35 TB/day

Savings: 90% (1000 - 101) / 1000 = 89.9%
```

### Benefits Realized
- ✅ All errors captured (100%)
- ✅ Statistical view of success (10%)
- ✅ 90% storage savings
- ✅ 90% network bandwidth savings
- ✅ 90% ingestion cost reduction
- ✅ Faster queries (10x less data)

---

## Best Practices

1. **Always Keep Errors**: 100% sampling on ERROR status
2. **Selective Success Sampling**: 5-20% probabilistic based on traffic
3. **Keep Anomalies**: Latency-based or status-code specific
4. **Monitor Sampling Ratio**: Ensure expected % actually kept
5. **Document Policies**: Comment why each policy exists
6. **Test Edge Cases**: What if error rate spikes?
7. **Review Regularly**: Adjust as traffic patterns change
8. **Alert on Sampling**: Monitor sampling effectiveness

---

## Debugging Sampling Issues

### Check Collector Config
```bash
docker-compose exec otel-collector cat /etc/otel-collector/otel-collector.yaml | grep -A 10 tail_sampling
```

### View Collector Metrics
```bash
curl http://localhost:8888/metrics | grep tail_sampling
```

### Check Jaeger for Expected Traces
```bash
curl 'http://localhost:16686/api/traces?service=observability-demo-api&limit=1000' | jq '.data | length'
```

### Generate Test Load and Check
```bash
# Generate 100 successful + 10 error requests
for i in {1..100}; do 
  curl http://localhost:8080/api/observability/success &
done
for i in {1..10}; do
  curl http://localhost:8080/api/observability/error &
done
wait

# Expected result: ~10 success traces + 10 error traces = ~20 total
# (10% of 100 success) + (100% of 10 error)
```

---

## Advanced: Custom Sampling Policies

The Collector supports multiple policy types:

- `status_code` - Keep based on gRPC/HTTP status
- `probabilistic` - Random percentage
- `latency` - Duration threshold
- `rate_limiting` - Max per second
- `string_attribute` - Value matching
- `num_traces` - Keep N traces total
- `span_count` - Based on span count
- `always_sample` - Keep everything
- `always_drop` - Drop everything

Example: Keep traces with specific attribute
```yaml
- name: important-users
  type: string_attribute
  string_attribute:
    key: "user.tier"
    values: ["premium", "enterprise"]
```

---

## Summary

**Tail-Based Sampling** in this project:
- ✅ Waits for complete trace before sampling decision
- ✅ Keeps 100% of error traces (error-first)
- ✅ Keeps 10% of successful traces (probabilistic)
- ✅ Keeps 100% of slow traces (latency-based)
- ✅ Reduces storage/network by 85-90%
- ✅ Maintains observability for debugging
- ✅ Essential for cost-effective observability at scale
