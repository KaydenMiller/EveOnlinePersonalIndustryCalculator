using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class SkinMaterial
{
    public int SkinMaterialId { get; set; }

    public int? DisplayNameId { get; set; }

    public int? MaterialSetId { get; set; }
}
