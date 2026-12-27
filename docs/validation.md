# Validation notes · 验证说明

## Local check of the 1.0.0 conversion workflow

Three KFB slides were processed locally with the existing x86 KFbio converter, requesting nine levels. Each result was compared with its corresponding SVS from the earlier workflow. Matching used the logical image directory and block index, so a different physical write order did not affect the comparison.

| Check | Observed result |
| --- | --- |
| Completed conversions | 3 of 3 |
| TIFF directories | 10 in each output, matching the corresponding reference |
| Encoded image data | All 162,527 tiles or strips matched their reference blocks by SHA-256 |
| Reader compatibility | OpenSlide opened all three outputs, reported seven resolution levels per slide and read a sample region at each level |

The comparison also checked image dimensions, compression, data type, block byte counts and TIFF tags other than physical offsets. The physical offsets varied, so whole-file checksums can differ. A TIFF directory count includes associated images and is distinct from the number of levels a viewer exposes.

These checks cover three local files and one converter setup. They do not establish compatibility with every scanner, KFB variant, file size or viewer. This is a comparison against existing SVS outputs, not a claim of lossless conversion from KFB. No slide, patient, path or label data is distributed with this project.

## What runs automatically

- `build.cmd test` uses synthetic files for queue, naming, cancellation, basic TIFF structure, CSV and language tests. When all three converter components are present it also checks invalid inputs.
- The included GitHub workflow runs the tests without the vendor converter and checks the contents of the release archive.
- Normal exports check the converter exit code and basic TIFF structure. They do not compare image blocks against a reference.

## 中文说明

在本机使用同一套 x86 转换器，请求 9 层，将 3 张 KFB 的结果与此前导出的对应 SVS 逐张比较。三张均成功转换，每张均有 10 个 TIFF 图像目录。按目录和图块序号匹配后，全部 162,527 个图块或条带的压缩数据均与参考文件一致。磁盘写入顺序有差异，因此整份文件的哈希值可能不同。

OpenSlide 可打开三张结果，每张均识别到 7 个分辨率层级，并可在各层抽读图像区域。请求层数、查看器识别的层数和包含附属图像的 TIFF 目录数分别计数。

这些结果仅代表本次 3 张切片和所用的转换器，不能外推到所有 KFB，也不能据此认定从 KFB 到 SVS 的转换无损。常规导出只检查退出码和基础结构。仓库自动测试使用模拟文件，未上传任何真实切片。
