using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class MapRegionJump
{
    public int FromRegionId { get; set; }

    public int ToRegionId { get; set; }
}
