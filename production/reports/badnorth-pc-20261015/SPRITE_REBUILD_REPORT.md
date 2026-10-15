# PC Sprite 原画布重建

可复用脚本：`production/scripts/badnorth-pc-rebuild-sprites.py`。
交付位置：`D:/BadNorth_PC_Extract/portable-sprites/manifest.json` 及同目录 1043 张 PNG。不写 Client。

从 PC 数据读取一次，按真实 atlas 裁切范围取解码后的 RGBA，按 packing rotation 反向恢复一次，再按原始 textureRectOffset 放回 m_Rect 画布。保留 pivot 和 PixelsToUnits。没有生成图像、网格遮罩、滤镜或缩放；包括 alpha 为零处的 RGB 编码也完整保留。

本源 1043 个 Sprite 的 packing rotation 均为 0；327 个需要非零 trim placement。全部通过图集边界、原画布边界、粘贴后逐 RGBA 字节一致、PNG 保存后逐 RGBA 字节一致检查。四周补充区域保持透明零值。

清单以原 serialized file + pathID 唯一标识；PNG 文件名附 identity 哈希，重名不覆盖。rawReferences 可直接将原始导出的 GUID + fileID 指向重建 PNG。独立审查发现三个语言图的同名 128×128 Texture 导入 Sprite 不等价于实际 78/80×83 Sprite；已移出 rawReferences，保留真正 Sprite 路径。现在核验 1039 个 raw reference key，无任何 key 指向多个源对象。单图别名必须原画布、pivot 和 PPU 均相同；四个不等价候选（包括原先已筛掉的 Swordsman0001 同名 Texture）单独记录 synthetic-non-equivalent，不参与映射。4 个引擎内置图（UISprite、Knob、InputFieldBackground、UnitySplash-cube）没有 raw PNG 导出，以 engine-builtin-not-exported 明示，不虚构 GUID；它们的原始图像仍已提取。其余映射错误 0。修复前后全部 1043 个 PNG 实际 SHA-256 相同，证据见 sprite-alias-fix-validation.json。

最终运行退出码 0。PNG sha256、解码 rgbaSha256、原画布尺寸、pivot、PPU、trim 放置、atlas rect、packing 设置和原始 ID 均在消费清单中。该校验证明像素与元数据重建，不代替项目内 shader 渲染或视觉验收。
