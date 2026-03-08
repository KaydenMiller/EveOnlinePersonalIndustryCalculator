using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class InvName
{
    public int ItemId { get; set; }

    public string ItemName { get; set; } = null!;
}
