using ChatWithFilesRAG.Models;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.SemanticKernel;

namespace ChatWithFilesRAG.Services;

public class RagService
{
    private const int ChunkSize = 300;
    private const int ChunkOverlap = 50;
    private const int TopK = 3;

    private readonly EmbeddingService _embeddingService;
    private readonly VectorDbService _vectorDbService;
    private readonly Kernel _kernel;

    public RagService(EmbeddingService embeddingService, VectorDbService vectorDbService, Kernel kernel)
    {
        _embeddingService = embeddingService;
        _vectorDbService = vectorDbService;
        _kernel = kernel;
    }

    public async Task<RagResult> ProcessAsync(IFormFile? uploadFile, string? question, CancellationToken cancellationToken)
    {
        var result = new RagResult();

        try
        {
            if (uploadFile != null)
            {
                if (uploadFile.Length == 0)
                {
                    result.ErrorMessage = "The uploaded file is empty.";
                    return result;
                }

                if (!IsSupportedFile(uploadFile))
                {
                    result.ErrorMessage = "Only .txt or .docx files are supported.";
                    return result;
                }

                var content = await ReadFileAsync(uploadFile, cancellationToken).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(content))
                {
                    result.ErrorMessage = "The uploaded file has no readable content.";
                    return result;
                }

                var chunks = ChunkText(content);
                var records = new List<ChunkRecord>(chunks.Count);
                foreach (var chunk in chunks)
                {
                    var embedding = await _embeddingService.GenerateEmbeddingAsync(chunk, cancellationToken).ConfigureAwait(false);
                    records.Add(new ChunkRecord { Text = chunk, Vector = embedding });
                }

                await _vectorDbService.UpsertChunksAsync(records, cancellationToken).ConfigureAwait(false);
                result.ChunksIndexed = records.Count;
            }

            if (string.IsNullOrWhiteSpace(question))
            {
                result.ErrorMessage = "Please enter a question.";
                return result;
            }

            var questionEmbedding = await _embeddingService.GenerateEmbeddingAsync(question, cancellationToken).ConfigureAwait(false);
            var retrievedChunks = await _vectorDbService.SearchAsync(questionEmbedding, TopK, cancellationToken).ConfigureAwait(false);
            retrievedChunks = retrievedChunks.Distinct(StringComparer.Ordinal).ToList();

            if (retrievedChunks.Count == 0)
            {
                result.ErrorMessage = "No relevant content was found. Upload a text file first.";
                return result;
            }

            result.RetrievedChunks = retrievedChunks;
            var context = string.Join("\n\n---\n\n", retrievedChunks);

            var systemPrompt = string.Join("\n", new[]
            {
                "Answer using only the provided context.",
                "If the answer is not in the context, say you do not know.",
                "Keep responses concise and direct.",
                "Use bullet points when listing items.",
                "Do not include any external links."
            });
            var prompt = "System:\n{{$system}}\n\nContext:\n{{$context}}\n\nQuestion:\n{{$question}}\n\nAnswer:";
            var function = _kernel.CreateFunctionFromPrompt(prompt);
            var kernelResult = await _kernel.InvokeAsync(
                function,
                new KernelArguments
                {
                    ["system"] = systemPrompt,
                    ["context"] = context,
                    ["question"] = question
                },
                cancellationToken).ConfigureAwait(false);

            result.Answer = kernelResult.GetValue<string>()?.Trim();
            if (string.IsNullOrWhiteSpace(result.Answer))
            {
                result.ErrorMessage = "The model did not return an answer.";
            }
        }
        catch (Exception ex)
        {
            result.ErrorMessage = $"An error occurred: {ex.Message}";
        }

        return result;
    }

    private static async Task<string> ReadFileAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName);
        if (string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase))
        {
            await using var stream = file.OpenReadStream();
            using var document = WordprocessingDocument.Open(stream, false);
            var body = document.MainDocumentPart?.Document?.Body;
            if (body is null)
            {
                return string.Empty;
            }

            var paragraphs = body.Descendants<Paragraph>()
                .Select(p => p.InnerText)
                .Where(text => !string.IsNullOrWhiteSpace(text));

            return string.Join(Environment.NewLine, paragraphs);
        }

        await using var textStream = file.OpenReadStream();
        using var reader = new StreamReader(textStream);
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }

    private static bool IsSupportedFile(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        return string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".docx", StringComparison.OrdinalIgnoreCase);
    }

    private static List<string> ChunkText(string text)
    {
        var chunks = new List<string>();
        var index = 0;

        while (index < text.Length)
        {
            var length = Math.Min(ChunkSize, text.Length - index);
            var chunk = text.Substring(index, length).Trim();
            if (!string.IsNullOrWhiteSpace(chunk))
            {
                chunks.Add(chunk);
            }

            if (index + length >= text.Length)
            {
                break;
            }

            index += ChunkSize - ChunkOverlap;
        }

        return chunks;
    }
}
