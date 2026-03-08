using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class IndustryBlueprint
{
    public int TypeId { get; set; }

    public int? MaxProductionLimit { get; set; }
}
