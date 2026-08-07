# Industrial UI guidelines

- Use the dark graphite shell, green operational accent, amber warning and red fault colors defined in `App.axaml`.
- Keep the operator view limited to connection, current step, progress, PASS/FAIL and safe stop.
- Put manual SCPI and plan editing only in engineer or administrator mode.
- Never block the UI thread with instrument I/O or report generation.
- Chart refresh is capped at 10 Hz and its in-memory buffer at 10,000 points.
- Keep all layout and styling in XAML so VS Code, Avalonia preview and AI tools can inspect it.
- Use clear units next to every engineering value and never infer units only from color.
