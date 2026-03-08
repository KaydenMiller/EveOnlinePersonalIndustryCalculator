using System;
using System.Diagnostics;

namespace EveOnline.Industry.Authentication;

public class ProcessBrowserLauncher : IBrowserLauncher
{
    public void LaunchUri(Uri uri)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = uri.ToString(),
            UseShellExecute = true
        });
    }
}
