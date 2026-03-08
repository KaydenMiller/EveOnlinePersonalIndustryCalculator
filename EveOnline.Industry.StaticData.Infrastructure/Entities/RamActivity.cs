using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class RamActivity
{
    public int ActivityId { get; set; }

    public string? ActivityName { get; set; }

    public string? IconNo { get; set; }

    public string? Description { get; set; }

    public bool? Published { get; set; }
}
