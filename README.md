# GitHub 直连加速（GitHubBoost）

一个 Windows 桌面小工具：点一下，让 GitHub 走当前网络里最快的可用线路。

免安装、免 .NET 运行时，单个 exe，双击即用；不装服务、不驻留后台、随时一键还原。

![主界面](docs/screenshots/main.png)

当前版本 **v1.0.3** · 变更历史见 [CHANGELOG](CHANGELOG.md)

仓库：GitHub [lj874802276/GitHubBoost](https://github.com/lj874802276/GitHubBoost) · Gitee 镜像 [Destiny_cc/GitHubBoost](https://gitee.com/Destiny_cc/GitHubBoost)（国内访问更快）

---

## 特性

| | |
|---|---|
| **智能选 IP** | 从多个公开源拉取 GitHub 域名的 IP 清单，与本机内置清单合并，形成几十个候选 |
| **真实测速** | 对每个候选做 TCP 连接 **加** 带域名 SNI 的 TLS 握手，两段耗时相加排序；握手失败的 IP（多为污染/劫持）直接淘汰 |
| **安全写入** | 只把测速通过的域名写进 hosts，用独立区块包裹，不动你原有的任何一条记录 |
| **只留最新一份** | 每次加速前先清掉 hosts 里**所有** GitHub 相关旧记录——包括手工粘贴的、别的工具留下的失效条目，避免旧 IP 把域名钉死 |
| **自动备份** | 每次写入前备份原 hosts，保留最近 10 份 |
| **写后验证** | 真的访问一次 GitHub，把当前延迟显示在界面上 |
| **一键还原** | 删掉自己写的区块，同时清掉历史遗留的 GitHub 旧映射行，其余字节原样保留 |
| **无残留** | 不装服务、不写注册表、不开机自启 |

## 下载与运行

1. 到 [Releases](https://github.com/lj874802276/GitHubBoost/releases/latest) 下载 `GitHubBoost.exe`（约 47 MB）。
2. 双击运行，弹出用户账户控制（UAC）时点「是」。
3. 点「一键加速」，等 6–15 秒。

> **关于 UAC**：写 `hosts` 需要管理员权限，程序已在清单里声明这一点，所以**双击时会自动请求提权，不需要手动右键「以管理员身份运行」**。拒绝提权则只能查看状态，无法加速。

适用系统：Windows 10 / 11 x64。

## 界面怎么看

- 左上状态：`未加速` / `处理中…` / `已加速`
- 三个指标：
  - **当前延迟** —— 最近一次实测的 GitHub 延迟，**点这张卡片可随时重测**
  - **生效域名** —— 本次写入 hosts 的条数
  - **数据来源** —— 在线源 / 内置源
- 表格：每个域名的**最优 IP、延迟、状态**；延迟 <300 ms 绿色、<800 ms 橙色
- 状态列显示「不可用 / TLS 被阻断」，说明该域名在当前网络下被拦，换 IP 也救不了（见下文）
- 没有加速记录时，「还原 hosts」是灰的；若 hosts 里有遗留的旧 GitHub 记录，按钮会重新亮起，可一键清干净
- 所有提示都是应用内深色弹窗，不使用系统消息框；任务进行中关窗口会先二次确认

加速后的样子：

![加速完成](docs/screenshots/accelerated.png)

## 命令行

```powershell
# 无界面自检：跑完整流程并写日志，结束后自动还原 hosts
GitHubBoost.exe --selftest        # 日志：%TEMP%\GitHubBoost_selftest.log

# 静默还原（不弹窗，适合做快捷方式或计划任务）
GitHubBoost.exe --restore

# 直接打开使用帮助窗口
GitHubBoost.exe --help
```

## 写进 hosts 的内容

```
# ==== GitHubBoost BEGIN (auto generated, do not edit) ====
20.27.177.113   github.com
20.205.243.168  api.github.com
...
# ==== GitHubBoost END ====
```

区块之前，本工具会删除 hosts 中其它来源的 GitHub 记录（未注释的映射行），保证文件里只有这一份最新数据；被删掉的内容在写入前的备份里可完整找回。这解决了一个常见坑：手工粘贴的旧 IP 失效后会把 github.com 钉死，比不加速还糟。

原文件按**字节级无损**方式读写，你原来的注释、中文、格式都不会被改坏。备份位于：

```
%LOCALAPPDATA%\GitHubBoost\backup\hosts_20261206_103245.bak
```

## 它解决不了的

实测（2026-12-06）以下域名在 **TLS / SNI 层被重置**，换任何 IP 都连不通，属于链路层阻断，hosts 无能为力：

- `raw.githubusercontent.com`
- `gist.github.com`
- `github.global.ssl.fastly.net`

工具会如实把它们标成「TLS 被阻断」，不做虚假承诺；这类资源需要镜像站或其他手段。

反之，`github.com`、`api.github.com`、`codeload.github.com`、`objects/release-assets/media/user-images/avatars` 等主站与静态资源域名，加速后通常可用且明显变快。

## 常见问题

**杀毒软件报毒？**
单文件自包含 exe 体积大、要管理员权限、要改 hosts，容易触发启发式误报。可加白名单，或按下面的方式用源码自行编译。

**加速后过几天又慢了？**
GitHub 的 IP 会轮换，隔几天重新点一次「一键加速」即可。

**会影响我 hosts 里原来的内容吗？**
不会。只在自己的标记区块内增删，其余字节不动，并且每次写入前备份。

**需要装 .NET 吗？**
不需要，exe 已内置运行时。

**为什么只有 Windows？**
当前实现基于 WinForms 与 Windows hosts 机制。Linux / macOS 的 hosts 路径与写入方式不同，暂不支持。

## 从源码构建

需要 .NET SDK 10：

```powershell
cd src\GitHubBoost
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o ..\..\build --nologo
```

产物为 `build\GitHubBoost.exe`，自包含单文件，可拷到任意 Win10/11 x64 机器运行。

## 目录结构

```
src/GitHubBoost/
  GitHubBoost.csproj      工程定义（net10.0-windows / win-x64 / 自包含单文件）
  app.manifest            管理员权限 + PerMonitorV2 DPI + UTF-8
  app.ico                 程序图标
  Program.cs              入口 + --selftest / --restore / --help
  Core/Models.cs          数据模型
  Core/EmbeddedHosts.cs   内置兜底 IP 清单
  Core/HostsFile.cs       hosts 读写（无损、区块、备份、刷新 DNS）
  Core/SourceProvider.cs  在线数据源（4 个源依次尝试）
  Core/SpeedTester.cs     并发 TCP + TLS 测速
  Core/Accelerator.cs     五步编排与写后验证
  UI/Controls.cs          深色主题、圆角按钮、进度条
  UI/Widgets.cs           状态灯、指标卡
  UI/Chip.cs              朴素状态标签
  UI/HelpDialog.cs        使用帮助弹窗
  UI/NoticeDialog.cs      统一提示 / 确认弹窗
  UI/MainForm.cs          主窗体
docs/screenshots/         文档截图
LICENSE
README.md
```

## 数据源

按优先级依次尝试，任一成功即用：

1. `https://raw.hellogithub.com/hosts`
2. `https://cdn.jsdelivr.net/gh/521xueweihan/GitHub520@main/hosts`
3. `https://ghproxy.net/https://raw.githubusercontent.com/521xueweihan/GitHub520/main/hosts`
4. `https://gh-proxy.com/https://raw.githubusercontent.com/521xueweihan/GitHub520/main/hosts`

全部失败时使用内置清单（`EmbeddedHosts.cs`，版本 2026-12-06），保证离线也能用。IP 数据来自 GitHub520 项目，在此致谢。

## 更新记录

每次功能改动都会同步上调版本号并记录在 [CHANGELOG.md](CHANGELOG.md)，界面右下角、exe 文件属性、Release 标签三处版本号始终一致。要查看每个版本改了什么，直接看那个文件即可。

## 许可

[MIT](LICENSE)