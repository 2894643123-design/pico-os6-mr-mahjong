# PICO OS 6 MR 麻将（单机试玩版）

此仓库备份 Space Pro / OS 6 原生 XR 的 Unity（团结引擎）工程，包含游戏代码、美术资源、场景与项目设置。不是 OS 5 或 VRChat 版本。

- 原工程：PICO/Solo
- 游戏版本：1.0.2
- 编辑器：团结引擎 1.10.2（2022.3.62t14），需要 Android 构建支持
- 主场景：Assets/NightTable.unity
- 打开前，从有授权的本地副本或 PICO 开发者渠道获取 PICO XR SDK 6.3.2（com.bytedance.pico.xr），解包放到 Packages/com.bytedance.pico.xr/，然后用团结引擎打开本仓库根目录，切换 Android 平台。
- 不含第三方 PICO SDK、APK、编辑器缓存及发行签名。若要更新已发行的 APK，需使用原有发行证书，切勿把密钥提交到 Git。
- 公开库不分发文泉驿正黑（WenQuanYi Zen Hei）字体。恢复原显示效果时，请从原工程或合法字体来源获取该字体，放回 Assets/Ivory/Night.ttf。保留了 Unity 的 .meta 文件。
