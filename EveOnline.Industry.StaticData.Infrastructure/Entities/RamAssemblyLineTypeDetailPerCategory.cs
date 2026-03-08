using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class RamAssemblyLineTypeDetailPerCategory
{
    public int AssemblyLineTypeId { get; set; }

    public int CategoryId { get; set; }

    public double? TimeMultiplier { get; set; }

    public double? MaterialMultiplier { get; set; }

    public double? CostMultiplier { get; set; }
}
