// SPDX-License-Identifier: AGPL-3.0-or-later
// Quest dialogue sheet layout adapted from Questionable/Data/QuestDialogueText.cs.
using Lumina.Excel;
using Lumina.Text.ReadOnly;

namespace Saucy.Quests;

[Sheet("QuestDialogueText")]
internal readonly struct QuestText(ExcelPage page, uint offset, uint row) : IExcelRow<QuestText>
{
    public uint RowId => row;
    internal ReadOnlySeString Key => page.ReadString(offset, offset);
    internal ReadOnlySeString Value => page.ReadString(offset + 4, offset);
    ExcelPage IExcelRow<QuestText>.ExcelPage => page;
    uint IExcelRow<QuestText>.RowOffset => offset;
    static QuestText IExcelRow<QuestText>.Create(ExcelPage page, uint offset, uint row) => new(page, offset, row);

    internal static string? SheetName(string script)
    {
        var offset = script.LastIndexOf('_') + 1;
        return offset > 0 && offset + 3 <= script.Length ? $"quest/{script.Substring(offset, 3)}/{script}" : null;
    }
}
