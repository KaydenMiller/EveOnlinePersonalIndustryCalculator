using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class Skin
{
    public int SkinId { get; set; }

    public string? InternalName { get; set; }

    public int? SkinMaterialId { get; set; }
}
