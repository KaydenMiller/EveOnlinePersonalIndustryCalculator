using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class IndustryActivityProbability
{
    public int? TypeId { get; set; }

    public int? ActivityId { get; set; }

    public int? ProductTypeId { get; set; }

    public decimal? Probability { get; set; }
}
