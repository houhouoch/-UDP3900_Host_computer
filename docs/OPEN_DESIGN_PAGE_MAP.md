# Open Design → Avalonia 页面映射

## 设计基线

- 最新设计项目：`e4414b01-2049-43fb-b312-83eb50b6a460`
- 本机来源：`%APPDATA%\Open Design\namespaces\release-stable-win\data\projects\e4414b01-2049-43fb-b312-83eb50b6a460`
- 采用文件：`index.html`、`pvnext-preview-app.js` 与 `assets/work-modes/`
- 默认入口：主页；顶部导航切换 8 个一级页面；左侧设备和通道选择在一级页面间保持。

## 主窗口结构

主窗口由品牌/连接顶栏、一级导航、设备与 8 通道侧栏、当前页面标题栏、页面内容和底部状态栏组成。设置浮层属于主窗口，不是独立页面。首页中的曲线设置和工作模式编辑使用模态浮层。

| Open Design 页面 | Avalonia View | ViewModel | 进入方式 | 退出方式 | 主要功能 | 主要状态 | 数据来源 |
|---|---|---|---|---|---|---|---|
| 首页 | `HomePageView` | `HomePageViewModel` | 默认页/顶部“首页” | 切换一级导航 | 实时量、趋势、工作模式、输出控制 | 通道、连接、输出、曲线和编辑器 | `IDeviceService` Mock/Real |
| 配置 | `ConfigurationPageView` | `ConfigurationPageViewModel` | 顶部“配置” | 切换一级导航 | 基本/输出/测量/触发/瞬变/仿真参数 | 当前标签、设定值、应用结果 | ViewModel；后续写入设备服务 |
| 保护 | `ProtectionPageView` | `ProtectionPageViewModel` | 顶部“保护” | 切换一级导航 | 保护类别、阈值、延时、事件 | 类别、启用、阈值、结果 | ViewModel；后续写入设备服务 |
| 示波 | `ScopePageView` | `ScopePageViewModel` | 顶部“示波” | 切换一级导航 | 波形观测、触发、时基 | 运行、触发模式 | Mock 视觉数据；后续高速采样服务 |
| 记录仪 | `RecorderPageView` | `RecorderPageViewModel` | 顶部“记录仪” | 切换一级导航 | 记录、冻结画面、日志和导出入口 | 记录中、画面暂停、日志集合 | 本地模拟日志；后续 SQLite/导出服务 |
| 系统 | `SystemPageView` | `SystemPageViewModel` | 顶部“系统” | 切换一级导航 | 常规、偏好、耦合、分组、I/O、软件 | 当前标签、偏好开关 | 本地设置服务 |
| 能量 | `EnergyPageView` | `EnergyPageViewModel` | 顶部“能量” | 切换一级导航 | Wh/Ah 积分、阈值、会话导出 | 运行、积分值 | 模拟值；后续测量缓存 |
| 功率分析 | `AnalysisPageView` | `AnalysisPageViewModel` | 顶部“功率分析” | 切换一级导航 | 输入/输出功率、效率、通道选择 | 运行、输入/输出/效率 | 模拟值；后续多通道测量服务 |

## 弹窗与局部交互

| Open Design 交互 | Avalonia 实现 | 状态归属 |
|---|---|---|
| 曲线设置 | 首页遮罩浮层；曲线显示与 Y1/Y2 选择 | `HomePageViewModel` |
| 工作模式编辑 | 首页遮罩浮层；随固定/列表/任意波/序列选择更新标题 | `HomePageViewModel` |
| 主题和语言 | 右上设置浮层；浅色/深色与中文/英文 | `ShellViewModel` |
| 通道选择 | 左侧 8 通道列表；切换不清除各通道缓存 | `HomePageViewModel` |

高级列表、任意波、序列逐行编辑将在现有工作模式浮层基础上继续拆成专用 ViewModel；首版保留清晰扩展边界，不回接旧页面状态机。
