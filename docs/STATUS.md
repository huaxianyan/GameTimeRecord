# GameTimeRecord 交接

## 当前主线

维护 Windows 本地游戏时间记录。当前仓库版本为 `0.3.0`，版本号以 `Directory.Build.props` 为准。App 层已从 WPF 迁移到 Avalonia 12，界面与剪贴板写入完成替换，主界面已按原型评审采纳的 D 版暖纸编辑风落地，业务规则和 SQLite 数据格式不变；下一步是人工检查新界面并发布 `v0.3.0`。

## 接手入口

- [README](../README.md)：功能、开发命令和项目结构。
- [v0.3.0 发布说明](release-notes/v0.3.0.md)：当前版本变更。
- `src/GameTimeRecord.Core`：会话与时间统计规则、SQLite 存储。
- `src/GameTimeRecord.App`：Avalonia 界面、ViewModel 和剪贴板写入。
- `tests/GameTimeRecord.Tests`：领域规则与真实数据库入口测试。
- `tests/GameTimeRecord.App.Tests`：ViewModel 与真实 SQLite 流程测试。
- 本地工具链与操作约定见本地 `AGENTS.md`。

## STATUS-001：整理交接与已知边界

- 日期：2026-10-13。
- 仓库：`huaxianyan/GameTimeRecord`，分支 `main`，整理前基线 `2ccadbf`。
- 业务规则：开始增加游玩次数，恢复不增加。暂停期间不计时，多个游戏可并行，每个游戏最多一个未结束会话。退出前先暂停或结束正在计时的游戏。
- 历史故障：统计复制曾因剪贴板占用而闪退。基线已集中处理写入与失败反馈，四项统计共用同一写入入口。
- 历史验证：旧记录描述过剪贴板占用实验与用户反馈。最初导致持续占用的现场条件仍未复现。
- 本轮完成：补交接文档与 README 入口，同步约定和私有归档。
- 工具链阻塞：`global.json` 的 `latestPatch` 范围与当前共享 SDK 不匹配。先补齐机器级兼容 SDK，保留锁定文件，旧记录中的绕过做法不作为接手默认方案。
- 验证边界：本轮未运行构建、测试或复制实验，未打开应用、修改真实数据库或发版。文档推送后的 CI 与线上 Release 均未查询。
- 下一步：按实际问题选择会话规则、SQLite 或剪贴板入口验证。复制故障需保留诊断结果，成功反馈只表达是否写入成功。
- 已被 STATUS-002 取代：SDK 锁定改为 `10.0.400`，App 迁移到 Avalonia 12，剪贴板旧入口移除。

## STATUS-002：用 Avalonia 重写界面并替换剪贴板写入

- 日期：2026-12-22。
- 仓库：`huaxianyan/GameTimeRecord`，分支 `main`，基线 `12454d9`。
- 目标：参考 TrophyShots 技术方案，用 Avalonia 12 + CommunityToolkit.Mvvm 重写 App 层，保持现有功能与旧数据库兼容，重做界面并解决统计复制问题。
- 改动：
  - `global.json` 锁定从 `10.0.302` 调整为 `10.0.400`，本机 `10.0.403` 满足 `latestPatch`；替代 STATUS-001 的 SDK 阻塞处理。
  - `SqliteGameRepository` 从 App 移入 Core，库表结构与数据文件路径未改。
  - App 层由 WPF 改为 Avalonia 12.1.1，重做主窗口、游戏编辑、事件时间、消息与确认对话框。
  - 移除旧 `ClipboardWriter` 的 WPF OLE 预检与同步重试，改为后台线程 Win32 `CF_UNICODETEXT` 写入，间隔 40/120/280 ms 重试；失败提示保留系统错误与占用进程；新增 `--selftest clipboard` 自检入口。
  - 新增 `tests/GameTimeRecord.App.Tests`；发布 CI 改为还原、格式化检查与测试整个 `GameTimeRecord.slnx`。
- 验证：
  - `dotnet build GameTimeRecord.slnx -c Release`：0 警告 0 错误。
  - `dotnet test GameTimeRecord.slnx -c Release`：Core 4 项、App 2 项全部通过。
  - `dotnet format GameTimeRecord.slnx --verify-no-changes --no-restore`：通过。
  - 剪贴板自检连续 10 次全部成功并恢复原剪贴板文本；发布包内 exe 再跑 3 次成功。
  - 发布脚本产出 `GameTimeRecord-win-x64.zip` 与单文件 exe，文件版本 `0.3.0.0`。
  - 打开应用并截图核对主界面与新建游戏对话框渲染。用户要求后台测试后停止前台 UI 自动化，后续交互流程由 ViewModel 集成测试覆盖。
- 数据边界：界面检查使用 `work/data` 临时数据库，未读取或改动用户真实数据库。旧库兼容依据为 SQLite 建表与读写代码未改动（仅命名空间调整），未对真实旧库执行迁移测试。
- 旧结论作废：STATUS-001 与 0.2.x 记录的「冷启动首次复制必失败源于系统级占用」被用户否定（其他程序复制正常），本轮未复现该结论；新写入入口不依赖该归因。
- 未完成：未创建发布标签与 GitHub Release；未在真机上人工点击验证四项统计复制按钮；未对真实旧数据库文件做兼容实测。
- 下一步：发版前人工走一遍复制按钮与修改事件时间，推 `v0.3.0` 标签触发发布流程。

## STATUS-003：按评审采纳的暖纸编辑风落地界面

- 日期：2026-12-22。
- 仓库：`huaxianyan/GameTimeRecord`，分支 `main`。
- 设计流程：用 prototype-design 与 justskill-design 做了四版主界面原型（A 浅色原生、B 深色游戏库、C 荧光数据面板、D 暖纸编辑风），看板上 A、D 保留，B、C 弃用；补了 E 合并稿后用户反馈不如原稿，最终采纳 D。最终设计源为 `design/design.html`，评审副本保留在 `prototypes/01-主界面`。
- 界面改动：
  - 全局暖纸主题：底色 `#F3EEE4`、侧栏 `#EDE6D9`、朱红强调 `#9C3A26`、暖白表面 `#FAF6EE`；主窗口使用自绘标题栏 `PaperTitleBar`，Avalonia 12 通过 `WindowDecorations="BorderOnly"` 保留边框与缩放，未使用已移除的 `ExtendClientAreaChromeHints`。
  - 主窗口：264 宽游戏目录栏（序号、当前标记、游玩/暂停圆点）、宋体标题与 Georgia 衬线大数字、整条四项统计带、账本式可折叠游玩记录与事件时间线；开始/暂停/恢复/结束按钮按层级区分，侧栏与对话框统一暖纸样式。
  - ViewModel：补上近似时长、精确时长、首次/最后游玩日期时间拆行、游玩次数说明、游玩记录计数、会话折叠与选中状态；对应 `DurationFormat`。
- 验证：
  - `dotnet build GameTimeRecord.slnx -c Release`：0 警告 0 错误。
  - `dotnet test GameTimeRecord.slnx -c Release --no-build`：Core 4 项、App 4 项全部通过（新增会话折叠与时长格式化测试）。
  - `dotnet format GameTimeRecord.slnx --verify-no-changes --no-restore`：通过。
  - 用 Avalonia.Headless + Skia 后台渲染核对主界面（未游玩、正在游玩、已暂停）与游戏编辑、事件时间、错误提示三个对话框，未激活桌面窗口、未发送键鼠输入；临时数据目录 `work/preview-data` 未触碰真实数据库。
  - 发布脚本补上 Debug 验证包路径与保留 pdb：产出 `artifacts/win-x64-debug/GameTimeRecord.exe` 与 `artifacts/GameTimeRecord-win-x64-debug.zip`。
- 未完成：未在真实桌面上人工操作自绘标题栏（拖动、最小化、最大化）与复制按钮；未创建 `v0.3.0` 标签或 GitHub Release。
- 下一步：人工走一遍新界面的标题栏、复制按钮和修改事件时间，确认后推 `v0.3.0` 标签发布。

## STATUS-004：修正截图暴露的界面问题

- 日期：2026-12-22。
- 背景：用户在看板采纳 D 版落地后的真实窗口截图中指出顶部白边、统计数字被裁切、右侧滚动条压字及按钮状态层级问题。
- 改动：
  - 四个窗口增加 `ExtendClientAreaToDecorationsHint="True"`，配合 `WindowDecorations="BorderOnly"` 去掉顶部 8px 白边。
  - 统计带去掉 58/42px 大数字，累计时长与游玩次数统一为 20px、行高 26px，避免 Georgia 下伸字形被裁切。
  - 游玩记录列表右侧预留 12px 滚动条槽；主操作按钮按 `CanStart`/`IsPlaying`/`IsPaused` 动态切换 `primary`，禁用态不再保留实心主色。
- 验证：
  - `dotnet build -c Debug`、`dotnet build -c Release`：0 警告 0 错误；Debug/Release `dotnet test` 各 8 项通过。
  - `dotnet format --verify-no-changes --no-restore`：通过。
  - 用临时目录启动真实窗口并经 `PrintWindow` 后台抓图核对：顶部白边消失，统计数字完整显示，滚动条位于内容右边界外侧且摘要文字完整；未操作真实数据库，未发送键鼠输入。
  - Debug 包：`artifacts/win-x64-debug/GameTimeRecord.exe` SHA-256 `93efb8c181b9ec138eaef51894eae60c6c6bee034728b8c9f4d622e04d9d831b`；`artifacts/GameTimeRecord-win-x64-debug.zip` SHA-256 `1317216161c19967c258d0d3ef1e3877b1b78256469a30fbf11b78cae90aba21`。
- 下一步：请用户在真实窗口确认标题栏、统计区、滚动条与按钮状态；确认后推 `v0.3.0` 标签发布。

## STATUS-005：游戏列表按最后游玩时间排序

- 日期：2026-12-25。
- 改动：
  - `SqliteGameRepository.GetGamesAsync` 按每个游戏最近一次游玩事件时间倒序返回，未游玩过的游戏排最后，同时间按名称和 ID 稳定排序；正在游玩或暂停中的当前会话参与排序。
  - `MainViewModel` 在开始、暂停、恢复、结束和修改事件时间后重载游戏列表，保持当前选中项；主窗口操作完成后同步列表选中项并滚动到可见位置。
- 验证：
  - Core 与 App 各新增 1 项排序测试：固定时间戳验证最近游玩、未结束会话与未游玩游戏顺序；ViewModel 测试验证开始游戏后移到列表首位。
  - `dotnet build -c Debug/Release`：0 警告 0 错误；Debug/Release `dotnet test` 各 10 项通过；`dotnet format --verify-no-changes --no-restore` 通过。
  - 只读查询本机数据库核对：当前顺序为最近游玩的「恶魔城 绝望的和声」在最前，「战神 崛起」最后；未改动真实数据库。
  - Debug 包：`artifacts/win-x64-debug/GameTimeRecord.exe` SHA-256 `7da0002ef3dfb74bdd0419527eb3cabbdae5433b88b0371b44cd9c0645cc95ac`；`artifacts/GameTimeRecord-win-x64-debug.zip` SHA-256 `369a7c207cf3f1ac7dda0972c66cc62fa8a4956361f9bd0caef0a500614cb043`。
