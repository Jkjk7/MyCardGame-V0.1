/// <summary>
/// Chapter1 资源路径。当前仅支持 chapter1，后续新章节可扩展映射规则。
/// </summary>
public static class ChapterPaths
{
    public const string Id = "chapter1";
    public const string ResourceRoot = "Run/Chapter1";

    public static string ChapterConfig => $"{ResourceRoot}/chapter";
    public static string CardPool => $"{ResourceRoot}/card_pool";
    public static string Events => $"{ResourceRoot}/events";
    public static string Relics => $"{ResourceRoot}/relics";

    public static bool IsSupported(string chapterId) =>
        string.IsNullOrWhiteSpace(chapterId) || chapterId == Id;
}
