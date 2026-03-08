using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class EveIcon
{
    public int IconId { get; set; }

    public string? IconFile { get; set; }

    public string? Description { get; set; }
}
