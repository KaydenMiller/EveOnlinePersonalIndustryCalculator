using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class InvUniqueName
{
    public int ItemId { get; set; }

    public string ItemName { get; set; } = null!;

    public int? GroupId { get; set; }
}
