using System;

namespace Ohrm.Domain.Entities;

/// <summary>Table <c>ohrm_theme</c> (CorporateBranding module).</summary>
public class Theme
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Variables { get; set; }
    public byte[]? ClientLogo { get; set; }
    public string? ClientLogoFilename { get; set; }
    public string? ClientLogoFileType { get; set; }
    public int? ClientLogoFileSize { get; set; }
    public byte[]? ClientBanner { get; set; }
    public string? ClientBannerFilename { get; set; }
    public string? ClientBannerFileType { get; set; }
    public int? ClientBannerFileSize { get; set; }
    public byte[]? LoginBanner { get; set; }
    public string? LoginBannerFilename { get; set; }
    public string? LoginBannerFileType { get; set; }
    public int? LoginBannerFileSize { get; set; }
    public bool ShowSocialMediaIcons { get; set; }
}
