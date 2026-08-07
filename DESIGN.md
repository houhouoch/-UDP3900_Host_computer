# PVNext Design System

## Product character

PVNext is a professional Windows instrument-control and automated-test workstation. It must feel precise, calm, trustworthy and engineered for long operator sessions. Prefer dense, legible information over decorative effects.

## Visual direction

- Dark industrial control-room surface with restrained green status accents.
- Rigid grid, aligned baselines and clear hierarchy; no gradients, glass effects or oversized marketing cards.
- Information density may be high, but every panel must retain breathing room and predictable scan paths.
- Use color to communicate state, never as decoration.

## Color tokens

| Token | Value | Purpose |
|---|---:|---|
| Shell | `#0B0F14` | Application background |
| Panel | `#111820` | Navigation and toolbar surfaces |
| Card | `#17212B` | Content cards and editor panels |
| Line | `#293745` | Borders, separators and grids |
| Accent | `#25D98B` | Connected, active, PASS and primary action |
| Accent dim | `#123A2D` | Selected and low-emphasis accent surface |
| Warning | `#FFB020` | Warning and attention state |
| Danger | `#FF5D67` | Fault, FAIL and destructive/stop action |
| Secondary text | `#9DAEBD` | Supporting copy |
| Muted text | `#8192A5` | Labels and metadata |

## Typography

- UI: Inter, with Microsoft YaHei UI fallback for Simplified Chinese.
- Numeric/SCPI/log content: Cascadia Mono, then Consolas.
- Labels are compact and semibold. Measurements are large, tabular and unit-aware.
- Chinese and English layouts must tolerate a 30% label-width difference without clipping.

## Layout

- Target canvas: 1440 x 900; minimum supported window: 1180 x 720.
- Left navigation: 230 px. Top connection toolbar: 72 px. Bottom status bar: 34 px.
- Use 8 px spacing increments. Cards use 8 px corner radius and 1 px borders.
- Engineer mode exposes overview, SCPI console and sequence editor.
- Operator mode removes arbitrary command and editing surfaces, emphasizing status, progress and PASS/FAIL.

## Components and states

- Connection toolbar always shows transport, resource address, connection state and connect/disconnect actions.
- Primary action uses Accent. Safe stop uses Danger. Secondary editing actions use Accent dim.
- Charts must remain readable at high sample density and may never block the UI thread.
- State vocabulary: offline, connected, running, passed, failed, canceled and faulted.
- Every user-facing fixed label must support Simplified Chinese and English at runtime.

## Interaction rules

- Never hide connection errors or silently retry indefinitely.
- Disable actions that are invalid for the current role or run state.
- Destructive or stop actions must be visually distinct from normal navigation.
- Preserve keyboard access and visible focus; do not rely on hover-only controls.
- Animation, if used, is limited to short state transitions and live-data feedback.

## Open Design handoff

Open Design artifacts are visual prototypes and design references. Production remains C# + Avalonia XAML + MVVM. Do not introduce React, Electron, browser controls or generated JavaScript into the shipping PVNext application. Translate accepted layout, tokens and interaction behavior into Avalonia styles and view models.
