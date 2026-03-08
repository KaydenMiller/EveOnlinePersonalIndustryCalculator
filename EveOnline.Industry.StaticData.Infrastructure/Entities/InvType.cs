using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class InvType
{
    public int TypeId { get; set; }

    public int? GroupId { get; set; }

    public string? TypeName { get; set; }

    public string? Description { get; set; }

    public double? Mass { get; set; }

    public double? Volume { get; set; }

    public double? Capacity { get; set; }

    public int? PortionSize { get; set; }

    public int? RaceId { get; set; }

    public long? BasePrice { get; set; }

    public bool? Published { get; set; }

    public int? MarketGroupId { get; set; }

    public int? IconId { get; set; }

    public int? SoundId { get; set; }

    public int? GraphicId { get; set; }
}
