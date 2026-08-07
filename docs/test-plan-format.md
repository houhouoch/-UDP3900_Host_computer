# Test-plan format

Plans are UTF-8 JSON documents with an explicit integer `formatVersion`. Version 1 supports:

- `Connect`
- `Write`
- `Query`
- `Delay`
- `WaitUntil`
- `RangeAssert`
- `Loop`
- `Marker`

Unknown future format versions are rejected with a clear error instead of being silently misread. Each step has a stable GUID so execution and reports can be traced to the plan definition. A canonical example is stored at `plans/demo-plan.json`.
