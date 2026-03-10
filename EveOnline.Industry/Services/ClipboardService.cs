using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input.Platform;

namespace EveOnline.Industry.Services;

public class ClipboardService
{
    private IClipboard? _clipboard;

    public void SetClipboard(IClipboard clipboard)
    {
        _clipboard = clipboard;
    }

    public void InitializeFromTopLevel(TopLevel topLevel)
    {
        _clipboard = topLevel.Clipboard;
    }

    public async Task CopyCellAsync(string value)
    {
        if (_clipboard is null) return;
        await _clipboard.SetTextAsync(value);
    }

    public async Task CopyRowAsync(IEnumerable<(string header, string value)> cells)
    {
        if (_clipboard is null) return;
        var text = string.Join("\t", cells.Select(c => c.value));
        await _clipboard.SetTextAsync(text);
    }

    public async Task CopyGridAsync(IEnumerable<IEnumerable<(string header, string value)>> rows)
    {
        if (_clipboard is null) return;

        var sb = new StringBuilder();
        var first = true;

        foreach (var row in rows)
        {
            var cells = row.ToList();
            if (first)
            {
                sb.AppendLine(string.Join("\t", cells.Select(c => c.header)));
                first = false;
            }
            sb.AppendLine(string.Join("\t", cells.Select(c => c.value)));
        }

        await _clipboard.SetTextAsync(sb.ToString());
    }
}
