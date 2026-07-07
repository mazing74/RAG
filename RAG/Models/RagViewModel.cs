using Microsoft.AspNetCore.Http;

namespace ChatWithFilesRAG.Models;

public class RagViewModel
{
    public IFormFile? UploadFile { get; set; }

    public string? Question { get; set; }

    public string? Answer { get; set; }

    public string? ErrorMessage { get; set; }

    public int? ChunksIndexed { get; set; }

    public List<string> RetrievedChunks { get; set; } = [];
}
