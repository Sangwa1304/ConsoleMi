namespace ConsoleMi.ConsoleMiCorps;

// Variables Constantes
public static class Infomations
{
    public static class FoldersUser
    {
        public static string Home { get => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); }
        public static string Downloads { get => Home +  "\\Downloads"; }
        public static string Documents { get => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments); }
        public static string Desktop { get => Environment.GetFolderPath(Environment.SpecialFolder.Desktop); }
        public static string Music { get => Environment.GetFolderPath(Environment.SpecialFolder.MyMusic); }
        public static string Pictures { get => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures); }
        public static string Movies { get => Environment.GetFolderPath(Environment.SpecialFolder.MyVideos); }
    }
}
