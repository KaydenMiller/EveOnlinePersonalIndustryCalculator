using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class InvTypeReaction
{
    public int ReactionTypeId { get; set; }

    public bool Input { get; set; }

    public int TypeId { get; set; }

    public int? Quantity { get; set; }
}
