# UgIME TSF 输入法（真·系统输入法）—— 设计与施工计划

> 目标：在 Windows「语言」里出现 **维吾尔语 (UgIME)**，Win+Space 可切，
> 任何程序（含管理员窗口、UWP、Edge、商店应用）都能直接输入，不再依赖全局钩子。

## 1. 为什么必须换形态

| 方案 | 管理员窗口 | UWP/商店应用 | 游戏(RawInput) | 安全软件 |
|---|---|---|---|---|
| 全局钩子（现状） | ❌ | ✅ | ❌ 偶发失效 | ⚠️ 易被标键盘记录器 |
| 钩子 + UIAccess（已完成） | ✅ | ✅ | ❌ | ⚠️ 同上 |
| **TSF 文本服务** | ✅ | ✅ | ⚠️ 部分 | ✅ 合规 |

## 2. 组成

```
UgIME64.dll  ← x64 应用加载（Notepad、Explorer、Edge…）
UgIME32.dll  ← x86 应用加载（旧程序、部分安装器）
```
两个 DLL 是同一份源码编两次，内部包含：
- `ITfTextInputProcessor` — 入口，Activate/Deactivate
- `ITfThreadMgrEventSink` — 跟踪焦点控件
- `ITfKeyEventSink` — OnTestKeyDown / OnKeyDown（核心，替代钩子）
- `ITfCompositionSink` — 组字生命周期
- `ITfDisplayAttributeProvider` — 组字文本的样式（虚线下划线）
- `ITfEditSession` — 真正的文本写入必须走 **编辑会话**（同步 RequestEditSession）

## 3. 注册（每用户，不需要管理员）

```
HKCU\Software\Classes\CLSID\{C1D1E5A0-...}\InprocServer32 = <dll 全路径>
HKCU\Software\Microsoft\CTF\TIP\{C1D1E5A0-...}\LanguageProfile\0x00000480\{P1}
      Description   = "维吾尔语 (UgIME)"
      IconIndex / IconFile
      Enable        = 1
```
`0x00000480` = 维语(中国) LANGID。注册后需广播 `WM_SETTINGCHANGE` 或重启 explorer 让语言栏刷新。

> 卸载脚本必须删干净上面两处，否则设置里的输入法会留残影。

## 4. 与本项目现有代码的复用

已经可以直接搬过去的：
- `TraditionalMap.cs` → 生成 C++ `KeyMap` 静态表（脚本一键生成，避免两处维护）
- `UeyTranslit.cs` → ULY 转写规则
- `Lexicon` / `Phrases` → 词库与短语（TSF 里改成读同一个 TSV）
- 候选栏 UI → TSF 里用 `ITfCandidateListUIElement` 接管（系统统一绘制，位置由系统算）

## 5. 施工顺序（估计 2~3 天）

1. **工具链**：VS Build Tools（VCTools + Windows SDK）→ 见 `check-toolchain.ps1`
2. **骨架**：微软 SampleIME 精简版，先做到「能注册、能出现在语言栏」
3. **按键**：KeyEventSink + 组字（打字母 → 编辑会话写 composition）
4. **候选**：先只做 1 个候选（空格上屏），跑通后再接候选 UI 元素
5. **双架构 + 注册脚本 + 卸载**
6. **测试矩阵**：记事本 / 写字板 / Edge / Word / 资源管理器搜索框 / 任务管理器（管理员）
7. **安装包**：Inno Setup，安装时注册、卸载时反注册

## 6. 已知坑

- **必须走编辑会话**：直接 `ITfRange::SetText` 会崩在部分应用里
- **x86/x64 双份**：只做 64 位的话 32 位程序里输入法不可用
- 组字过程不要让 `OnTestKeyDown` 返回 TRUE 却不消费（会吞键）
- UWP 里 `ITfContext` 的编辑会话是异步的，注意 `TF_ES_SYNC` 不要滥用
- 调试靠 `OutputDebugString` + DebugView，TSF 崩了整条输入链会静默失效
