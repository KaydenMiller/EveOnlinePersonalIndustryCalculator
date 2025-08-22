using System.ComponentModel.DataAnnotations.Schema;

namespace EveOnline.Industry.Domain.Aggregates;

[Table("industry_job")]
public class IndustryJob : Entity<int>
{
    
}

public class LineItem : Entity<int>
{
    public int I { get; set; }
}