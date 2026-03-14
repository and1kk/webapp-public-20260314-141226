namespace WebApiP33.Dtos.Users;

public sealed class AppearanceSettingsDto
{
    public string Mode { get; set; } = "light";
    public string PrimaryColor { get; set; } = "#2AABEE";
    public string AccentColor { get; set; } = "#7C63FF";
    public string BackgroundColor { get; set; } = "#DCE9F2";
    public string SidebarColor { get; set; } = "#FFFFFF";
    public string ChatBackground { get; set; } = "#F4F8FC";
    public string OutgoingBubbleColor { get; set; } = "#D5EFFF";
    public string IncomingBubbleColor { get; set; } = "#FFFFFF";
    public string TextColor { get; set; } = "#1F2A38";
    public string MutedTextColor { get; set; } = "#60758D";
    public double FontScale { get; set; } = 1.0;
    public int Radius { get; set; } = 14;
}
