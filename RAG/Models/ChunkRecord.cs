namespace ChatWithFilesRAG.Models;

public class ChunkRecord
{
    public required string Text { get; init; }

    public required float[] Vector { get; init; }
}
