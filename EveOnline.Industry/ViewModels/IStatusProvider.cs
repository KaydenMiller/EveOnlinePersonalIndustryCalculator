using System;

namespace EveOnline.Industry.ViewModels;

public interface IStatusProvider
{
    string StatusBarText { get; }
    event Action? StatusBarTextChanged;
}
