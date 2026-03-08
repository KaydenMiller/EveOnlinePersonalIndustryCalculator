using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class DgmTypeEffect
{
    public int TypeId { get; set; }

    public int EffectId { get; set; }

    public bool? IsDefault { get; set; }
}
