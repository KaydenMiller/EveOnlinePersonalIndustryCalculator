using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class IndustryActivity
{
    public int TypeId { get; set; }

    public int ActivityId { get; set; }

    public int? Time { get; set; }
}
