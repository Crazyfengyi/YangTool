# Excel 与文本转换工具

`DataChange.cs` 提供 Unity 编辑器窗口，入口为 **YangTools > DataTool > DataChange**。工具依赖项目中的 EPPlus（`OfficeOpenXml`），只在 Unity 编辑器中编译。

在 Project 窗口选中 `.xlsx` 或 `.txt` 文件，在工具窗口选择转换模式和输出目录，再点击 **转换**。`Excel2Txt` 读取第一个工作表的前两列，输出 `#键` 和下一行的值；`Txt2Excel` 按 `#` 分隔文本，生成包含键和值两列的 `Test1` 工作表。

输出目录初始值是代码中的本机路径，使用前需要通过 **Select Folder** 改为有效目录。转换会删除并重建输出目录中的同名文件；文本解析依赖换行格式和 `#` 分隔符，使用前应检查输入格式并保留原文件。当前说明依据代码整理，未执行文件转换。
