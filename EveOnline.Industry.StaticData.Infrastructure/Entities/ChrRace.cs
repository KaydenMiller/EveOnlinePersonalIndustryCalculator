using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class ChrRace
{
    public int RaceId { get; set; }

    public string? RaceName { get; set; }

    public string? Description { get; set; }

    public int? IconId { get; set; }

    public string? ShortDescription { get; set; }
}
