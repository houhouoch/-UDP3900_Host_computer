# SCPI contract

The first product uses ASCII SCPI with `LF` termination.

| Command | Meaning | Simulator support |
| --- | --- | --- |
| `*IDN?` | Manufacturer, model, serial, firmware | Yes |
| `*RST` | Restore safe defaults | Yes |
| `SOUR:VOLT <value>` | Set voltage | Yes |
| `SOUR:CURR <value>` | Set current limit | Yes |
| `OUTP ON|OFF` | Control output | Yes |
| `MEAS:VOLT?` | Read voltage | Yes |
| `MEAS:CURR?` | Read current | Yes |
| `MEAS:POW?` | Read power | Yes |
| `SYST:ERR?` | Read error queue | Yes |

Transport timeouts and cancellation are mandatory. TCP uses `host:port` and defaults conceptually to port 5025. VISA uses the full NI resource string, for example `USB0::...::INSTR` or `GPIB0::5::INSTR`.
