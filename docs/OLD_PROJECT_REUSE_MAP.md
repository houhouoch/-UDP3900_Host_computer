# 旧工程复用映射

> 本文中的“旧工程”是指 PVNext 仓库早期的自动化测试工作台实现，不是恢复出的 ITECH PV2700 商业源码。PV2700 的可复现功能行为统一记录在 [PV2700_BEHAVIOR_BASELINE](PV2700_BEHAVIOR_BASELINE.md)，两者不要混淆。

| 旧工程内容 | 分类 | 原因 | 新版使用/替代方式 |
|---|---|---|---|
| `IInstrumentSession` | 直接复用 | 与 UI 无关，统一连接、写入、查询和取消 | 由 `HybridDeviceService` 持有 |
| `TcpScpiSession` | 直接复用 | 已有 TCP/SCPI 超时与错误处理 | Real 模式 TCP 连接 |
| `NiVisaSession` | 直接复用 | 已封装 NI-VISA 加载与资源访问 | Real 模式 VISA 连接 |
| `PVNextDeviceDriver` | 直接复用 | 产品级识别和状态读取不依赖页面 | `HybridDeviceService` 适配 |
| `RuntimePaths`、Serilog | 直接复用 | 本地目录和滚动日志稳定 | App 启动与系统页展示 |
| `SqliteRunRepository` | 直接复用 | 数据持久化与旧 View 解耦 | 后续接入记录仪页面 |
| `RunReportExporter` | 直接复用 | CSV/PDF 输出与页面无关 | 后续接入记录仪/能量页面 |
| `LocalizationService` | 修改后复用 | 已有语言持久化，但旧词条面向自动化测试页 | 当前复用语言选择；新版业务文案逐页资源化 |
| 设备状态刷新 | 修改后复用 | 旧逻辑服务能力可用但页面状态不同 | 新增 `IDeviceService` 和 `HybridDeviceService` |
| `SimulatedInstrumentSession` | 修改后复用 | 单设备 SCPI 模拟可用，设计需要 8 通道 | 新服务提供 8 通道独立输出和趋势缓存 |
| 旧 `MainWindow.axaml` | 不复用 | 页面结构是自动化测试工作台，不符合新版 Open Design | `Views/V2/V2MainWindow.axaml` 重写 |
| 旧 `MainViewModel` | 不复用 | 状态与旧工作台流程强耦合 | `ViewModels/V2/*` 重建 |
| 旧导航、角色栏、测试步骤编辑区 | 不复用 | 新设计没有该默认页面关系 | 8 个一级页面和首页工作模式替代 |
| 旧颜色、卡片与布局样式 | 不复用 | 与新版白/黑双主题和紧凑仪器布局不一致 | `Themes/*.axaml` 集中重建 |

新版 View 不直接引用 TCP、VISA、SQLite 或报告实现；底层服务不会切换页面、打开弹窗或持有控件。
