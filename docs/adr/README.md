# ADR 索引

> ADR 前缀 = 6 位版本号（major/minor/patch 各两位补零）+ 同版本序号；如 `000305-01` ↔ `v0.3.5`。

## 列表

| ADR | 主题 |
| --- | --- |
| [000101-01](000101-01-lock-mewui-version.md) | 锁定 MewUI 包版本 |
| [000101-02](000101-02-mewdock-docking-engine.md) | MewDock 作为停靠引擎 |
| [000101-03](000101-03-compile-time-composition.md) | 编译期组合，无 DI、无插件加载 |
| [000101-04](000101-04-nativeaot-v1-target.md) | NativeAOT 是 v1 发布目标 |
| [000102-01](000102-01-native-chrome-window.md) | 自绘标题栏走 DWM 原生帧扩展 |
| [000103-01](000103-01-category-tree-first-class.md) | 分类树独立实体 |
| [000104-01](000104-01-activity-context-navigation.md) | 活动栏上下文驱动的三栏导航 |
| [000105-01](000105-01-launch-context-interaction-model.md) | 启动上下文交互模型 |
| [000106-01](000106-01-launch-item-multi-category.md) | 启动项多分类 |
| [000106-02](000106-02-derived-item-kind.md) | 启动类型为推导维度 |
| [000200-01](000200-01-host-tool-modules.md) | 宿主 + 编译期工具模块 |
| [000201-01](000201-01-three-layer-plugin-host.md) | 三层插件宿主 |
| [000202-01](000202-01-host-independent-startup.md) | 宿主独立启动 |
| [000203-01](000203-01-plugin-lifecycle-states.md) | 插件生命周期分层词 |
| [000204-01](000204-01-plugin-admin-panel.md) | 插件管理面板共享模块 |
| [000205-01](000205-01-mewdock-shell-adapter.md) | MewDockShell 幂等 adapter |
| [000300-01](000300-01-mewui-020-upgrade.md) | MewUI 0.19.1 → 0.20.2 升级 |
| [000301-01](000301-01-plugin-dir-model.md) | 单一主插件目录 + 链接开发目录 |
| [000303-01](000303-01-plugin-admin-merge.md) | 插件管理收敛设置→插件 |
| [000304-01](000304-01-mewui-021-upgrade.md) | MewUI 0.20.2 → 0.21.1 升级 |
| [000305-01](000305-pane-caption-menu-trim.md) | 工具标题栏隐藏自动隐藏按钮 + 剪 Options 冗余项 |
| [000400-01](000400-01-mewui-023-upgrade.md) | MewUI 0.22.1 → 0.23.0 升级（MewDock 重写适配 + 破坏性 API/行为迁移） |
| [000401-01](000401-panel-dock-layout.md) | 底部面板停靠位置调整（Panel 左缘靠活动栏、侧边栏止于 Panel 上沿） |
