using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_menu_item</c> (Core module).</summary>
public class MenuItem
{
    public int Id { get; set; }
    public string MenuTitle { get; set; } = string.Empty;
    public int Level { get; set; }
    public int OrderHint { get; set; }
    public bool Status { get; set; }
    public string? AdditionalParams { get; set; }
    public int? ParentId { get; set; }
    public int? ScreenId { get; set; }
    public MenuItem? Parent { get; set; }
    public Screen? Screen { get; set; }
}
