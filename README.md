# UgIME — 维吾尔语输入法 / ئۇيغۇرچە كىرگۈزگۈچ

A lightweight Uyghur input method for Windows. Types real Uyghur (ئۇيغۇرچە) into any
application: traditional **KBDUGHR1** key layout (KLID 00000480) **and** Latin
transliteration (ULY) — switchable at runtime.

轻量级 Windows 维语输入法：传统键位（微软 KBDUGHR1）+ 拉丁转写（ULY）双模式，
候选栏、词库学习、自定义短语、屏幕键盘、等级系统，全部离线运行。

---

## 功能 / Features

| | 中文 | ئۇيغۇرچە |
|---|---|---|
| 双输入模式 | 传统键位 / ULY 转写 | كۇنۇپكا تاختىسى / لاتىنچە يېزىق |
| 候选栏 | 跟随光标、翻页、Ctrl+1~5、深色 | تاللاش تاختىسى |
| 词库 | 边打边学，频率排序 | سۆز ئامبىرى |
| 自定义短语 | 触发词 → 整段文本，TSV 导入导出 | ئىبارە باشقۇرۇش |
| 维语标点 | ، ؛ ؟ « » | تىنىش بەلگىلىرى |
| 屏幕键盘 | 点击输入，适合平板 | ئېكران كۇنۇپكىسى |
| 管理员窗口 | UIAccess 签名版可输入任务管理器 / UAC | ئۇيغۇرچە يېزىش |
| 等级系统 | 字数 → 经验 / 等级 / 称号 / 成就 / 连续天数 | دەرىجە سىستېمىسى |

Runs fully offline. No telemetry, no network code in the input path.

---

## 构建 / Build

Requires Windows + .NET Framework 4.x (`csc.exe` ships with Windows).

```bat
build.bat                       :: dev build  -> bin\UgIME.exe
tools\build-uia.ps1             :: signed uiAccess build -> C:\Program Files\UgIME\
installer\build-setup.ps1       :: single-file installer -> dist\UgIME-Setup-x.y.z.exe
```

`build-uia.ps1` creates a self-signed code-signing certificate (`CN=Rewayat UgIME`),
trusts it locally, signs the exe and copies it into `Program Files`. That is what makes
typing into elevated windows possible — Windows only honours `uiAccess="true"` for
signed binaries living in a secure location.

> ⚠️ Never apply `src\app-uia.manifest` to an unsigned build: Windows will refuse to
> start the process. Dev builds use `build.bat` and carry no manifest.

## 源码结构 / Layout

```
src\            C# sources (single-exe, no NuGet, .NET Framework only)
  Program.cs        tray, hotkeys, key handling, menu
  TraditionalMap.cs KBDUGHR1 key table  (single source of truth)
  UeyTranslit.cs    ULY -> Uyghur rules
  CandidateForm.cs  candidate bar
  KeyboardForm.cs   on-screen keyboard
  Stats.cs          levels / achievements / streaks
  NotifyToast.cs    level-up toast
  Lexicon.cs        learned word frequency
  Phrases.cs        custom phrase expansion
tsf\            C++ TSF text service (work in progress)
tools\          build + deploy scripts
installer\      single-file setup builder
tests\          headless E2E (key injection, capture, stats)
```

## 数据文件 / Data

Everything lives in `%APPDATA%\UgIME\`:

| file | 内容 |
|---|---|
| `words.tsv` | 学到的词与频次 |
| `phrases.tsv` | 自定义短语 |
| `stats.ini` | 等级 / 字数 / 连续天数 / 成就 |
| `ui.txt` | 主题、字号、标点开关 |
| `kbdpos.txt` | 屏幕键盘位置 |

## 等级系统 / Levels

1 character of Uyghur text = 1 XP (Latin and punctuation are not counted).
Levels: 300 → 800 → 1500 → 2500 → 4000 → 6000 → 8500 → 12000 → 16000, then +5000 each.
Titles at Lv 1/3/5/7/10/15, nine achievements, daily streak.

## 路线图 / Roadmap

- [x] 传统键位 + ULY 转写
- [x] 候选栏 / 词库 / 短语 / 标点
- [x] 屏幕键盘
- [x] UIAccess（管理员窗口可输入）
- [x] 等级系统
- [ ] **TSF 文本服务**（真·系统输入法，语言栏可切换）— 见 `tsf\README.md`
- [ ] 自动更新（GitHub Releases）

## License

MIT — see [LICENSE](LICENSE).

Third-party notice: the traditional key table was generated from Microsoft's published
`KBDUGHR1` layout data (KLID 00000480); no Microsoft code is included.

---

## 自动更新 / Auto update

App checks a manifest 6 s after start and then every 6 h (menu → 检查更新… also works).

Sources are tried in order until one answers:

1. `%APPDATA%\UgIME\update.txt` line 3 (custom URL — for testing / self-hosting)
2. `https://cdn.jsdelivr.net/gh/<owner>/<repo>@main/version.json`
3. `https://raw.githubusercontent.com/<owner>/<repo>/main/version.json`
4. `https://ghfast.top/https://raw.githubusercontent.com/<owner>/<repo>/main/version.json`

`version.json` (repo root):

```json
{ "version": "0.9.1",
  "url": "https://github.com/<owner>/<repo>/releases/download/v0.9.1/UgIME-Setup-0.9.1.exe",
  "sha256": "<64 hex>", "size": 81920,
  "notes": "修复…", "force": false }
```

Download is SHA-256 + size verified; a bad file is deleted and nothing is installed.
The installer runs `/S /LAUNCH` (silent, then restart the app). Because it writes to
`Program Files` it needs admin — expect **one UAC prompt** per update.

Owner/repo default to `rewayat/ug-ime`; override in `src/UpdateService.cs` or
per-machine with `update.txt` (line 1 owner, line 2 repo).

### Cutting a release

```powershell
powershell -File release.ps1 -Version 0.9.1 -Notes "短语导入修复" -Push
```

That bumps the three version constants, builds everything, writes `version.json`
(with hash/size and the GitHub release URL), commits, tags and pushes.
Then attach `dist\UgIME-Setup-0.9.1.exe` to the `v0.9.1` release (the GitHub
workflow does this automatically when a `v*` tag is pushed).

### Logs

`%APPDATA%\UgIME\update.log` — every check, download and launch attempt.