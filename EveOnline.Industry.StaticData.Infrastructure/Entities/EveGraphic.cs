using System;
using System.Collections.Generic;

namespace EveOnline.Industry.StaticData.Infrastructure.Entities;

public partial class EveGraphic
{
    public int GraphicId { get; set; }

    public string? SofFactionName { get; set; }

    public string? GraphicFile { get; set; }

    public string? SofHullName { get; set; }

    public string? SofRaceName { get; set; }

    public string? Description { get; set; }
}
