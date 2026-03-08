using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class InvMetaType
{
    public int TypeId { get; set; }

    public int? ParentTypeId { get; set; }

    public int? MetaGroupId { get; set; }
}
