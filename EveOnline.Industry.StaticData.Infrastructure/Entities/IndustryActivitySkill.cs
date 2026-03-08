using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class IndustryActivitySkill
{
    public int? TypeId { get; set; }

    public int? ActivityId { get; set; }

    public int? SkillId { get; set; }

    public int? Level { get; set; }
}
