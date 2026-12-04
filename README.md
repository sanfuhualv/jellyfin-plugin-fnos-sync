<p align="center">
  <img src="assets/icon.png" width="128" height="128" alt="飞牛实时同步 Logo">
</p>

<h1 align="center">飞牛实时同步</h1>

<p align="center">飞牛影音与 Jellyfin 的收藏、已观看和播放进度双向同步插件。</p>

<p align="center">
  <a href="https://github.com/sanfuhualv/jellyfin-plugin-fnos-sync/releases">下载</a> ·
  <a href="LICENSE">许可证</a>
</p>

## 功能

- Jellyfin 状态修改后自动推送至飞牛影视，查看媒体时按需拉去飞牛影视状态。
- 支持轻量检查、每日完整核对和冲突策略。
- 当两端媒体 ID 不同，可配置路径映射，核对同一文件后作为替代匹配方案。

当前版本 **1.0.2**，适用于 **Jellyfin 12.4 / .NET 10**。页面自动刷新适配 Jellyfin Web，其他客户端效果可能不同。

## 安装

在 Jellyfin「控制台 → 插件 → 仓库」添加以下地址，安装后重启：

```text
https://github.com/sanfuhualv/jellyfin-plugin-fnos-sync/releases/latest/download/manifest.json
```

手动安装可从 Releases 下载插件 ZIP，停止 Jellyfin 后解压到配置目录的 `plugins/FnosSync_1.0.2/`，再启动。

## 使用

1. 打开插件设置，填写飞牛地址、账号和密码，选择 Jellyfin 用户，保存并测试连接。
2. 两端挂载路径不同时，在「媒体路径映射」添加路径前缀规则，可先测试转换结果。
3. 点击「发现映射」，检查路径核对依据和未匹配原因，保存后启用同步。
4. 在「控制台 → 计划任务 → 飞牛媒体库同步」设置检查时间。

路径规则示例：`/media/movies` → `/volume/media/movies`，会把前者下的文件完整路径转换到后者。支持多条规则、嵌套前缀和 Windows 路径；路径大小写严格区分。规则只用于识别媒体，不会移动文件。文件名或内部目录不同，请为子目录设置规则，或手动填写媒体映射。

发现预览保留已保存的手动映射；一对多、多对一和反向映射冲突不会自动接受。修改规则后须重新预览，保存后才用于后续自动发现。

默认首次只建立基线，双方冲突保留待处理。请避免其他同步器同时写入相同媒体状态。

迁移或备份时，请同时保留 Jellyfin 数据目录中 `fnos-sync/credentials/` 的密文与密钥文件；不要公开上传这些运行文件。

---

第三方项目，与 Jellyfin、飞牛官方无隶属关系。采用 [GPL-3.0](LICENSE)，第三方说明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)，本版本源码见 [v1.0.2](https://github.com/sanfuhualv/jellyfin-plugin-fnos-sync/tree/v1.0.2)。
