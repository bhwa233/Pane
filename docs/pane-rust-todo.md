# spark233（Rust + GPUI Kit）首版 TODO

范围见[完整重构方案](pane-rust-gpui-kit-plan.md)。所有领域都纳入同一个正式首版，验收使用新版生成的数据、密钥和同步空间。

## 当前状态

- Rust 桌面版更名为 `spark233`。当前可执行文件为 `spark233.exe`，便携包和安装包分别输出到 `dist/spark233-portable` 和 `dist/spark233-setup`。以下旧名称保留在历史构建和验收记录中。

- Windows x64 Release 主程序为 [spark233.exe](../src/Pane.Rust/target/release/spark233.exe)。便携包与安装包包含截图、OCR、流量服务载荷及安装助手、离线词典。安装包提供 `install-spark233.ps1`、`uninstall-spark233.ps1`、`spark233-payload.zip` 和 SHA-256 校验清单。第三方许可见 [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md)。
- 最新严格检查全部通过，包括 `cargo fmt --all --check`、`cargo clippy --release --locked --offline --no-deps -- -D warnings`（0 错误、0 警告）和 `cargo build --release --locked --offline`。
- 当前正式包的非更新 Release 回归 **51 项通过、0 失败**。重建后通过隔离安装、安装后剪贴板历史 OCR、登记卸载和数据保留。便携包 34 个文件、安装 ZIP 内 34 个文件及安装外层 4 个文件均通过 SHA-256 校验。参考插件、原生 OCR、PaneTraffic、Everything、Explorer 和 ECDICT 的独立验收见各模块及整版记录。 [安装验收](../out/Spark233SetupProbe-bf622ae9517c42e7b9f7e4ef7dfbdc1c/result.json) · [安装后 OCR](../out/Spark233Check2071044300aa436181a6f8c9592faae5/result.json)
- 实测多窗口 GPUI UIA 端到端回归全部通过（0 `crash.log`）：覆盖启动器搜索、设置中心实时外观/托盘开关/热键无冲突重绑、参考插件 UIA 授权与停用、手势编辑器建规落盘、懒加载边缘胶囊与文件夹跳转设置、超级面板设置、桌面卡片总览开合、停用流量模块实时关闭详情与卡片双窗、以及启动自动更新回环检测。
- 2026-12-04 工作台接入后的正式便携包后台性能复测。首窗可见中位数 **173.28 ms**，首个检测到的窗口画面 **452.95 ms**。隐藏待机私有提交量 **84.59 MiB**、私有工作集 **32.86 MiB**。30 次定向热键消息到窗口画面中位数 **24.68 ms**、P95 **64.98 ms**。 [场景及测量口径](pane-rust-gpui-kit-plan.md#卡片工作台接入后的正式包复测) · [原始样本](../out/Spark233Perf-20261204-162339-971/results.json)
- 尚未完成的条目涉及实际 Windows 输入桌面及屏幕、桌面卡片工作台、多显示器、受信签名的流量安装助手、隔离系统电源操作和真实外部服务。线上更新验收按要求暂缓。

## 1. 启动器

- [x] 补齐旧版的注销和休眠系统命令。注销使用可取消的 Windows 确认框。休眠仅在 Windows 报告支持时出现在搜索结果，执行在后台线程。便携包和安装载荷在隔离桌面验证搜索、关闭注销确认后继续操作，以及休眠入口与 Windows 能力一致。49 项非更新回归、严格 Clippy、Release 构建和 SHA-256 校验通过。 [便携包](../out/Spark233Check085ccea0c1a544acb37514025b9cfdcd/result.json) · [安装载荷](../out/Spark233Checke9a47372fb984dadbf9c80f7f8affa2f/result.json)
- [x] 开始菜单、AppsFolder、UWP、便携目录、快捷方式去重、拼音匹配和计算器通过测试。
- [x] 补齐学习排序、搜索记忆、别名/应用热键内联编辑与全局注册、隐藏、最近、固定、Windows Shell 图标提取与 PNG 缓存（`launcher/icons.rs`）、窗口宽度/行数实时调整、8 秒内最近剪贴板自动附带与智能 `Tab` 路由（`launcher/state.rs`、`ui.rs`、`app.rs` 集成并单测通过）。
- [x] 补齐系统命令、控制面板、终端历史（`>`）、快捷链接、网页搜索及联想、任意文本动作栏与 `Alt+1..5` 快捷键、剪贴板文字/文件附件与便签搜索（`launcher/commands.rs`、`ui.rs` 集成并单测通过）。
- [x] 实机验证 Tab 打开 Everything 文件窗、Shift+Tab 打开翻译、Ctrl+Tab 打开 AI，以及 `tr`、`ai` 前缀配合 Tab 路由。翻译窗读回了去掉前缀的原文。
- [x] Windows 主桌面验收 Everything 文件窗。图片分类将壁纸目录的五项结果筛为四张图。按名称排序时 `img20.jpg` 居首，按修改时间排序时 `img23.jpg` 居首。预览显示图片和路径，拖出后独立接收窗口通过 FileDrop 收到 `img20.jpg` 的完整路径。
- [x] 文件搜索为结果名称和选中路径设置无障碍语义，初始提示及查询错误通过 Windows UI Automation 暴露为状态。隔离桌面复测便携包和安装载荷，确认 Everything 连接错误出现后不再显示「没有找到文件」。本机 Everything 索引的原生查询读回了文件路径、大小和修改时间。 [便携包](../out/Spark233Checkb8c7a98ed76b4830b0c106bf9b416b92/result.json) · [安装载荷](../out/Spark233Check09af5211f44c48978e574fa29dea12e1/result.json)
- [x] 文件搜索分类和排序按钮通过 Windows UI Automation 暴露当前值。正式便携包和从安装 ZIP 解出的载荷在隔离桌面验证 Tab 导航、Enter 打开分类菜单、方向键选择「文件夹」、切换按修改时间排序、再按 Enter 关闭窗口。两种包的 SHA-256 校验通过。 [便携包](../out/Spark233Checkfc148ef9e4aa4663890f12708e79832e/result.json) · [安装载荷](../out/Spark233Checkfe0b0e1975ec4cabafc2e94610508d5f/result.json)
- [x] 在同一非活动 Windows 桌面运行正式 spark233 与 Everything 1.5.0.1424b。Everything 以标准用户启动，使用独立 INI、只索引夹具目录，并连接本机已有的 Everything 服务。便携包和安装 ZIP 载荷均经 IPC 查到唯一的 `indexed-result.txt`，Windows UI Automation 读到结果名称和选中预览的完整路径。测试进程已退出。 [便携包](../out/Spark233Checkb36cc63f612c4059a2b4997c276ff99f/result.json) · [安装载荷](../out/Spark233Checkfbf01349545042cc9482324d89615205/result.json) · [Everything 查询日志](<../out/Spark233Checkb36cc63f612c4059a2b4997c276ff99f/everything/Everything Debug Log-1.5a.txt#L257>)

## 2. 剪贴板

- [x] 验证文本、HTML/RTF、文件和图片的采集、持久化、原格式回贴及纯文本回贴。
- [x] 验证来源排除、隐私标记、收藏分组、标签、备注、草稿恢复、图库导入和 TXT/PNG 导出。
- [x] 补齐条目发送到启动器（文字/文件）及 AI/翻译入口（`clipboard_panel.rs`、`app.rs`）；多选实机回贴与图文合并真机交互待桌面验收。
- [x] 修复停用剪贴板模块后 Win+V 仍可能被接管的问题。停用会释放热键并启动恢复，模块关闭时的启动刷新和启用请求均走恢复流程。隔离注册表验证恢复原有热键值和剪贴板历史开关，并在模拟 Explorer PID 改变后清理恢复记录。
- [x] 修复 Explorer 在恢复记录写入后、热键注册表值恢复前重启时，恢复记录可能提前清理的问题。写入恢复值前保存当时的 Explorer PID。隔离注册表回归验证当前 Explorer 持续运行时仍保留恢复记录，下一次 PID 改变后才清理。隔离安装构建通过注册的卸载命令恢复了两项注册表值，并保留用户数据。严格 Clippy、Release 构建、48 项串行非更新回归及发布包 SHA-256 校验通过。 [隔离卸载](../out/Spark233SetupProbe-c3a89209700d47fdb2106ed0615de5ee/result.json) · [串行回归](../out/winv-isolated/full-regression/stdout.log)
- [x] 剪贴板窗口收到 `TaskbarCreated` 后自动刷新 Win+V 状态。在非活动桌面创建替代任务栏窗口并向剪贴板窗口投递该消息，隔离注册表构建从等待恢复切回系统 Win+V，并清理恢复记录。新便携包的剪贴板历史 OCR 复测通过，严格 Clippy、Release 构建、48 项串行非更新回归及发布包 SHA-256 校验均通过。 [系统消息探针](../out/Spark233Checke20e06eaa92649859f0dd2a7f2920063/result.json) · [正式包复测](../out/Spark233Check35f8c3c83144489f99ffe26df0bd8162/result.json)
- [x] 修复 `DisabledHotkeys` 原本含有 `V` 时停用后仍提示重启 Explorer 的问题。隔离注册表用例在修复前复现误报，修复后保留原有禁用键、恢复剪贴板历史开关并立即清理恢复记录。正式便携包使用临时恢复记录执行 `--restore-winv`，退出码为 0 且记录已清理。严格 Clippy、49 项非更新回归、Release 构建、发布包 SHA-256 及隔离安装卸载复测通过。 [安装卸载](../out/Spark233SetupProbe-7ac8315b075840119cadb5571ce3fea7/result.json)
- [x] 修复恢复 Win+V 时任务栏窗口短暂消失导致恢复记录提前清理的问题。隔离注册表验证恢复值写回后，同一 Explorer PID 的任务栏消失并重建时仍保留记录，观察到不同 PID 后清理。严格 Clippy、49 项非更新回归、Release 构建、发布包 SHA-256 校验和隔离安装卸载通过。 [安装卸载](../out/Spark233SetupProbe-76e7e99b5a2544dd946b98f19dea872b/result.json)
- [x] 停用 Win+V 时若任务栏窗口暂时消失，从当前桌面校验 Shell 窗口并读取 Explorer PID。重启路径仍等待新 Explorer 的任务栏。只读探针确认本机 Shell 窗口与任务栏属于同一 PID。隔离桌面验收构建在出现替代任务栏前保留恢复状态，收到 `TaskbarCreated` 后清理恢复记录。登记卸载恢复隔离注册表的两项原值并保留用户数据。正式包的格式检查、严格 Clippy、Release 构建、49 项非更新回归、包 SHA-256、隔离安装、安装后 OCR 和卸载通过。 [任务栏探针](../out/Spark233Check81461e03bd124b06982c78bf8452551f/result.json) · [隔离注册表卸载](../out/Spark233SetupProbe-6a719da3ce0046549e38c3af0cb66487/result.json) · [正式包安装卸载](../out/Spark233SetupProbe-dd021c5c06b24490abb06defef11bbfc/result.json)
- [ ] 验收实际 Win+V 接管、Explorer 重启、停用与卸载恢复。隔离注册表及任务栏消息探针已通过。

## 3. 鼠标手势

- [x] 验证八方向与多段判定、默认滚轮组合、原生长按与补发策略，以及钩子安装和释放。
- [x] 接入点击穿透的实时轨迹与提示浮层、右键组合、快捷键、按键序列、窗口、音量、命令、网页搜索、打开目标、全局与按程序规则及手势编辑器（`gestures.rs`、`platform/mouse.rs`、`app/gesture_views.rs` 集成并单测通过）。
- [x] 恢复独立的手势暂停和继续提示。正式便携包在独立桌面确认热键注册，向测试进程投递 `WM_HOTKEY`，暂停和继续均显示在点击穿透浮层并自动收起。沿用旧版 1.2 秒提示时长。 [验收记录](../out/Spark233Check5dff24ba2837439a99550610bd097a6e/result.json)
- [x] 原生 WGestures 查询不可用时，Rust 鼠标线程改用 Windows 进程快照继续共存检查，覆盖较早的 Windows 11 版本。Windows 回归强制走兼容路径，通过真实快照检测当前进程和不存在的进程。隔离桌面复测钩子安装与释放，正式便携包通过暂停、恢复及提示关闭。严格 Clippy、Release 构建、49 项串行非更新回归和发布包 SHA-256 校验通过。 [钩子回归](../out/gesture-native-regression.log) · [正式包复测](../out/Spark233Checkd9816b9e7ee44bf0b84762323c503fa9/result.json)
- [x] 手势进行中暂停、变更设置或停止钩子时，鼠标线程发送手势结束通知以清理轨迹。手势结束事件保留仍在计时的暂停或恢复提示。用真实原生钩子与隔离桌面，在 Rust 路由注入起始事件，验证暂停和模拟 WGestures 出现均发出结束通知，并确认接管时释放钩子。新便携包复测暂停、恢复及提示关闭。严格 Clippy、Release 构建、49 项串行非更新回归和发布包 SHA-256 校验通过。 [正式包复测](../out/Spark233Checke8533d768fb546ad81e8953216fe7c16/result.json)
- [x] 官方 WGestures 1.8.3.0 的 `gestures.wg2` 在正式便携包及安装载荷中通过文件选择、预览和确认后保存。样本报告 42 条全局规则、3 个应用配置和 10 条跳过规则。核对了应用使用的可执行文件名、右键配合中键的窗口关闭规则、菜单快捷键序列和网页搜索模板。 [便携包](../out/Spark233Check135d047a328f4faba0e167a429b435ba/result.json) · [安装载荷](../out/Spark233Checkbf50055b54224351a620326e3d8d813f/result.json) · [官方样本](https://github.com/yingDev/WGestures/blob/1.8.3.0/WGestures.App/defaults/gestures.wg2)
- [x] 接入 WGestures `.wgb` 归档、同目录 `config.plist`、独立应用规则和空操作。用 WGestures 1.8.3.0 原始归档类和官方默认配置生成备份，正式便携包和解压安装载荷均在隔离桌面通过文件选择、预览和确认落盘。核对 42 条全局、3 个应用配置、轨迹显示、命令提示、全屏暂停和静止超时。沿用旧 Pane 对每个归档数据块解压前后各 32 MiB 的读取限制，超限时报告导入失败，避免高压缩比输入耗尽内存。 [备份样本](../out/WGestures-Official-a964e0c4ed07498281dcfa0ad18c4fde/official-exporter.wgb) · [便携包](../out/Spark233Check69c20fbc35854155a6a3711a18d29198/result.json) · [安装载荷](../out/Spark233Checkcf43b266ffc74db195ddcbf9b12ed7be/result.json)
- [x] 补齐 WGestures 按键触发配置、中键和侧键规则及修饰键执行时机。预览保留按键位掩码、即时与松键执行标志。正式便携包和解压安装载荷各保存 48 条全局规则、3 个应用配置，校验 4 条中键规则和 2 条 X1 规则。49 项非更新回归、严格 Clippy、Release 构建、SHA-256 校验及隔离安装和卸载通过。 [便携包](../out/Spark233Check6aec53b06da442fca1cf915639f98e86/result.json) · [安装载荷](../out/Spark233Checkf95e7f6b94b44f4e8adc54db606d12e6/result.json) · [隔离安装](../out/Spark233SetupProbe-a38a84eb6a154527b407de5c41480aa2/result.json)
- [x] 接入 WGestures Cmd 和 SendText 规则。隔离桌面由隐藏 Cmd 写入带空格的测试路径，验证目标 PID、窗口句柄和起止坐标。SendKeys 回归验证组合键分组、重复、转义和 Unicode 解析。沿用旧 Pane 单个 SendKeys 表达式中单个按键最多重复 10,000 次的规则，超过时判为无效规则。正式便携包及安装载荷均保存 51 条全局规则和 3 个应用配置，只跳过任务切换。严格 Clippy、Release 构建、49 项非更新回归、原生钩子与 Cmd 隔离回归、SHA-256 校验、隔离安装、安装后 OCR、登记卸载和数据保留均通过。 [便携包](../out/Spark233Check87d06bfbcc4e47c8bf59d62f4a34e22c/result.json) · [安装载荷](../out/Spark233Checkccc38ba93b6a43c9875b54951e8a92cb/result.json) · [安装卸载](../out/Spark233SetupProbe-e5fcf028b5fb43bca2a0168b6e2caca4/result.json)
- [x] 导入每个触发键的轨迹颜色、淡出偏好及暂停热键。正常松键按旧 Pane 的 260 ms 基准及动效速度淡出，取消会立即清理。隔离桌面的便携包及解压安装载荷确认四键颜色和淡出偏好落盘，`Ctrl+Shift+F10` 实时注册，旧暂停键释放。最新构建的 49 项非更新回归、包 SHA-256、隔离安装、安装后 OCR、登记卸载和数据保留通过。 [便携包](../out/Spark233Checkca64f57a745f4c49a9fd9db110241a19/result.json) · [安装载荷](../out/Spark233Check40677f6e08f54b7ea8422cb8ff03fa10/result.json) · [安装卸载](../out/Spark233SetupProbe-5b46b08950ee40049bb0b25207256215/result.json)
- [x] 接入 WGestures 任务切换。原生输入事务覆盖手势开始、滚轮切换和松键清理。隔离回归记录并校验正向、反向按键及 Alt 释放顺序。官方 1.8.3.0 归档样本在便携包和安装载荷中各导入 52 条全局规则和 3 个应用配置，零跳过。格式检查、严格 Clippy、Release 构建、49 项非更新回归、原生钩子隔离回归、包 SHA-256、隔离安装、安装后 OCR、登记卸载及数据保留通过。 [便携包](../out/Spark233Checkde8dd5825c1048869e2220f94c0b8d47/result.json) · [安装载荷](../out/Spark233Check6beeb5f592e9436eb735ece906c1d2f7/result.json) · [安装卸载](../out/Spark233SetupProbe-a31375f1c3f2423c84e954d9ae8e8700/result.json)
- [x] 接入官方默认样本未覆盖的窗口左右贴边、手势暂停命令，以及一次音量手势内的双向滚轮、按步长调节和中键静音。音量步长沿用旧 Pane 的每格 1 至 100 次音量键。隔离桌面验证右贴边窗口的实际位置和宽度、暂停请求及规则映射。最新便携包和安装载荷仍各导入 52 条官方全局规则、3 个应用配置，零跳过。 [便携包](../out/Spark233Check196bad1e09ba4f6b9f1232aac9d6e7fb/result.json) · [安装载荷](../out/Spark233Check5bbedc4ba75448198af5d980472fa6af/result.json)
- [x] 修复手势模块停用后连带关闭超级面板侧键、程序排除要等到拦截后才生效，以及面板专用侧键吞掉滚轮和其他鼠标键的问题。按下前按可执行文件名独立判断手势和面板。面板专用侧键保留短按补发和长按，手势静止超时不影响面板。旧版暂停热键继续暂停两者。原生按下策略 71 项、定时器 16 项、策略事件 42 项及进程探测 8 项断言通过。便携包在关闭手势模块的隔离配置中通过超级面板窗口回归，安装载荷通过暂停和恢复提示。 [按下策略](../out/spark233-native-press-policy.log) · [定时器](../out/spark233-native-hook-timer.log) · [策略事件和进程探测](../out/spark233-native-policy-events.log) · [面板界面](../out/Spark233Checkd2a7e58b1aa040ef934b72aa6ab4e524/result.json) · [暂停与恢复](../out/Spark233Check5bd46a43744c442386b38debac514496/result.json)
- [x] 手势编辑器可编辑已有规则的名称、方向、触发键、附加键、即时执行和启用状态，动作配置随规则保留。便携包和安装载荷在隔离桌面验证重复组合提示、取消后原规则不变、编辑页聚焦名称及 Tab 到保存。纯滚轮规则重命名后原序号、快捷键和即时执行标记保持一致。正式便携包复测官方归档仍导入 52 条全局规则和 3 个应用配置，零跳过。 [便携包](../out/Spark233Checkbe170b38f4df4d5a8cb6756df7183bfc/result.json) · [安装载荷](../out/Spark233Check257cb3ddb31f4454a5f8d3019a915f7e/result.json) · [导入](../out/Spark233Check6a53116d3f4f4ecdad8f4d08340222b1/result.json)
- [x] 新建和编辑手势共用表单，支持八方向按钮、切换 Rust 已支持的动作及编辑对应参数。便携包和安装载荷在非活动桌面新建按程序规则，用方向按钮输入斜上、向下两段，保存并重新打开核对程序路径和参数，随后改为 `Ctrl+F24; 0x25` 按键序列。核对该程序仍只有一条规则，且全局规则未变。全局纯滚轮规则的键盘保存及 WGestures 官方归档 52 条全局规则、3 个应用配置导入也通过。 [便携包](../out/Spark233Check3374ca571efe42789e854246fe9f280e/result.json) · [安装载荷](../out/Spark233Check76c444b674744b8e888d565520cf6c85/result.json) · [导入](../out/Spark233Check51630c50c2fa43c5ba9a0f2f87a05845/result.json)
- [x] 手势编辑器加入画板，复用运行时八方向分段识别器，显示鼠标轨迹并回填方向。画板与输入控件并排，保存和取消固定在底部。便携包和安装载荷在非活动桌面用定向鼠标消息绘制向右、向下，确认画板替换方向按钮的草稿，两段方向保存后可重新读取。使用 `PrintWindow` 捕获绘制前后画面，两段轨迹的采样点均变色，邻近背景采样点保持原色。WGestures 官方归档继续导入 52 条全局规则、3 个应用配置，零跳过。 [便携包](../out/Spark233Check27ef529bd2cd4176b55acc660561d5b6/result.json) · [安装载荷](../out/Spark233Check2416ef238e984b63af8c6696ba850e77/result.json) · [绘制前](../out/Spark233Check27ef529bd2cd4176b55acc660561d5b6/pad-before.png) · [绘制后](../out/Spark233Check27ef529bd2cd4176b55acc660561d5b6/pad-after.png) · [导入](../out/Spark233Checkdf8480438e5b4e079631be51404e5e75/result.json)
- [x] 补齐连续斜向识别及按程序规则管理。连续斜向默认关闭，启用后运行时和画板的识别器都保留后续斜向。便携包和安装载荷在隔离桌面切换全局继承、停用及恢复应用规则，验证原动作保留，画出斜向右上、斜向右下后保存，再移除该应用配置并核对全局规则一致。运行时识别器回归覆盖默认与斜向模式。 [便携包](../out/Spark233Checkb5741c3c131b4fd8831bcd8929102321/result.json) · [安装载荷](../out/Spark233Checka7de2d1fd9eb40d19140340769d7d4c0/result.json) · [导入](../out/Spark233Check5d714bf5b57745e8a4ae427904cc1be5/result.json)
- [x] 按程序手势支持可执行文件名、完整路径及可选窗口类。原生按下策略与 Rust 手势动作复用原生匹配器，沿用旧版绝对路径规则的目录匹配。两个正式包的 DLL 使用同一进程的两种隐藏窗口验证窗口类、精确路径、目录与文件名的命中顺序，以及错误进程 ID 拒绝。便携包和安装载荷在隔离桌面验证同一路径的两类规则独立保存，删除其中一类后另一类保留。 [原生匹配](../out/spark233-native-rule-build/portable-window-matching.json) · [便携包界面](../out/Spark233Checka33a66aae3dc42fc9492cdfaa0742b4b/result.json) · [安装载荷界面](../out/Spark233Checkc6380c9ebb7e4e7fb9ce7dba0fa9c917/result.json) · [导入](../out/Spark233Check1ca35b5ce0b146c185e519937ef0444c/result.json)
- [x] 按程序手势设置可通过系统文件对话框选择可执行文件。对话框返回后校验 `.exe` 扩展名，路径回填后由用户确认新增或停用规则。便携包和安装载荷在非活动桌面选取系统 `notepad.exe`，验证 JSON 文件被拒绝，取消后保留路径，确认创建时保存完整路径。 [便携包](../out/Spark233Check2497a9ac1d0047b6a39e81969fb25153/result.json) · [安装载荷](../out/Spark233Check6b53bba884f946fa9a575b94d26fed6c/result.json)
- [x] 普通增减音量动作支持步长，复用旧版每次 1–100 个音量键的限制，静音动作始终切换一次。便携包和安装载荷在隔离桌面验证配置界面拒绝 101、保存增加 10 步和减少 2 步，重新打开可读回已存步长。回归验证执行器计算的发送次数，系统实际音量仍待实机验收。 [便携包](../out/Spark233Check492ac2cd0a2344898d90769be295a6b8/result.json) · [安装载荷](../out/Spark233Checkdd7ce84958b94923ab6cd0344173837a/result.json) · [导入](../out/Spark233Checkcdb5415a63164ccfa083f1f217225efe/result.json)
- [x] 恢复滚轮组合没有显式规则时对基础连续动作的回退，覆盖任务切换和连续音量。回归核对显式组合优先、独立应用规则范围及普通动作不会回退。隔离桌面使用原生输入事务和按键记录验证基础笔画后滚动启动任务切换、反向切换及松开触发键释放 Alt。正式两种包均再次导入官方归档的 52 条全局规则和 3 个应用配置，零跳过。 [便携包](../out/Spark233Checka483fcf591bc46e3a27f2c47f67bb760/result.json) · [安装载荷](../out/Spark233Check8c7f0282c58c4a5e8909af85fd9754f1/result.json)
- [x] 任务切换启动或滚轮推进失败时结束当前手势，释放已按下的 Alt、Shift 等键并报告错误。隔离桌面原生用例记录按键，分别模拟首次 Tab 和反向切换的 Tab 被拒绝，确认清理后后续滚轮和松开触发键不会再次执行规则。51 项非更新回归、正式包 SHA-256 和隔离安装卸载通过。 [便携包手势复测](../out/Spark233Check7fa8f14273764eec8ad34c9ba18eb2b7/result.json)
- [ ] 验收真实前台默认动作、短按透传、物理按键触发暂停与继续、全屏暂停、轨迹实际绘制与淡出、SendText 到目标窗口、任务切换界面、系统音量变化和 WGestures 共存。

## 4. 超级面板

- [x] 验证真实 Explorer 多选文件的路径和顺序读取。
- [x] 补齐排除程序配置与热键/鼠标侧键拦截（`super_settings.rs`、`app/super_settings_view.rs`、`platform/mouse.rs`、`app.rs` 集成并单测通过）。
- [x] 实机验证 Ctrl+Alt+S 从 WPF 文本框读取 UI Automation 选区，呼出时保留源窗口焦点，并复制选中文字。
- [x] 在隔离桌面的验收构建接入自建文本选区和本机 OpenAI 兼容流式服务。自动翻译、手动翻译、总结、润色、解释均显示第一段和最终结果。核对五次请求的提示词、模型和选区文本，完成后替换按钮可用。
- [x] 在隔离桌面的验收构建接入两个自建文件路径。复制路径、复制文件名和转交启动器按钮可用。执行转交后，启动器显示文件附件控件。
- [x] 替换源选区时一并核对原焦点控件，使用原生焦点句柄和可用的 UI Automation 控件标识。同一 Win32 窗口的两个输入框都选中 `same` 时，独立桌面回归确认切换到第二个输入框会使旧目标失效。无法确认初始焦点控件时隐藏替换入口。
- [x] 恢复选中网址或有效文件路径时显示“打开”的行为。路径在后台探测。Windows 回归覆盖普通网页、`www.`、带引号的路径、`file:` URL、环境变量路径和普通文本。
- [x] 恢复无选区时的剪贴板、新建便签、文件搜索、启动器和超级面板设置入口，按模块启用状态显示。正式便携包在隔离桌面验证五个入口，点击文件搜索后关闭超级面板并打开文件窗口。新建便签在管理器中打开空白编辑器，SQLite 确认旧草稿仅保存一份且未创建空记录。 [文件搜索](../out/Spark233Checkd790e6e05bb84479883eb102d7e127c8/result.json) · [新建便签](../out/Spark233Check0c97d81ac19044919c0f21de4d0fb980/result.json)
- [x] 无选区时显示按保存顺序排列的常用应用。设置复用启动器目录，支持搜索、添加、上移、移除和保存，沿用旧版八项上限。正式便携包在隔离桌面验证添加、排序、移除后重新添加，读取保存顺序并从无选区面板启动测试应用。 [验收记录](../out/Spark233Check9f6c1f74150e48f4b1e54f59d0dbe6e9/result.json)
- [x] 超级面板「新建便签」直接打开可编辑的桌面卡片。在独立 Windows 桌面用正式便携包和安装载荷验证，关闭空白卡不创建记录，输入正文后自动保存并固定，解除固定后保留便签。再次新建卡片并从托盘退出，退出码为 0，SQLite 保存最后一次编辑。 [便携包](../out/Spark233Check63c294d9cbd84f0590e03dfb45c562b3/result.json) · [安装载荷](../out/Spark233Check41925cba292e4fb993f4b99519cf5cf4/result.json)
- [x] 超级面板将触发时的前台窗口和进程带入异步选区读取，鼠标事件排队期间切窗时丢弃旧请求。键盘呼出也在开始读取和应用结果前核对来源。隔离原生窗口探针验证窗口不符、进程不符和原窗口切换编辑控件时旧来源或选区失效。新便携包通过无选区首页及文件搜索复测。严格 Clippy、Release 构建、49 项串行非更新回归和发布包 SHA-256 校验通过。 [验收记录](../out/Spark233Check16425127bbb74e51933c5723b9ba628e/result.json)
- 超级面板内置的复制选区、文件路径、文件名和结果动作改用可报告错误的 Windows 写入接口。复制选区、路径和文件名成功后关闭面板，失败时保留内容并显示错误。复制结果显示实际写入状态。严格 Clippy、49 项非更新回归、原生选区失效测试、Release 构建和两种发布包 SHA-256 校验通过。新包在隔离桌面复测无选区首页、文件搜索和从超级面板新建桌面便签。 [便携包文件搜索](../out/Spark233Check32c6cd6dfb2247b88800d3464cf42072/result.json) · [安装载荷新建便签](../out/Spark233Check88557fd300714edabec2fa71471ec2f7/result.json)
- [ ] 实机验收鼠标呼出、剪贴板回退取词、文件路径与文件名复制、直接打开、搜索及替换源窗口选区。

## 5. AI、翻译与离线词典

- [x] 回环验证 OpenAI 兼容与 Anthropic 流式协议、模型分页、错误与取消断连。验证 DPAPI 凭据隔离。
- [x] 桌面探针验证聊天 Markdown、翻译模型、译文显示、历史记录和提供方设置入口。
- [x] 用锁定版 ECDICT 验证查词、词形、词组和独立历史存储，并完成 `.zip` 离线词典包导入及完整性校验（单测通过）。
- [x] 使用便携包和安装载荷中的 ZIP 在独立 Windows 桌面的空白配置导入离线词典。经启动器打开词典并通过文件选择器导入，UI Automation 读到导入成功，数据库 SHA-256 与锁定源一致。查词后看到结果和查词历史。文件选择提示注明 ZIP 和 SQLite。严格 Clippy、Release 构建和 47 项非更新回归通过。 [便携包](../out/Spark233Check2be8004e265a4a8cbbf1394e9558c19f/result.json) · [安装载荷](../out/Spark233Checkbb5a189a80534cbdbce0c777991d21a7/result.json)
- [x] 完成 ChatGPT OAuth PKCE 登录/刷新/登出（`ai/login.rs`）、LaTeX 公式渲染（`ai/tex.rs` 单测通过）与自定义预设/全局代理配置（`ai.rs`、`ai_panel.rs`）。
- [x] 用正式便携包在独立桌面验收原文和译文划词。从本机回环服务取得译文后，分别选中 `pane` 和 `window`，两侧都命中离线词典，词典历史按顺序保存两个词。配置的回环提供方共收到一次翻译请求，查词时没有新增请求。 [验收记录](../out/Spark233Check54bc83c8240141deaf3c5c393c35e172/result.json)
- [x] 修复 ChatGPT 登录提前提示成功、回调连接重置和等待无截止的问题。浏览器在令牌交换并保存后收到成功结果。沿用旧版五分钟等待窗口及回调请求读取限制。Windows 回环验证无效回调后继续等待、PKCE 参数匹配、HTTP 400 显示失败及成功交换后读回 DPAPI 凭据。
- [x] 补齐旧版的 OpenID 身份校验。从签发方同源地址读取公钥，用 RS256 核验签名，再检查签发方、受众、有效期、nonce 和账号标识。已检查 OpenAI 线上公开配置和公钥。Windows 回环确认有效签名后读回 DPAPI 凭据，篡改签名则拒绝保存登录状态。
- [x] 补齐 ChatGPT 退出时的服务端撤销。Windows 回环验证退出与并发刷新按顺序执行，本地清除凭据后撤销新签发的刷新令牌。服务端返回 HTTP 503 时本地仍保持退出并显示撤销失败。
- [ ] 验收真实线上提供方和 ChatGPT 账号登录闭环。
- 一次串行回归在并发刷新后退出登录的测试中收到 Windows 错误 5。错误出现在本地凭据阶段。同一构建单独复跑该用例 50 次全部通过，后续完整的 49 项非更新回归也通过，首次失败尚未复现。

## 6. 便签

- [x] 验证管理器编辑、自动保存、历史、回收站、TXT 和分类，以及桌面编辑数据、提醒调度持久化。
- [x] 在 Windows 主桌面复测便签自动保存、关闭前保存、恢复两个历史版本和从回收站恢复。
- [x] 完成 Markdown 预览切换、图片附件增删与备份归档（`notes.rs`、`notes_panel.rs`、`data_transfer.rs`）、边缘胶囊停靠/折叠/展开/切边（`app/note_capsules.rs`）、桌面卡片折叠回胶囊及启动器便签查找与快捷新建（`ui.rs`）。
- [x] Windows 实机验证 spark233 便携版中新建并固定便签，桌面卡片与管理器双向编辑，SQLite 保存最终正文。退出重启后同一张卡片恢复正文、位置和尺寸。
- [x] 在独立 Windows 桌面以隐藏模式启动，验证已到期提醒补发、运行中到期提醒弹出、关闭提醒和打开正确便签。两条提醒确认后从 SQLite 清除，两条便签仍保留。
- [x] 在独立 Windows 桌面修改便签正文，通过 Ctrl+Z 撤销、Ctrl+Y 重做，逐步核对正文值，确认重做结果自动写入 SQLite。
- [x] 胶囊按 GPUI 实际排版设置 Win32 窗口区域。在独立 Windows 桌面使用正式便携包验证便签行命中胶囊，侧边留白与行间空隙命中下层窗口，胶囊可打开原便签。 [验收记录](../out/Spark233Checkcb9f7010f9274d52b3f063069fc4941d/result.json)
- [ ] 在真实前台全屏应用中复核胶囊退让。隔离桌面通过自建全屏窗口句柄验证降层与恢复置顶。

## 7. 截图与 OCR

- [x] 用真实文字图片验证 ImageReader 和 Windows OCR，覆盖词框、归档、修订、备份和图钉更新协议。
- [x] 在 Windows 主桌面用全局快捷键启动截图，框选 617 × 308 的测试图，确认条目出现在截图历史并写入 SQLite 和 PNG 文件。
- [x] 通过截图历史的 OCR 入口用 ImageReader 识别同一张图，确认结果页显示两行夹具文本 `OCR ALPHA BETA 12345`、`WINDOWS CAPTURE FIXTURE`。
- [x] 使用独立 Windows 桌面验证从启动器重新打开持久化截图历史，并通过另存为对话框导出 PNG。导出图与历史原图逐字节一致。
- [x] 使用独立 Windows 桌面验证截图 OCR 结果可执行放大、适配和归档，并通过文件打开对话框识别同一张 PNG 后归档。该桌面未切换到前台。
- [x] 后台点选文件 OCR 原图上的词框，确认“复制选中文字”从禁用变为可用。截图与文件两条入口的归档记录都包含完整的两行夹具文本。
- [x] 在独立 Windows 桌面验证截图、文件与剪贴板历史三条 OCR 入口。放大并平移后，文字框能在新位置命中，原位置不再命中。剪贴板入口使用隔离历史数据中的测试图片。
- [x] 修复 OCR 预览越过边缘后反向拖动仍停在原地的问题。每次拖动只保存视口允许的位移。旧便携包可复现，重建后在独立桌面验证反向拖动立即生效、文字框命中正确、适配和归档可用。覆盖[截图历史和文件](../out/Spark233Check52118c54c538446b91693049c8468bb4/result.json)、[剪贴板历史](../out/Spark233Check60afd43024734d25a67a48b876707ebd/result.json)和[已安装程序](../out/Spark233Checkbb2a06abc8ab4d5ea2a84498e6b82d47/result.json)。
- [x] 使用独立 Windows 桌面启动截图子进程，通过宿主的取消按钮关闭子进程，确认回到截图历史且历史未新增记录。
- [x] 后台从截图历史重新打开带矩形标注的图钉并保存。SQLite 指向新版本，标注在新预览中可见，原图 SHA-256 一致，截图卡片仍在。
- [x] 在隔离桌面打开图钉原生编辑器，绘制第二个矩形并保存。新版本保留两组矩形坐标，新增轮廓像素与原图不同，原图哈希一致，截图卡片仍在。
- [x] 在隔离桌面向实际截图覆盖层发送 Esc，验证原生进程退出、截图历史窗口恢复、历史条目未增加。
- [x] 在隔离桌面的验收构建中框选二维码夹具，点击原生工具栏解码，核对弹窗显示完整预期文本。取消后返回截图历史，历史未新增条目。
- [x] 在隔离桌面的验收构建中启动长截图，以四帧相互重叠的夹具替代屏幕取样和滚轮输入。原生拼接导出的 320 × 390 PNG 逐像素匹配预期，宿主历史里的 PNG 与导出文件一致。
- [ ] 用正式包验证真实桌面上的二维码取样、复制，以及长截图的实际滚轮和滚动页面取样。新便携包复测确认隔离桌面能读取自有窗口像素，屏幕 DC 读不到该窗口。相关夹具只用于验收构建。 [像素探针](../out/Spark233Checkbe68d9fb75c54979bb91f96a770ec42d/result.json)
- [x] 修复图钉标注拖动中将 Ling 离窗通知当作坐标，以及新建形状的撤销状态未初始化。修复前注入 `WM_MOUSELEAVE` 可复现无效矩形，另一次保存将新矩形误记为已撤销。修复后从源码重建，四轮隔离回归及便携包、安装载荷各一轮均通过。核对坐标、撤销状态、预览像素、原图哈希和卡片状态。
- [x] 在隔离桌面的验收构建中，分别从截图历史、图片文件和剪贴板历史打开 OCR。三条入口均从左右两个方向拖选，点击复制后得到精确文本 `OCR ALPHA`。验收构建在剪贴板写入点记录文本。
- OCR 的拖选复制和全文复制改用可报告写入结果的 Windows 接口。写入失败时，OCR 窗口显示系统错误。新便携包与安装包在隔离桌面复测三条入口、拖动、词框命中和归档。格式检查、严格 Clippy、49 项非更新回归、Release 构建及发布包 SHA-256 校验通过。 [截图历史和文件](../out/Spark233Check301ee9e36e6d4d48ae7ad4d40e566e9a/result.json) · [安装版剪贴板历史](../out/Spark233Check3abfd6dc57464218a92439f66548b3af/result.json)
- [ ] 验收正式包中的 OCR 拖选复制写入 Windows 剪贴板。在新的本地登录会话中，由 Windows 自动命名并创建独立窗口站，测试文本写入、读回和剪贴板序列号变化均通过。GPUI 0.3.15 在该非交互窗口站启动正式包时显示 `cannot open windows while headless`，因此实测仍需要独立的交互式 Windows 会话。原有非活动桌面上复测剪贴板历史图片 OCR 和归档通过。 [窗口站记录](../out/Spark233Checkbaf16831121640289a5c7eb036ae568b/uia.json) · [OCR 与归档](../out/Spark233Checkae8f26382d2f42bcb5ab9b3be9ada282/result.json)

## 8. 流量监控

- [x] 验证网卡读取、趋势重置及本机 PaneTraffic 身份、租约、快照和释放（本轮复测 3/3 通过，`app-run` 采集质量 `partial`）。
- [x] 补齐实时进程排行、应用累计、历史筛选、连接查询以及进程文件位置与属性动作（`traffic_panel.rs`、`platform/host.rs`），并经多窗口 UIA 实测验证开启流量详情与卡片双窗及模块停用后实时关闭回收。
- [x] 后台以独立进程持续发送本地 TCP 回环流量，确认 PaneTraffic 实时排行返回同一 PID，收发均为约 651 kB/s，采集质量为 `good`。测试结束释放租约并关闭夹具。
- [x] 在独立桌面使用正式便携包和已安装的 PaneTraffic，复核流量排行中的进程名、准确 PID 和上下行速率。持续 TCP 回环期间，测试进程上下行均显示 959.5 KiB/s。已补充进程行和服务状态的无障碍语义。
- [x] 用独立 PaneTraffic 服务验证未授权状态。验收构建连接专用管道，检查服务和尝试开始监控都显示采集未启用，拒绝后开始监控按钮恢复可用，隔离服务正常退出。
- [x] 流量面板检查到服务缺失时显示安装入口。随包助手校验发布签名后请求提权，并核对提权前后的账户。正式便携包后台读到已安装服务的采集状态，隔离构建通过真实 SCM 查询缺失服务，验证安装入口、未签名拒绝和重试入口。严格 Clippy、Release 构建、47 项非更新回归和 34 文件安装包复测通过。 [已安装](../out/Spark233Checkba6b38c48ca543038fa2f91e470de0da/result.json) · [服务缺失](../out/Spark233Check974b324dc3f14e4599431c071faaff12/result.json) · [安装包](../out/Spark233SetupProbe-b4aef6b8ee10443e84fa9fd9da795a11/result.json)
- [x] 打包前核对流量服务 ZIP、清单和 NativeAOT 助手内嵌 ZIP 的 SHA-256。用重压缩归档复现外部清单失配，并更新外部摘要复现内嵌载荷失配，两种输入均在写出便携包前被拒绝。正常便携包和安装包通过 SHA-256、隔离安装、安装后 OCR 和卸载。包内助手的 `--verify-release` 对未签名产物返回 3。 [错配验收](../out/Spark233TrafficPackage-632ea565114447edabba6364c26aee99/result.json) · [安装卸载](../out/Spark233SetupProbe-f85ec8fee23d4fe7bacd9f9d4f95be8f/result.json)
- [ ] 使用受信签名的流量服务安装助手，在隔离 Windows 上验收首次安装及启用，并覆盖 UAC 取消和改用其他账户。当前助手通过内嵌载荷校验，新包中的助手 Authenticode 状态为 `NotSigned`。

## 9. 文件对话框跳转

- [x] 验证真实 Explorer 当前目录读取及停用后原生钩子释放。
- [x] 补齐文件对话框内联 Everything 搜索栏、类型筛选与结果直接导航回填（`app/folder_jump_view.rs`）。
- [x] Windows 主桌面在 Typora 的打开对话框中按 Ctrl+G，验证从 `D:\code\Pane\docs` 跳转到测试 Explorer 当前目录。停止 Rust 测试实例后复按快捷键，目录保持不变。
- [x] Windows 主桌面验证 Ctrl+Shift+G 选择当前 Explorer 目录和最近目录，打开对话框实际跳转到所选路径。开启自动跳转后，新打开的对话框进入当前 Explorer 目录。
- [x] Windows 主桌面验证打开和另存为对话框的内联 Everything 搜索。打开对话框返回所选文件的完整路径，另存为对话框跳到对应目录并回填文件名，保留最终保存确认。
- [x] Windows 主桌面复测搜索词跨打开和另存为对话框恢复。使用同名 TXT、PNG 夹具验证从文本类型切换为所有文件时，搜索结果由 TXT 更新为两种文件。将另存为对话框移至屏幕底部，确认目录菜单向上显示在工作区内。
- [x] 补齐多窗口目录菜单、内联搜索开关、按类型筛选和 Enter 打开或回填设置。便携包与安装载荷在隔离桌面验证设置页 Tab 顺序、配置落盘及搜索开关控制从属选项。 [便携包](../out/Spark233Check538daa3721c64e2381cf0c26a2dd1e47/result.json) · [安装载荷](../out/Spark233Checka4be009fcc404a0fa7f093d200c92538/result.json)
- [x] 文件夹跳转设置支持编辑直接跳转和选择目录的两组热键。沿用 Rust 设置中心的文本输入格式及 `Ctrl+G`、`Ctrl+Shift+G` 默认值，保存后将新组合键传给原生服务。便携包和安装载荷在隔离桌面验证默认值、Tab 顺序、拒绝裸键和重复组合键，以及保存两组不同组合键。 [便携包](../out/Spark233Checka133b2db16744f25b4cf2189bffa3bf5/result.json) · [安装载荷](../out/Spark233Check69e1b99660b9452dab98a083b038bdb6/result.json)
- [x] Windows 隔离桌面原生回归通过 300 条断言。真实系统对话框验证了打开时提交准确路径、只回填文件名，以及另存为回填后不提交或覆盖。延迟识别夹具验证文件列表就绪后才触发自动跳转，热键用例验证 Windows 注册冲突和替换组合键后恢复注册。 [原生测试日志](../out/Pane027-91199d6456364a8bb81806c9474fd7a7/hidden.log)
- [x] 补齐内联结果的方向键选择，按文件类型筛选时保留目录。内联和完整搜索在另存为中用 Enter 跳到目录并保留原文件名，用 Ctrl+Enter 回填所选文件名。原生套件在真实系统对话框复测原文件名保留、回填、提交和覆盖行为，共 311 条断言通过。Release 回归 51 项通过，两包的文件夹跳转设置页复测通过。 [原生测试](../out/Pane027-efa0addbda574f57bc766761298337db/hidden.log) · [便携包设置](../out/Spark233Check11b29bdd1a1341c9bae88bffeb5ae7c6/result.json) · [安装载荷设置](../out/Spark233Checke9dd6bfef0c74e1e937e5bf7552d187c/result.json)
- [x] 在隔离桌面使用正式便携包的 Rust 可执行文件、真实 Everything 索引和真实 Windows 对话框，验证 GPUI 内联搜索按键。验收 DLL 将测试对话框作为前台识别目标，导航仍由原生代码执行。打开框 Enter 提交准确路径，Shift+Enter 只回填。另存为 Enter 保留原文件名，Ctrl+Enter 回填结果名，两者到达目标目录且保持打开。文本类型保留目录并排除 PNG，Down 后 Enter 提交第二条。 [打开](../out/Spark233Check2e0b207189f34e99881b141bad9baafd/result.json) · [打开回填](../out/Spark233Check8e8439e4ecd94ad194afd2095dee3050/result.json) · [保留文件名](../out/Spark233Check0f570e80f0e345ad9d714b844006905a/result.json) · [另存为回填](../out/Spark233Check253e3d9e5069418bb3b64db4c06c5dfa/result.json) · [方向键与类型](../out/Spark233Check5ddf43ad176e489392f8f0b2fc16dea8/result.json)
- [x] 修复完整搜索的 Shift+Enter 被当作普通 Enter 提交文件。为 Shift+Enter 单独绑定动作。在隔离桌面用真实 Everything 和 Windows 对话框，通过内联窗口进入完整搜索。默认设置验证 Enter 打开及 Shift+Enter 只回填，反转后验证 Enter 只回填及 Shift+Enter 打开。另存为验证 Enter 保留原文件名及 Ctrl+Enter 回填所选文件名。正式 Rust 可执行文件和指定测试对话框的验收 DLL 与内联验收采用相同方式。 [修复前日志](../out/Spark233Check0e5865d366254398b4310612ac6bc901/folder-jump-native.log) · [默认打开](../out/Spark233Check9589c948a1d94eb0ad343f57aeb13d6f/result.json) · [默认回填](../out/Spark233Check7afe5d32b50d4a109b2823943da20c99/result.json) · [反转回填](../out/Spark233Check1ddbe7dc24954cb9bd0157520edc67b7/result.json) · [反转打开](../out/Spark233Check196aa18f56c84e70a590b38beb3fdd61/result.json) · [另存为保留](../out/Spark233Checkd78f2fb022734956b1a51479101cae41/result.json) · [另存为回填](../out/Spark233Checkfe2d8f50fce44dfa905f65937ee0131f/result.json)
- [x] 内联搜索结果超出预览时显示「查看全部」，Tab 或方向键选中该行后按 Enter 将原查询交给完整搜索。Esc 先清空查询，再释放内联输入焦点并请求将焦点交回对话框。隔离桌面用真实 Everything 与打开对话框验证了两个完整搜索入口及两次 Esc 后对话框仍保持打开。 [Tab](../out/Spark233Checkf06e5fb03adc410d827823208c686e51/result.json) · [末行 Enter](../out/Spark233Check7046f066e7d541529de47fcbec71bca3/result.json) · [Esc](../out/Spark233Checke941dc2ec9db4329a62f106bb3966b0b/result.json)
- [x] 内联搜索的空输入聚焦时显示当前与最近目录，加入当前目录直跳和选择目录两个快捷入口。隔离桌面以受控目录列表和真实 Windows 打开对话框验收直跳、方向键选择最近目录、关闭最近目录后只列当前目录。地址栏到达目标目录，对话框保持打开。Esc、Tab 和完整搜索的 Shift+Enter 回归通过。 [当前目录](../out/Spark233Check4fcf46ca2b0947c2a75d3d894067588c/result.json) · [选择目录](../out/Spark233Check20c7e44709994fa4bdc8f27a1d94146b/result.json) · [关闭最近目录](../out/Spark233Check7960d980540d46b3bc85437d94dfb4bf/result.json) · [Esc](../out/Spark233Checkdea579b79bc649f5b83f353dfd69093d/result.json) · [Tab](../out/Spark233Check70fda275a0734b29befcbbb53390cc93/result.json) · [完整搜索回填](../out/Spark233Check9ad77f8c7c6d4c7ba9421a2878bb56bc/result.json)
- [ ] 在真实前台验收自定义热键注册、触发与离开后释放，两扇 Explorer 窗口时显示目录菜单，内联工具栏的实际目录枚举，以及内联窗口自然出现与焦点交接。
- [x] 修复保存文件夹跳转设置时旧请求可用写盘前的模块状态重新启用原生监听。写盘完成后由应用线程读取当前状态并应用配置，停用时清除内联搜索任务和目标。隔离桌面验证保存 `Ctrl+Alt+J` 后停用关闭内联窗口且原生资源归零，重新启用恢复内联窗口、钩子及已保存的热键。目录选择和 Tab 打开完整搜索复测通过。 [生命周期](../out/Spark233Check20a827d7b57348d2a190f71441d80450/result.json) · [原生状态](../out/Spark233Check20a827d7b57348d2a190f71441d80450/folder-jump-native.log) · [目录选择](../out/Spark233Check46a88332b9ff460fbc65f7f013d15fb2/result.json) · [Tab](../out/Spark233Check1404a58acec547ef83173d65ef83ea5d/result.json)

## 10. 分词

- [x] 验证分词边界、偏移和智能拼接逻辑，并接入设置中心持久化配置（关闭策略、标点与拼接模式）。
- [x] 实机验证热键读取 WPF 文本框选区，复制原文并自动关闭。测试剪贴板预置了不同文本，以核对读取来源。
- [x] Windows 主桌面验证从剪贴板加载 `alpha, beta` 后拖选两个词。关闭标点时复制结果为 `alpha beta`，启用标点时为 `alpha, beta`，两次复制均自动关闭窗口。
- [x] 分词结果支持键盘选词。正式便携包和安装 ZIP 载荷均在非活动桌面从隔离的剪贴板历史条目打开分词。Tab 聚焦词块后按 Enter 选中、空格取消，Windows UI Automation 读到选中状态和预览文本。鼠标跨词拖选仍按默认设置排除逗号。 [修复前](../out/Spark233Check3f249fcf653d4258a7560385ab4eab1f/result.json) · [便携包](../out/Spark233Checke17c9b2318c74a709b19ae992d47f4d5/result.json) · [安装载荷](../out/Spark233Check0fd739661d1b43f9a7fc4a6987390ff0/result.json)

## 11. 定时关机

- [x] 验证相对及绝对时间解析、时间变动后的重新调度。
- [x] Windows 探针模式验证一分钟提醒、推迟十分钟、定时器面板取消和提醒窗口取消。推迟后提醒关闭，面板显示更新后的执行时间。
- [x] Windows 探针模式分别验证一分钟到期后显示关机、重启和睡眠动作；探针模式不调用系统电源 API。
- [x] 在独立 Windows 桌面用正式便携包的探针模式排程睡眠，向定时器窗口分别发送 `WM_POWERBROADCAST / PBT_APMRESUMEAUTOMATIC` 和 `WM_TIMECHANGE`，两次均重建提醒。通过原生托盘菜单读取计划时间并执行取消，确认提醒关闭、菜单恢复为 `Power timer` 且取消入口消失。 [验收记录](../out/Spark233Checkcdb9288e07c542009e85bdc90efcce9d/result.json)
- [x] 电源定时器的错误提示接入 Windows UI Automation 状态语义。正式便携包及安装载荷在隔离桌面通过 Shift+Tab、Tab 和 Enter 选择睡眠并提交，核对无效时间显示提示且未排程。用键盘改正后，提示清除并建立计划，再从托盘取消。探针模式不执行实际睡眠。 [修复前](../out/Spark233Check0ad649889f1f497abe686bc5b1567187/result.json) · [便携包](../out/Spark233Checka9c6fe8681d34f958f8f32c9e64dc25b/result.json) · [安装载荷](../out/Spark233Checkb97861c056734988a014be51b0dd1f34/result.json)
- [x] 补齐电源定时器的启动器结果、窗口、提醒按钮、校验提示和托盘状态的简繁体文案，支持「兩個小時後重新啟動」及繁体时间单位。隔离桌面验证三种语言的键盘排程、输入纠正、提醒重建和托盘取消。实际电源操作仍使用安全探针。 [简体便携包](../out/Spark233Checkd0bb7e4626124b6baf743734a53b24aa/result.json) · [繁体安装载荷](../out/Spark233Checkc980fcf3ba4a4a23a4f952f8dff46dba/result.json) · [英文安装载荷](../out/Spark233Check82a4a1bd1647454ba5695c5e867e2961/result.json)
- [x] 定时计划按本地日期标注次日，同一格式用于启动器、定时面板、提醒和托盘。英文、简体和繁体从启动器读到次日凌晨的关机结果。后台探针点击延后 10 分钟后核对提醒关闭、托盘显示新的睡眠时间，再取消并确认菜单恢复空闲。 [修复前](../out/Spark233Checkbe088b824dde47f0881b782d88211f6f/elements.txt) · [英文便携包](../out/Spark233Checkaf875cd6e4f547c795778a06cc64eef5/result.json) · [简体便携包](../out/Spark233Check78b77698d9cd4e048c70f6d524851353/result.json) · [繁体安装载荷](../out/Spark233Checkab3d08cc511d414cbb496c8d5aa264f7/result.json)
- [x] 定时电源和启动器休眠串行使用进程令牌的关机权限，防止重叠请求提前恢复权限。Windows 真实令牌用例验证执行期间权限开启、成功和失败后均恢复原值，并保留操作失败的错误码。用例未改变系统电源状态。正式包的 49 项非更新回归、格式检查、严格 Clippy、Release 构建、包 SHA-256 和安装卸载通过。便携包与安装载荷的安全探针均验证排程、系统消息重建提醒、延后与取消。 [便携包](../out/Spark233Check5b8f1365eb7742c788d1f31d01a4371c/result.json) · [安装载荷](../out/Spark233Check233b2418e3304f458502c3cabb914464/result.json) · [安装卸载](../out/Spark233SetupProbe-4583f67cd10f40b9a79f7566b4506c9b/result.json)
- [ ] 用隔离系统验收实际关机、重启、睡眠、启动器注销及休眠唤醒。当前账户查询本机 Hyper-V 虚拟机时被拒绝访问。

## 12. 桌面卡片

- [x] 验证窗口探针卡片显示时不抢焦点，并验证便签/截图/流量卡片布局持久化与跨屏边界钳制（`desktop_cards.rs` 单测通过）。
- [x] 完成统一卡片总览窗口（`Ctrl+Alt+D` 与托盘入口）、全屏自动退让监控与便签/截图/流量三类卡片边界变更实时同步至统一布局存储（`app/desktop_cards_view.rs`、`app/note_cards.rs`、`app/screenshot_cards.rs`、`app.rs`）。
- [x] 修复总览整组移动只更新布局记录、未移动原生窗口，以及移动后各卡片数据库仍保留旧坐标的问题。后台探针用主屏原点代替鼠标取样，验证便签、截图、流量和参考插件四张卡片保持尺寸、相对位置与置顶状态，并核对两份 SQLite 和四张卡片的总览记录。
- [x] 桌面卡片全屏退让接入便签、截图、流量、插件卡片和便签胶囊。在独立桌面的验收构建中，用自建全屏窗口句柄替代前台窗口取样，核对四张卡片和胶囊进入全屏降层、关闭退让恢复置顶、重新启用降层和退出全屏恢复置顶。
- [x] 启动时恢复上次打开的流量和已授权插件卡片。正式包读取隔离数据后，四张卡片按保存坐标及尺寸恢复置顶。显式关闭流量和插件卡片后，布局移除对应条目，下次启动只恢复便签和截图卡片。
- [x] 修复卡片恢复到已断开显示器坐标后不可见的问题。独立桌面用正式便携包从四个屏幕外坐标恢复便签、截图、流量和插件卡片。Release 复测核对原尺寸、两份 SQLite 和总览记录，重启后读回恢复的位置。可见卡片仍按原坐标恢复。 [正式包验收记录](../out/Spark233Check2659df9b7a574587837b34f5b979fc0d/result.json)
- [x] 卡片总览和托盘增加成组显隐入口。隔离桌面通过总览隐藏与恢复便签、截图、流量和插件卡片，确认每个窗口的句柄、位置、大小和置顶状态保持。逐项移除只关闭目标卡片，列表和布局清空，便签正文和截图历史保留。 [验收记录](../out/Spark233Check9ea485a94c204f668dd51950020bb4f4/result.json)
- [x] GPUI 卡片工作台从启动器打开，内嵌现有翻译和流量面板。Windows 非活动桌面验收了添加两类面板、拖动时更新位置、鼠标松开保存、统一显隐和关闭。新进程从复制的布局恢复同样的位置。Windows x64 Release、严格 Clippy 和 45 项非更新回归通过。 [编辑](../out/Spark233Checkef9fc6f3b8f24e9ab6433b23c8217f96/result.json) · [恢复](../out/Spark233Check7ef77f235e3d4f318f038ce35e7c8f14/result.json)
- [x] 卡片工作台可从添加菜单载入已有便签和截图，按模块启用状态展示选项。Windows 非活动桌面验收了便签编辑写入 SQLite、折叠和展开、移除后重新添加时保留编辑，以及移除截图卡片后保留原图 SHA-256。Windows x64 Release、严格 Clippy 和 45 项非更新回归通过。 [添加与编辑](../out/Spark233Check575cd8eca66044eaad8501e61e184dba/result.json) · [翻译和流量布局复测](../out/Spark233Check750b30b831104d5b89f85cf513a94207/result.json)
- [x] 卡片工作台内嵌剪贴板历史，可直接新建便签，并提供卡片的独立窗口入口。Windows 非活动桌面从测试库显示剪贴板条目，新建便签后自动聚焦编辑器，切到独立便签窗口时保留编辑和工作台布局。独立剪贴板窗口的历史图片 OCR 复测通过。Windows x64 Release、严格 Clippy 和 45 项非更新回归通过。 [工作台验收](../out/Spark233Checke9542d61634b4a3593a01b41426d68de/result.json) · [独立剪贴板验收](../out/Spark233Check328a83fdd22046e9962f00067c72cd46/result.json)
- [x] 卡片工作台的剪贴板、翻译、流量、截图和便签均通过独立窗口入口验收。每次切换都关闭工作台。剪贴板、翻译、流量和截图入口切换后布局文件哈希一致。 [剪贴板](../out/Spark233Checkfbc482cc00aa40f98bf44f401f317cb6/result.json) · [翻译](../out/Spark233Check187f53f9c0ca4019b05cc8566a864e50/result.json) · [流量](../out/Spark233Check345821d5e1424c559295640fdae4b59c/result.json) · [截图](../out/Spark233Check2502c047016c42379c77841dd32ae67d/result.json)
- [x] 工作台按桌面触发条点击消息的屏幕坐标选屏。Windows 隔离桌面探针用原生子窗口验证点击坐标、不抢焦点、停用后销毁、收到 `TaskbarCreated` 消息后重建，以及退出时清理。
- [x] 回贴写入后校验剪贴板所有者和序列号，激活前及发送前复核目标窗口进程。Windows 消息窗口回归通过关闭窗口和进程不符两种拒绝分支。Release 构建、严格 Clippy 和 48 项非更新回归通过，两种发布包校验通过。新便携包在后台复测工作台剪贴板、便签和布局保留。 [验收记录](../out/Spark233Check45f1d61ad5d4412296ee9f00d81f769d/result.json)
- [x] 修复工作台剪贴板卡片转到分词后只隐藏工作台的问题。便携包与安装载荷在非活动桌面用键盘打开剪贴板卡片，再从隔离历史条目打开分词。核对旧工作台 HWND 已销毁，重开时剪贴板卡片和布局文件保持一致。独立剪贴板入口也通过分词键盘和拖选复测。 [修复前](../out/Spark233Check378a8c9a756e47ad85067df4bdacbb3e/result.json) · [便携包](../out/Spark233Check5262f5a585ca4a78a5ced21f467291d1/result.json) · [安装载荷](../out/Spark233Checkf8145c0f278d481e917a67acc7a1a1b1/result.json)
- [ ] 实机验收卡片工作台回贴到打开工作台前的应用窗口，以及 Explorer 桌面触发条的显示、物理点击、设置切换、实际重启恢复和多屏工作区与 DPI。
- [x] 卡片工作台在运行中收到 Windows 显示器变化或工作区变化通知后，按窗口所在或最近显示器的工作区重新定位。正式便携包在非活动桌面收到 `WM_DISPLAYCHANGE` 和 `WM_SETTINGCHANGE / SPI_SETWORKAREA` 后，两次都将偏移窗口恢复到 Win32 报告的工作区，保留窗口句柄、置顶、内嵌剪贴板卡片和布局文件。严格 Clippy、Release 构建、48 项串行非更新回归和发布包 SHA-256 校验通过。 [验收记录](../out/Spark233Check60c32897feb441de8c27371ab577aad2/result.json)
- [x] 修复卡片工作台首次显示和显示变化后客户区与工作区不一致。创建时应用 GPUI 的初始摆放，再按 Win32 客户区补偿窗口边框。旧包客户区顶部超出工作区 4 像素，恢复后两侧各缩 8 像素。96 DPI 单屏非活动桌面上，正式便携包和安装载荷的初次显示及两类显示变化恢复后，客户区均与 1920 × 1032 工作区重合。置顶、卡片布局和键盘顺序复测通过。 [修复前](../out/Spark233Check72d0773bdf2f4a6d8ded8068e683393d/result.json) · [便携包](../out/Spark233Check66ad5b6af614490ea177f4137ba86dd1/result.json) · [安装载荷](../out/Spark233Checke1ff1486348948f5910253bb522b80c6/result.json) · [键盘](../out/Spark233Check8075a73da7db4ed49159843f9ef62a84/result.json)
- [x] 被动窗口的首次坐标换算使用目标显示器 DPI，缺省使用主显示器。正式便携包和隔离安装后的程序均通过剪贴板历史打开、图片 OCR、平移和归档。实际混合 DPI 仍待双屏验收。 [便携包](../out/Spark233Checkf3431ec667fa41668b75fe7191f87a57/result.json) · [安装后](../out/Spark233Check3390b3dfcdd4421ba40ac2ce6e9d6b34/result.json)
- [x] 修复隐藏期间落到屏幕外的桌面卡片重新显示后仍不可见的问题。显示前按当前工作区重新核对位置。隔离桌面将隐藏的便签、截图、流量和插件四张卡片移出虚拟屏幕，向测试进程投递显示变化消息，再从总览恢复，核对原窗口句柄、尺寸和置顶状态。正式便携包、安装载荷、49 项非更新回归、严格 Clippy 和发布包 SHA-256 校验均通过。 [修复前](../out/Spark233Checkc144768a96ac4e8881863a0894c8a9f1/result.json) · [便携包](../out/Spark233Check7267ed33c53a4a4187cbc2cb0463c338/result.json) · [安装载荷](../out/Spark233Check14f1cce7424f4ae0858d4938c9f79123/result.json)
- [x] 恢复按显示器全屏退让。便签、截图、流量、插件卡片及便签胶囊按窗口位置判断置顶，跨屏移动和整组迁移时重新判断。普通带边框最大化窗口、桌面窗口和自身前台窗口不触发卡片退让。单屏隔离验收构建传入全屏窗口句柄，核对四类卡片与胶囊在进入全屏、设置切换和退出时的置顶状态，并验证整组移动。正式包通过工作台开合、格式检查、严格 Clippy、49 项非更新回归、SHA-256 校验和隔离安装卸载。 [全屏探针](../out/Spark233Check4e974433742a42feb263390a693f9e62/result.json) · [正式工作台](../out/Spark233Checkc1c606656bfd4f0ab60df590d2e1c404/result.json) · [安装卸载](../out/Spark233SetupProbe-8871132fbc604d93b24e4b8206d79ceb/result.json)
- [ ] 实机验收运行中显示器热拔插、跨屏、缩放、Win+D、真实前台全屏退让与混合 DPI。当前测试主机连接一个显示器。

## 13. 云同步与数据

- [x] 全量和分模块备份纳入卡片工作台布局文件和截图历史索引。Windows 回归从空目录恢复可编辑截图、图钉坐标、原图像素和工作台布局。设置页可单独勾选桌面卡片和 AI 配置，后台通过原生保存对话框导出，确认取消两项会排除相应文件，截图索引和图片仍包含在归档中。 [界面导出验收](../out/Spark233Check4692cf32f6fd47a89271ccf57971b080/result.json)
- [x] 设置页选择归档后先校验并暂存，再走正常退出。新进程等待旧进程释放文件句柄后替换数据，启动时显示恢复结果。后台从设置页完成恢复，核对进程 ID 变化及恢复后的配置哈希。Windows 文件锁用例验证第二个文件替换失败时恢复第一个文件的原内容。 [恢复验收](../out/Spark233Checkc0e7887d88774582a737b993fce2ab1b/result.json)
- [x] 备份恢复先持久化原文件副本和事务记录，启动时在加载数据服务前处理未完成记录。Windows 回归实际强制终止两个子进程，验证文件阶段回滚旧文件并删除新建文件，插件设置提交阶段保留已完成的文件写入并补交 SQLite 事务。正式便携包从带未完成事务的隔离数据启动，确认回滚文件、清理事务记录并显示结果。正常恢复和重启复测通过。 [启动恢复](../out/Spark233Check2b8a8092bcad4eddadc813c92d057b65/result.json) · [正常恢复](../out/Spark233Check826d0b74613e4f859c9c81f00ec389dd/result.json)
- [x] Rust 客户端通过 `own` 的 `/api/pane/redeem` 用六位码配对，使用站点返回的 Worker 地址同步，凭据由 DPAPI 保存。密钥创建和 PBKDF2 包装由站点处理。客户端使用版本化 AES-256-GCM 密文信封，配对和撤销回环测试通过。
- [x] 实现 SQLite 待上传事务、便签变更自动入队与远端便签自动落库（`notes.sqlite3`）、剪贴板原图与缩略图加密上传 R2（`/v1/images/{id}/original|thumbnail`）、增量同步、冲突副本、彻底删除、断线重放和游标恢复（`sync.rs`、`notes.rs`、`app.rs` 单测与回环端到端测试通过）。
- [x] 交付全量及分模块导入导出、SHA-256 校验备份恢复和自定义大文件数据目录（`data_transfer.rs`、`settings.rs` 单测通过）。
- [x] 本地启动从源码构建的 `own` 和 Pane Worker，使用独立 D1、R2 和两份客户端数据完成六位码配对。向两端的待上传队列写入测试设置、便签和剪贴板图片，从正式设置页执行同步。两端均收到对方的主题和便签，远端设置未重新入队。通过 `own` API 和网页端解密模块读取两张便签和剪贴板条目，并从 R2 解密原图及缩略图。
- [x] 正式便携包在两个独立后台客户端中连接本地 `own` 与 Workerd，通过六位码配对，使用真实插件请求写配置并在设置页双向同步。白名单键先从 Alpha 到 Beta，再由 Beta 修改后同步回 Alpha。两端私有值各自保留，插件待上传队列清空，D1 只有该白名单键的两次加密变更。 [Alpha 上传](../out/Spark233Check4bf7644926bc46e381b63eb146811d20/result.json) · [Beta 拉取](../out/Spark233Checkb841d1add2ff484abb81b3a477a2824a/result.json) · [Beta 更新](../out/Spark233Checkef932210c39d439ea8b34aa8a5d4e01c/result.json) · [Alpha 拉取](../out/Spark233Checkffc99db930ea401292891e91341fd4a1/result.json)
- [x] 正式便携包和安装载荷在非活动桌面验收云同步设置的键盘顺序。Tab 从站点地址依次进入设备名、配对码和配对按钮。配对码留空时按 Enter，Windows UI Automation 读到六位数字校验提示，隔离数据目录中未生成凭据。 [便携包](../out/Spark233Check004f51f494b24d2b8f4ca43a458a2f96/result.json) · [安装载荷](../out/Spark233Check5b8e251a75f54686a1bf202647358aa8/result.json)
- [ ] 使用测试账号和独立同步空间验收线上配对、上传、拉取及 `own` 网页剪贴板显示。Windows 上确认生产 Worker 的 `/v1/records` 可达，未配对时返回 HTTP 401。线上 `own` 的 `/pane` 跳转登录页，剪贴板和便签接口在未登录时返回 HTTP 401。

## 14. 宿主、设置与交付

- [x] 修复便携包与安装载荷遗漏截图组件的问题。两种包共用原生组件装配流程。用匹配编译器版本的官方 Visual Studio x64 ATL 在工作区重建 `NativeCapture`，从已存在的发布目录重新装配便携包与安装 ZIP。两种包的 29 个载荷文件均通过 SHA-256 校验。

- [x] Windows x64 Release 构建、严格 Clippy、隐藏启动、托盘注册、单实例互斥与崩溃日志钩子已验证。
- [x] 补齐统一设置中心（`app/settings_view.rs`）、11 项能力实时启停（含热键/鼠标钩子/对话框钩子/窗口与流量租约释放）、全局热键无冲突实时重绑、自启动注册表、Win11 DWM 磨砂与深浅色/自定义字体/托盘显隐实时切换（`app/window_host.rs`）、简繁体/英文切换（`i18n.rs`）、系统字体枚举、启动自动检查与更新下载+SHA-256 严格校验+自替换重启（`updates.rs` 单测与 UIA 回环实测通过）、便携/安装打包脚本（`scripts/package-rust-portable.ps1`、`scripts/package-rust-setup.ps1`）及第三方许可声明（`THIRD_PARTY_NOTICES.md`）。
- [x] 完成 PowerShell 安装与卸载链。后台将包安装到含空格的临时目录，校验 29 个载荷文件、快捷方式、自启动值和 Windows 卸载命令。从安装目录启动并完成剪贴板历史 OCR。执行注册的卸载命令后，程序文件和该安装的登记均移除，用户数据、无关文件和原有快捷方式保留。测试将 Windows 集成写入隔离注册表项与快捷方式路径。
- [x] Win+V 停用修复后用重建的安装包复测隔离安装与卸载，确认 29 个文件、已安装程序的剪贴板历史 OCR、注册卸载及数据保留。当前账户的同名开始菜单快捷方式保留。 [验收记录](../out/Spark233SetupProbe-3955f4dd342e4aa6853a589e407cab75/result.json)
- [x] 修复旧安装器与 Electron 版 `spark233.lnk` 冲突导致默认安装中止的问题。Rust 版使用独立的开始菜单目录。用标准权限令牌运行正式脚本，安装到 `%LOCALAPPDATA%\Programs\spark233`，验证 29 个载荷文件、快捷方式、自启动和卸载登记。从安装目录在隔离桌面完成 OCR，通过登记命令卸载后确认本次目录和登记已移除，测试数据保留，原同名快捷方式 SHA-256 一致。含空格的自定义路径也已复测。 [默认路径](../out/Spark233SetupProbe-9fb2ad567fde4c019a1597ddaefb8506/result.json) · [自定义路径](../out/Spark233SetupProbe-ef76179bd8994f1ea81e83a39d21177e/result.json)
- [x] 为设置关闭、快捷链接删除、胶囊折叠与换边、卡片总览关闭及卡片行操作补充无障碍名称。正式便携包在独立桌面通过 Windows UI Automation 核对名称、调用和胶囊状态切换，并通过向启动器窗口投递 `WM_CHAR` 验证中文字符输入。 [验收记录](../out/Spark233Check20713a0929484c018d78eded0b9ee09b/result.json)
- [x] 正式便携包在独立桌面按 Tab 依次聚焦设置中心的关闭、通用与外观、能力与插件、启动器。Windows UI Automation 逐项读回焦点，按 Enter 后打开启动器设置并可操作快捷链接。 [验收记录](../out/Spark233Checkd13b6e5d14e4486384ad81fe236a0888/result.json)
- [x] 正式便携包在独立 Windows 桌面验收离线词典、流量详情和卡片工作台的 Tab 焦点循环，核对 Enter 打开查词历史、暂停采样和隐藏卡片。词典历史按钮报告开关状态，空历史提示可通过 Windows UI Automation 读取。 [词典](../out/Spark233Checkb4cc9f8164674f7ba2ca6aa067189cc2/result.json) · [流量详情](../out/Spark233Check67373dbda3e449988332e5c6bbd1cbc8/result.json) · [卡片工作台](../out/Spark233Check3983cc1c6093487b8f62a84e5175efc4/result.json)
- [x] 手势编辑器关闭按钮补充无障碍名称。独立桌面验证 Tab 从「导入 WGestures」移到关闭按钮，按 Enter 隐藏编辑器。截图历史验证工具栏和列表的 Tab 循环、跳过不可用的标注编辑按钮，以及按 Enter 打开 OCR 归档。为 OCR 空归档补充状态语义，Windows UI Automation 能读到「没有归档结果」。便携包和安装载荷复测通过，严格 Clippy、49 项非更新回归及发布包 SHA-256 校验通过。 [手势修复前](../out/Spark233Checkb0ac46cf0e2b4b869f8bc4831e7a8eca/result.json) · [手势修复后](../out/Spark233Check6f024f1e392644d6a3560d4c2bcfecd0/result.json) · [OCR 修复前](../out/Spark233Check73d14e445d3e4d9380ce3c64966cdf23/result.json) · [OCR 修复后](../out/Spark233Checka327e273ba7e4cc5b6162496635b8d64/result.json)
- [x] 翻译原文框的 Tab 和 Shift+Tab 可在翻译窗内切换焦点，原文和译文的离线查词按钮使用不同的无障碍名称。在隔离桌面验证 Shift+Tab 到原文查词按钮、Tab 返回原文框并继续到译文查词、译文框和工具栏，按 Enter 打开历史后可通过 Windows UI Automation 读取空状态。回环翻译后验证两个离线查词按钮分别读取原文和译文的选区。严格 Clippy、49 项非更新回归、Release 构建和两种发布包 SHA-256 校验通过。 [便携包](../out/Spark233Check47258110705d4587bc39d3e3dc41dcd4/result.json) · [安装载荷](../out/Spark233Check7b74b7359ef449b98c4c7c13bad6682a/result.json) · [离线查词](../out/Spark233Check1857d267ba7649d990d391cbff9c1a1c/result.json)
- [x] AI 对话和便签管理器复用翻译窗的 Tab 导航。独立桌面验证 AI 消息框可按 Tab 移到发送按钮和提供方设置，按 Enter 打开设置。便签正文可按 Tab 移到分类框，再按 Shift+Tab 返回。翻译窗键盘顺序也在新便携包复测通过。 [AI 修复前](../out/Spark233Checkba914453153c4d31987df48034a54433/result.json) · [AI 修复后](../out/Spark233Checkdc1681a1898b43f18d34858f409034f8/result.json) · [便签修复前](../out/Spark233Checkd62d64afc41647a1b8703850b0d42d71/result.json) · [便签修复后](../out/Spark233Checkb5054aec76154f0aa1421dc8de73c0c9/result.json) · [翻译复测](../out/Spark233Check4094c73cae5b44cb844e58938c8d31b3/result.json)
- [x] 剪贴板文本、备注和排除列表编辑页接入 Tab 导航，文本框提供 Windows UI Automation 可读名称。独立桌面用 Tab 和 Enter 保存排除程序和备注，重新打开核对值。文本编辑页用 Tab 和 Enter 回到历史。正式便携包和安装载荷通过复测，严格 Clippy、49 项非更新回归、Release 构建和发布包 SHA-256 校验通过。 [修复前](../out/Spark233Check9901988964124380946cae8af85aba35/result.json) · [便携包](../out/Spark233Checke1eaae9b707d45efaa62777cda2d3430/result.json) · [安装载荷](../out/Spark233Checka788a1d0e9c1486985db6f7adefa0575/result.json)
- [x] 启动器结果内容添加可访问的组角色，使 Windows UI Automation 能在列表项下读取已有名称。隔离桌面复测注销、休眠和计算结果，核对注销提示可取消。现有插件结果的图标、预览和文字附件动作通过回归。49 项非更新回归、严格 Clippy、Release 构建及发布包 SHA-256 校验通过。 [便携包](../out/Spark233Check48abed7bf690429a9573c47c4752a3b2/result.json) · [安装载荷](../out/Spark233Check9379b630bb734c42bb5d082b454b1e76/result.json) · [插件结果](../out/Spark233Check1642c93555ba477886e16bf5fe86fe75/result.json)
- [x] 修复从设置中心打开文件夹跳转设置时未取得键盘焦点的问题。通过设置入口主动激活窗口，文件对话框的被动显示路径保持原行为。非活动桌面用定向键盘消息复现旧包首个 Tab 未聚焦，新便携包和安装载荷均无需模拟激活即可按 Tab 循环遍历关闭和三个复选框，按空格启用自动跳转并核对设置文件，最后按 Enter 关闭。 [修复前](../out/Spark233Check82412e92731643089beab844b46fd460/result.json) · [便携包](../out/Spark233Check760b01d2f09e417289439f0ea650db0f/result.json) · [安装载荷](../out/Spark233Check42a5623d43d54312b1bb5cf3b1bc3968/result.json)
- [x] 超级面板设置的输入校验与保存结果接入 Windows UI Automation 状态语义。旧包可按 Tab 遍历控件，但无效时长未暴露为状态。新便携包与安装载荷均在非活动桌面验证 Tab、Shift+Tab 和 Enter，确认首次无效提交不写配置，改正后显示保存成功并核对长按时长和排除程序写入隔离配置。 [修复前](../out/Spark233Check8e70c9c3bf29432aa230a35766f61d59/result.json) · [便携包](../out/Spark233Check1fe7beeeda3b4c3f9bd7305f8ebc7859/result.json) · [安装载荷](../out/Spark233Checka40396a71e9f479d84118e486ef80129/result.json)
- [ ] 主桌面复核中文 IME 组字与候选框、讲述人实际朗读、尚未覆盖的窗口键盘顺序和混合 DPI。
- [x] 修复启动错误弹窗引发的 GPUI `RefCell already borrowed` 崩溃。占用超级面板热键后，旧版调用栈显示 `MessageBoxW` 在启动回调持有借用时执行了截图卡片恢复任务。新版在后台线程显示原生错误弹窗。Windows 复测确认弹窗显示热键冲突，关闭后进程以 0 退出且未产生崩溃日志。隐藏启动和托盘注册通过。
- [x] 修复热键冲突使初始化提前结束后，已显示的启动器仍能调用尚未注册的定时窗口并崩溃。初始化成功后才显示启动器，失败时释放启动器热键。隔离桌面用重复测试热键复现注册冲突，新安装载荷保持启动器隐藏，关闭错误提示后以 0 退出且无崩溃日志。新便携包通过 3 次直接启动、3 次隐藏启动和 12 次热键消息唤出。 [修复前崩溃](../out/Spark233Checkd3caee8162104e24af22e5af12917db0/data/logs/crash.log) · [冲突复测](../out/Spark233Check1ab810b86ffb4bd699c55ec4c42a4930/result.json) · [启动复测](../out/Spark233Perf-20261204-203924-520/results.json)
- [x] 修复保存便签后托盘退出时 `Pane.Native.dll` 报 `0xc0000409`。GPUI 退出回调停止鼠标钩子并等待原生线程结束。原便携包复现失败，新版主程序、正式便携包和安装载荷三轮隔离复测均正常退出。 [修复前](../out/Spark233Check0049af6f42e6453a827f8f11af89442a/result.json) · [修复后](../out/Spark233Check42a800f66f4749409b01e1b5db27c843/result.json)

## 15. 插件

- [x] 超级面板插件可按清单声明接收文字、文件列表或单张图片路径。参考插件进程验证选区载荷与 `selection.read` 权限拒绝。独立桌面注入文件选区后，通过 GPUI 实际执行动作，核对完整路径、顺序和图片路径，并验证仍可转交启动器。插件结果已加入 Windows UI Automation 状态树。 [多文件](../out/Spark233Check041f6d4461e54a49900b242aea7cd88a/result.json) · [单张图片](../out/Spark233Check32c7c4d8bae342d5b7b9f7ed739307f4/result.json)
- [x] 插件可声明托盘面板、启动器 Tab 入口和独立设置页。隔离桌面用参考插件验证三个入口、设置改变面板行为、停用关闭插件窗口并移除托盘入口，以及 Tab 恢复打开文件搜索。 [验收记录](../out/Spark233Check5cd0f3c3ce504a419968dca173900de5/result.json)
- [x] 插件面板的动作反馈接入 Windows UI Automation 状态语义。隔离桌面用参考插件验证设置页和托盘面板从关闭按钮 Tab 到插件动作，按 Enter 应用设置及执行动作，并读到 `Confirmed` 状态。停用后窗口和托盘入口关闭，启动器 Tab 恢复打开文件搜索。 [修复前](../out/Spark233Checkb286988817204ac0a6a746a3c12e6caf/result.json) · [便携包](../out/Spark233Check4218b9d047354653a485904ae784bb8d/result.json) · [安装载荷](../out/Spark233Check4cc88a7699934a5cad8943f6e885631f/result.json)
- [x] 宿主接入剪贴板文本读取与 Windows 打开目标。隔离桌面用真实插件进程验证缺少权限时拒绝两种请求，授予 `shell.open` 后启动自建无窗口程序。 [拒绝](../out/Spark233Check076db0f959c74650975d7cf3174036a6/result.json) · [打开目标](../out/Spark233Check6924480f908a43ff93328ad45ef2a532/result.json)
- 启动器、超级面板和插件面板的复制动作使用 Windows 剪贴板接口返回写入结果。失败时显示错误，启动器留在原窗口，超级面板只在写入成功后显示「已复制」。参考插件真实进程回归覆盖复制响应及权限拒绝，新便携包在隔离桌面复测未授权读取拒绝、授权打开目标和启动器附件动作。 [权限与打开目标](../out/Spark233Checkf104a4e287514c28a2e56f958162ad59/result.json) · [启动器附件](../out/Spark233Check085cb2961a5747f5b32d9d95c60a9cec/result.json)
- [x] 服务插件接入 `host/clipboard/write`，使用原有 `clipboard.write` 授权和 Windows 纯文本写入路径。实际插件进程在便携包上收到未授权拒绝，在安装载荷上收到空字符参数错误。格式检查、严格 Clippy、Release 构建、49 项非更新回归、包 SHA-256、隔离安装、安装后 OCR 和卸载通过。 [未授权](../out/Spark233Checkb6679cb5b14b47f3ac9ffa36d26bab1f/result.json) · [非法文本](../out/Spark233Check868890a41a2c4894af25768ebd0fdb36/result.json) · [隔离安装](../out/Spark233SetupProbe-66c3720805494b0a8bdff2a3b68b816c/result.json)
- [ ] 在独立的交互式 Windows 会话中验收插件授权后读取测试文本、服务请求实际写入，以及三个复制入口成功和失败的反馈。独立非交互窗口站已验证剪贴板读写，正式包在该站启动时进入 GPUI 无窗口模式。 [窗口站记录](../out/Spark233Checkbaf16831121640289a5c7eb036ae568b/uia.json)
- [x] 插件配置加入独立键空间、读写权限和按键声明的同步白名单。真实插件进程验证未授权拒绝、授权读写和新进程从复制的独立数据目录读回。回环测试核对允许项的加密上传、远端读回、本机键保留和停用插件的记录暂留本机。 [拒绝](../out/Spark233Checke9aaa9df15cc45119848d3f66acdea79/result.json) · [写入](../out/Spark233Check0185d118e67340ca9cf8af244c9e834e/result.json) · [重启读回](../out/Spark233Check3069f0a8a99942cb8bd0e6e193aab255/result.json)
- [x] 插件备份和恢复包含同步白名单中的配置值。Windows 归档回归验证恢复同步值和本机值、替换目标机同键待上传值、排除同步凭据和宿主同步记录。取消插件备份范围后，归档恢复不创建插件目录或同步数据库。
- [x] 宿主接入插件系统通知，复用 Windows 托盘，以插件显示名为标题。隔离桌面的真实插件进程验证了权限拒绝、托盘关闭、标题与正文超长的错误返回。 [权限](../out/Spark233Checkda4f38e8c24c4c0e89c99268a40ce010/result.json) · [关闭托盘](../out/Spark233Check0bd8d8821ef949c691bce44e9f8cdf64/result.json) · [标题](../out/Spark233Check4ff985aa8b1745f7b316313f36719687/result.json) · [正文](../out/Spark233Check6d98cc1b632549dba6ec2919af8ba0fe/result.json)
- [ ] 在实际 Windows 桌面验收授权插件通知显示与系统勿扰行为。
- [x] 插件启动器结果支持本地图标、副标题、选中预览、多动作与附件动作。隔离桌面验证图标和预览的 UI Automation 语义、普通菜单动作，以及通过剪贴板历史发送到启动器后，插件收到准确文本或原顺序文件路径。 [文本](../out/Spark233Check856fa4cdead64923b30ea546c39e2266/result.json) · [文件](../out/Spark233Checkf97cd971e6f54e50ac15c2c4737fc1c8/result.json)
- [x] 超级面板插件支持按请求 ID 显示流式文本、取消、权限受控的文本回写入口。真实插件进程验证取消后丢弃迟到片段、会话仍可用及文件选区不能回写文本。独立桌面夹具验证先显示片段、终稿后才启用「替换」、选区已失效时拒绝，以及未授权时无回写入口。实际成功写回源窗口仍列于超级面板实机验收。 [流式与失效保护](../out/Spark233Checkd2334476dd6c478b9d07bcc602f393b8/result.json) · [权限](../out/Spark233Check75c33a21817d4eaf924797e4d2a7d4ec/result.json)
- [x] 参考插件真实进程验证四类扩展点、权限、清单变化、停用和卸载（44 项单测外另行通过参考插件真实进程集成测试，且经 GPUI 设置中心 UIA 实测授权启用与停用切换）。
- [x] 接入设置中心插件目录与 `.zip` 压缩包安全安装（含路径穿越防护单测）、打开插件目录、授权启停、重载、卸载、卡片总览联动与备份归档（`plugins.rs`、`app/plugin_views.rs`、`app/desktop_cards_view.rs`、`app/settings_view.rs`、`data_transfer.rs`）。
- [x] 主桌面验证常驻模式下两个插件同时运行、面板同时打开并执行动作。服务插件注销自己的动态热键后，参考插件热键仍被占用；停用参考插件后其进程和热键释放，服务插件进程及面板保持可用，随后正常退出并保存状态。
- [x] Windows 主桌面验证常驻模式下启动器启用和卸载。新热键冲突时撤销授权并保留另一插件进程。冲突解除后重新授权成功，卸载释放热键、退出进程并移除插件目录。无响应插件也可从启动器发起卸载，再通过固定操作区强制停止并完成卸载。
- [x] Windows 主桌面验证启动器手动重载两个插件：旧进程退出，服务插件写入关停保存标记，两个新进程启动，静态和动态热键重新注册，授权标记保留；正常退出后进程与热键均释放。
- [x] Windows 主桌面验证双插件重载遇到无响应时，固定操作区的强制停止按钮可直接点击，随后两插件均完成重启并恢复热键。修改参考插件清单后重载，旧热键释放，新热键须重新授权，另一插件正常重启。
- [x] Windows 主桌面验证重载时已授权热键发生冲突：冲突插件保持授权并停止启动，另一插件正常重启。解除占用后再次重载，两个插件进程与热键恢复。
- [x] Windows 主桌面验证常驻插件动态热键：实际按键触发插件、插件主动注销后热键可重新注册；未授权请求被拒绝，热键冲突返回失败。插件异常退出后 Pane 保持运行、显示错误并释放热键；测试实例随后正常退出。
- [x] Windows 主桌面验证插件异常退出后，通过启动器重载可重新启动插件、重新注册动态热键并响应真实按键；Pane 和恢复后的插件随后正常退出。真实进程测试另覆盖请求交错、状态保留、握手拒绝、请求取消、插件不读取管道时仍能停止及停止后删除可执行文件。
- [x] Windows 主桌面验证正常退出时插件保存状态后退出；无响应插件显示“Force stop”和“Cancel quit”，取消退出后强制停止原进程并恢复插件，随后停用、强制停止和应用退出均完成且未遗留测试进程。
- [x] Windows 主桌面验证插件关停返回错误后，Pane 保持运行并重启已停止的插件，动态热键恢复。消除故障后再次退出，Pane 和插件均正常退出。
- [x] Windows 主桌面以隔离便签数据库注入写入失败。退出取消后草稿仍在编辑框，已停止的插件重新启动。解除写入故障后再次退出成功，并在数据库中核对便签仅保存一次。
- [x] Windows 主桌面通过回环镜像验收便携程序的更新重启。插件无响应时取消退出，原程序 SHA-256 保持不变，更新脚本未启动，插件可在强制停止后恢复。正常更新时插件先保存并退出，旧 Pane 进程退出后文件被替换，替换后的 SHA-256 与下载包一致。实测新 Pane 进程打开启动器并重新加载插件，测试进程均正常退出。线上发布源和安装包更新另行验收。

## 整版验收

- [x] 打包脚本直接调用 Cargo，并从同一目录装配原生组件。便携包与安装 ZIP 各 34 个载荷及安装外层清单通过 SHA-256 校验。流量服务从锁定源码构建，助手内嵌载荷与随包 ZIP 的 SHA-256 一致。两项词典回归通过，包含随包真实数据库查词。更新第三方声明后重建，复测安装、剪贴板历史 OCR、卸载和数据保留。 [安装验收](../out/Spark233SetupProbe-dc554492c3e34b72b154295ce9352852/result.json)

- [x] 桌面触发条点击坐标接入后，格式检查、严格 Clippy、Windows x64 Release 构建、47 项非更新回归及 3 项隔离桌面原生用例通过。重建便携包与安装包，两个包各 29 个载荷文件及安装外层清单通过 SHA-256 核对。新便携包通过工作台剪贴板和便签复测，新安装包串行通过隔离安装、剪贴板历史 OCR、登记卸载及数据保留。 [工作台验收](../out/Spark233Checkf8b50585cf25465e8c3ef699d57fbe59/result.json) · [安装验收](../out/Spark233SetupProbe-947257f63e0a49658281a2e100d32c58/result.json)

- [x] 恢复事务记录接入后通过严格 Clippy、Windows x64 Release 构建及 47 项非更新回归。两个发布包的 29 个载荷文件及安装外层清单通过 SHA-256 校验，新安装包通过隔离安装、OCR、登记卸载和数据保留验收。 [安装验收](../out/Spark233SetupProbe-f2236bb5c6bd46b5bff27050e65cdf37/result.json)

- [x] 备份恢复改为重启后应用，严格 Clippy、Windows x64 Release 构建和 46 项非更新回归通过。正式便携包和安装 ZIP 各 29 个载荷文件及安装外层清单通过 SHA-256 校验。安装包通过隔离安装、OCR、登记卸载和数据保留验收。 [安装验收](../out/Spark233SetupProbe-bada205ec634453b92d37748ad8bf2e6/result.json)

- [x] 补齐备份范围后通过严格 Clippy、Windows x64 Release 构建和 45 项非更新回归。正式便携包、安装 ZIP 各 29 个载荷文件与安装外层清单通过 SHA-256 校验。安装包通过隔离安装、剪贴板历史 OCR、登记卸载和数据保留验收。 [安装验收](../out/Spark233SetupProbe-862a11ad89014cf9bcc13169d2060de0/result.json)

- [x] 卡片工作台接入后重建正式便携包和安装包。各 29 个载荷文件及安装外层清单均通过 SHA-256 核对。新版安装包通过隔离安装、快捷方式与自启动登记、历史图片 OCR、登记卸载及数据保留验收。 [安装验收](../out/Spark233SetupProbe-780c7aecc15446f3955bc6e72834c308/result.json)
- [x] 工作台接入后的正式包后台性能复测。直接启动、隐藏启动、参考插件和三张内置卡片各 5 次新进程，另通过 30 次启动器唤出。 [原始样本](../out/Spark233Perf-20261204-162339-971/results.json)

- [x] 卡片总览显隐和取消固定修复通过格式化、严格 Clippy、Windows x64 Release 构建及非更新回归（45 通过、0 失败）。便携包、安装 ZIP 各 29 个载荷与安装外层清单通过 SHA-256 核对。安装包通过隔离安装、剪贴板历史 OCR、登记卸载和数据保留验收。 [安装验收](../out/Spark233SetupProbe-dbe2a5ced24546aaab2fd24e47743995/result.json)

- [x] 超级面板插件流式结果与回写入口接入后，Windows x64 Release、严格 Clippy 和非更新回归通过（45 通过、0 失败），六项真实插件进程测试通过。使用正式便携包原生 DLL 复测同一窗口切换输入框使原选区失效。两种包的 29 个载荷通过 SHA-256 核对。

- [x] 插件启动器结果接入后，Windows x64 Release、严格 Clippy 和非更新回归通过（45 通过、0 失败），另行通过参考插件真实进程的附件权限测试。两种包的 29 个载荷通过 SHA-256 核对，包内主程序与隔离验收构建一致。

- [x] 插件系统通知接入后，Windows x64 Release、严格 Clippy 和非更新回归通过（45 通过、0 失败）。便携包和安装 ZIP 的 29 个载荷文件通过 SHA-256 核对，重建后的安装载荷通过隔离桌面权限拒绝复测。 [验收记录](../out/Spark233Checkd4e4092d84664a48ad4a40a837d311a2/result.json)

- [x] 插件配置备份恢复接入后，Windows x64 Release、严格 Clippy 和非更新回归通过（45 通过、0 失败）。便携包和安装 ZIP 的 29 个载荷文件通过 SHA-256 核对，安装包通过隔离安装、剪贴板历史 OCR、登记卸载和数据保留验收。 [安装验收](../out/Spark233SetupProbe-daf4309b348345099b0ac24ab7444c99/result.json)

- [x] 插件配置与同步白名单接入后，Windows x64 Release、严格 Clippy 和非更新回归通过（45 通过、0 失败）。便携包和安装 ZIP 的 29 个载荷文件及安装包外层清单通过 SHA-256 核对。

- [x] 插件入口和宿主请求接入后，Windows x64 Release、严格 Clippy 和非更新回归通过（45 通过、0 失败）。两个包的 29 个载荷文件及安装包外层清单通过 SHA-256 核对。新版安装包通过隔离安装、剪贴板历史 OCR、登记卸载和数据保留验收。 [安装验收](../out/Spark233SetupProbe-394cea9872bf4e5da3fead5571bac26c/result.json)

- [x] 超级面板桌面便签和退出修复通过格式检查、严格 Clippy、Windows x64 Release 构建和非更新回归（45 通过、0 失败、17 项默认跳过），另行通过实际原生鼠标钩子安装与释放测试。便携包与安装 ZIP 的 29 个载荷文件及安装外层校验清单通过 SHA-256 核对。重建后的安装包再次通过隔离安装、剪贴板历史 OCR、卸载和数据保留验收。 [安装验收](../out/Spark233SetupProbe-36698090086042c58cf6924e7aa80f08/result.json)

- [x] 超级面板常用应用接入后，严格 Clippy 和 Windows x64 Release 通过，非更新回归 45 通过、0 失败、17 项默认跳过。重建两个发布包，并用正式便携包验证常用应用设置和启动链路。

- [x] 超级面板常用工具入口接回后，严格 Clippy 和 Windows x64 Release 通过，非更新回归 45 通过、0 失败、17 项默认跳过。重建便携包和安装包，各 29 个载荷文件通过 SHA-256 校验。

- [x] 超级面板目标识别补齐后，严格 Clippy 和 Windows x64 Release 通过，非更新回归 45 通过、0 失败、17 项默认跳过。重建两个发布包，正式便携包通过独立桌面无障碍复测。 [验收记录](../out/Spark233Check5317c5ddd5884330bfcecfcd1088ec0a/result.json)

- [x] ChatGPT 服务端撤销接入后，严格 Clippy 和 Windows x64 Release 通过，非更新回归 44 通过、0 失败、17 项默认跳过。重建两个发布包，正式便携包通过独立桌面无障碍复测。 [验收记录](../out/Spark233Checke646d8bcef964901b2e6b416d9624258/result.json)

- [x] OpenID 身份校验补齐后，严格 Clippy 和 Windows x64 Release 通过，非更新回归 43 通过、0 失败、17 项默认跳过。重建发布包，并用新安装包完成隔离安装、OCR 和卸载。 [验收记录](../out/Spark233SetupProbe-1e65cb2d579d4e8aa7a9bade2dc36b16/result.json)

- [x] ChatGPT 登录回调修复后，格式检查、严格 Clippy 和 Windows x64 Release 通过。非更新回归 43 通过、0 失败、17 项默认跳过。便携包和安装 ZIP 的 29 个载荷文件通过 SHA-256 校验，正式便携包通过独立桌面无障碍复测。 [验收记录](../out/Spark233Checke428e2d523264342a1b7fb9aaac291d1/result.json)

- [x] OCR 平移修复后，格式检查、严格 Clippy、Windows x64 Release 构建通过。非更新回归 42 通过、0 失败、17 项默认跳过。便携包和安装 ZIP 的 29 个载荷文件通过 SHA-256 校验，隔离安装及卸载复测通过。 [安装验收记录](../out/Spark233SetupProbe-b8c153a49bdf4b67b826f583d33e97d1/result.json)

- [x] 卡片可见性恢复修复后，Windows x64 Release、严格 Clippy 和非更新回归通过，42 项通过、0 失败。重建便携包和安装包，各 29 个载荷文件通过 SHA-256 校验。

- [x] 胶囊点击透传修复后重新构建 Windows x64 Release，严格 Clippy 通过，非更新回归 42 通过、0 失败。重建便携包和安装包，各 29 个载荷文件通过 SHA-256 校验。

- [x] 2026-12-04 桌面卡片及云同步配对修复后重新构建 Windows x64 Release，严格 Clippy 通过，非更新回归 42 通过、0 失败、16 项默认跳过。便携包和安装 ZIP 的 29 个载荷文件及安装包校验清单通过 SHA-256 核对。两种包均使用正式主程序。

- [x] spark233 更名后运行非更新 Release 回归，42 项常规测试、2 项实际 OCR 及 6 项真实插件进程测试通过。更新测试按要求跳过。

- [x] 完成常规模式启动耗时与待机内存基线实测（冷启动 218 ms、隐藏常驻 81.6 MB 私有内存 / 88.4 MB 工作集），并核对便携包与安装包 `SHA256SUMS.txt` 与 [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md)。
- [x] 正式便携包在非活动桌面完成直接启动、隐藏启动、参考插件和三张内置卡片各 5 次新进程测量，以及 30 次消息驱动的启动器唤出。 [性能原始样本](../out/Spark233Perf-20261204-151537-487/results.json)
- [x] 正式便携包三张内置卡片后台常驻 3 分钟，18 个取样点均保持原窗口可见，未生成崩溃日志。启动器使用定向热键消息快速开合 120 轮，均通过窗口画面和隐藏状态核对，首次试跑超时未复现。 [三卡常驻](../out/Spark233Perf-20261204-151957-859/results.json) · [快速开合](../out/Spark233Perf-20261204-152314-149/results.json) · [无固定等待开合](../out/Spark233Perf-20261204-152355-056/results.json)
- [x] 启动冲突修复前的正式便携包完成三张内置卡片 10 分钟后台常驻。60 个样本中三个窗口保持可见且句柄不变。宿主私有提交量为 86.52–87.38 MiB，私有工作集为 43.91–46.30 MiB，进程句柄数从 1,430 降至 1,412。第一个样本到最后一个样本的平均 CPU 占用折合一个逻辑处理器的 1.42%。 [原始样本](../out/Spark233Perf-20261204-202743-582/results.json)
- [x] 2026-12-03 使用最新工作树重新构建，复测真实 Everything 索引、Explorer 多选和目录跳转钩子释放、完整 ECDICT 查询及源库哈希。
- [x] 2026-12-03 复测 Windows 隐藏启动、托盘、探针卡片不抢焦点、剪贴板焦点归还、原生 HTML/RTF 与 Shift+Enter 回贴、多选图文及文件合并、AI 聊天和翻译窗口回环交互。Release 常规回归 44 通过、0 失败、11 项默认跳过，其中 Everything、Explorer 和 ECDICT 的 4 项已单独通过。
- [x] 2026-12-03 从设置中心修改超级面板长按为 600 ms 并添加排除程序，验证写入配置且重启后 UI 正确读回。独立探针验证便签热键打开和新建入口。键盘呼出超级面板的用例观察到窗口打开且未抢焦点。
- [x] 主桌面复测启动器热键打开，以及列表加载中按 Esc 隐藏窗口并归还焦点。
- [x] 修复剪贴板工具栏溢出窗口。Windows 鼠标探针命中 Close，验证窗口销毁并可重新注册原热键。
- [x] 使用带原生组件的当前构建复测启动器隐藏启动、热键唤出后首帧、搜索和 Enter 执行快捷方式。探针先独立执行测试快捷方式，再等待该条目成为选中结果，核对执行产物和启动器隐藏。
- [ ] 验收真实外部云同步和 AI 服务，详见对应模块。
- [ ] 线上更新链暂缓，等待恢复验收。
