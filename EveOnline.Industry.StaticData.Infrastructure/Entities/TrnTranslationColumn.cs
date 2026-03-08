using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class TrnTranslationColumn
{
    public int? TcGroupId { get; set; }

    public int TcId { get; set; }

    public string TableName { get; set; } = null!;

    public string ColumnName { get; set; } = null!;

    public string? MasterId { get; set; }
}
