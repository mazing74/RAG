namespace ChatWithFilesRAG.Models;

public class RagResult
{
    public string? Answer { get; set; }

    public string? ErrorMessage { get; set; }

    public int? ChunksIndexed { get; set; }

    public IReadOnlyList<string> RetrievedChunks { get; set; } = [];
}
