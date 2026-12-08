<p align="center">
  <img src="icon_preview.png" alt="MsStoreAccountSwitcher Icon" width="96" />
</p>

<h1 align="center">微软商店账号快切工具 (MsStoreAccountSwitcher)</h1>

<p align="center">
  <b>无需打开 Microsoft Store，1 秒后台静默切换微软商店账号 —— 零外部依赖、约 140 KB 单文件绿色工具。</b><br/>
  <a href="README.md">English</a> | 简体中文
</p>

<p align="center">
  <img src="assets/screenshot.png" alt="微软商店账号快切工具界面截图" width="680" />
</p>

---

## 为什么做这个工具？

如果你在一台 Windows 电脑上有**多个微软账号**——尤其是：
- **大号在 Xbox App 玩游戏攒成就**，**小号在微软商店下载/共享已购游戏或 XGP 权限**；
- 或者需要频繁切换**不同区服的微软商店账号**下载/更新已购应用与游戏。

微软商店本身没有“切换账号”按钮，每次换号都得打开商店 → 点注销 → 重新登录，非常麻烦。使用本工具各账号保存一次快照后，**点一下即可后台静默秒切，全程不用打开微软商店**。

---

## 核心特性

- **后台静默秒切**：原子替换 `HKCU\Software\Microsoft\Windows\CurrentVersion\Store\PrimaryWebAccountId` 与微软商店 `Settings\settings.dat` 快照（自动清理旧 `.LOG` 事务日志，不破坏系统 `TokenBroker` 凭证池）。
- **Xbox App 联动模式**：勾选「切换后自动重启 Xbox App」，切完商店号自动重启 Xbox App，大号不动即可直接下载并运行新商店号里的游戏。
- **可选绑定 Windows 地区**：可按账号选配联动修改系统地区（国区/美区/港区/土区/阿区/菲区/日区等），也可以选择保持系统地区不变。
- **中英双语界面**：首次启动自动适配系统语言，右上角 `EN / 中文` 按钮一键切换。
- **自动深色 / 浅色模式**：自动跟随 Windows 10/11 系统主题（支持原生深色标题栏），切换系统主题时实时刷新。
- **自动回退保护**：首次及每次切换前自动保留备份，支持一键「回退上次状态」。
- **支持桌面快捷方式静默切号（CLI）**：
  ```powershell
  MsStoreAccountSwitcher.exe --switch "小号名称" --restart-xbox
  MsStoreAccountSwitcher.exe --switch "大号名称" --open-store
  ```
- **轻量安全、无需管理员权限**：基于 Windows 自带 .NET Framework 4.x 编译，不联网、不读取/解密任何密码。

---

## 1 分钟首次配置

1. **无密码 + 微软验证器账号建议（减少掏手机）**：
   - 在 **Windows 设置 → 账户 → 电子邮件和账户 → 其他应用使用的账户** 中把两个微软账号都添加并保持登录状态；
   - 在 `account.microsoft.com/security` 为两个账号绑定本机 **Windows Hello / PIN 通行密钥（Passkey）**，即使凭证过期也只需输本机 PIN 秒过。
2. **保存第 1 个账号**：打开 `MsStoreAccountSwitcher.exe`，点 **+ 保存当前商店账号为快照**。
3. **保存第 2 个账号**：打开微软商店 → 右上角头像点 **Sign out（注销）** → 点 **Sign in（登录）** 登另一个账号 → 回到本软件再点一次 **+ 保存当前商店账号为快照**。
4. **完成！** 之后直接点卡片上的 **一键静默切换** 即可。

---

## 隐私与安全说明

- 所有配置与账号快照仅保存在你本机的 `%LOCALAPPDATA%\MsStoreAccountSwitcher\` 目录中，**不上传任何数据、不发起任何网络请求**。
- 软件**从不接触、不存储、不解密**你的账号密码或私钥，全部身份验证仍由 Windows 官方 Web Account Manager（WAM / `TokenBroker`）处理。
- 无需管理员权限（`asInvoker`），仅操作当前用户的 `HKCU` 注册表项与 Store 本地配置目录。

---

## 从源码编译

Windows 10/11 无需安装 Visual Studio 或额外 SDK，直接运行：

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

重新生成多分辨率 Fluent 图标：

```powershell
powershell -ExecutionPolicy Bypass -File generate_icon.ps1
```

---

## 开源协议

[MIT License](LICENSE)
