namespace assignment
{
    public static class Session
    {
        public static string CurrentRole { get; set; }
        public static string CurrentUsername { get; set; }
        // optional store for UserID when logging in from DB
        public static string CurrentUserId { get; set; }
    }
}
