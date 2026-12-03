namespace aznews.Helpers
{
    public static class PostLinks
    {
        public static string Build(string title, long id) => $"/post/{id}";
    }
}