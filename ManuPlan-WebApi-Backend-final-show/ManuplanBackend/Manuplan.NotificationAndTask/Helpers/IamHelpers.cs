namespace Manuplan.NotificationAndTask.Helpers
{
    internal class IamUsersResponse
    {
        public List<IamUser> Data { get; set; } = [];
    }

    internal class IamUser
    {
        public Guid   UserId { get; set; }
        public string Name   { get; set; } = string.Empty;
        public string Email  { get; set; } = string.Empty;
        public string Role   { get; set; } = string.Empty;
    }
}
