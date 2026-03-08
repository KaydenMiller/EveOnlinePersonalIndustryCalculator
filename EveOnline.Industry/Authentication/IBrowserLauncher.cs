using System;

namespace EveOnline.Industry.Authentication;

public interface IBrowserLauncher
{
    void LaunchUri(Uri uri);
}
