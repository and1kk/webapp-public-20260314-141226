namespace WebApiP33.Hubs;

public static class HubGroups
{
    public static string User(string userId) => $"user:{userId}";
    public static string Chat(string chatId) => $"chat:{chatId}";
    public static string Channel(string channelId) => $"channel:{channelId}";
}
