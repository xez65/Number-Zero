# 《霓虹茶舍》可复现音频源

本目录维护本项目原创音符事件、程序乐器、环境声与拟音生成源。音乐没有采样外部录音或调用现成旋律库。已有器物音来自本项目 2026-10-27 的固定随机种子合成脚本；2026-11-14 独立复算的 13 个 WAV 哈希与外层原文件全部一致。

`production-score.json` 可以直接编辑每首的速度、拍号、乐器、音高、音符起点、时值、声像与音量。10 个独立编曲覆盖营业暖场、营业暗流、后室、回忆、揭露、火场和四种余波；不以统一变速制作差异。

在 Unity 工程根目录运行，Python 需安装 numpy；本轮实际 Python/numpy 版本见 `Work/ReleaseReadiness20261113/audio/reproducibility-verification.json`。

```powershell
python Tools/audio/reproduce_project_foley.py Work/ReleaseReadiness20261113/audio/source-reproduction
python Tools/audio/render_production_audio.py --output Work/ReleaseReadiness20261113/audio/candidates --project-foley Work/ReleaseReadiness20261113/audio/source-reproduction
python Tools/audio/verify_production_audio.py Work/ReleaseReadiness20261113/audio/candidates --report Work/ReleaseReadiness20261113/audio/waveform-verification.json
```

输出为 48,000 Hz、16 位 PCM WAV。配乐与环境声为双声道，交互拟音为单声道。音乐按小节循环，延音跨越循环边界；环境底声采用周期频谱生成。生成程序限制峰值，技术验证核对文件哈希、帧数、采样率、声道、触顶样本与循环边界。所有数值都不能替代听评。

正式导入由 Unity 编辑器中的 `NeonTeahouse.Editor.ProductionAudioBuilder.Install()` 完成。它只使用公共 API，并要求正式 Mixer 已由编辑器创建或合法复制；不会手写 Mixer YAML 或反射创建分组。默认沿用现有授权 Mixer 的 Music、LobbyMusic、Sfx、Voice 四子组及同名暴露参数，Master 总量叠加到子组。Mixer 的 MIT 授权由主代理附于正式音频目录。

音乐和环境声按 Vorbis 质量 0.75、Streaming、后台加载导入；短拟音按 PCM、DecompressOnLoad 导入。现有 `ambience_zhujian.mp3` 保持原文件及导入设置，作为未安装正式目录时的兼容回退，不列入本轮新增来源核验结论。

试听入口为 `Work/ReleaseReadiness20261113/audio/listen.html`。候选音频在本轮技术校验完成时尚未进行实际听评或 Unity 播放验证，清单分别记录素材存在、绑定、实机播放与听评状态。独立声音样本、正式混音和实际输出设备应分别记录。
