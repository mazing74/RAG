using ChatWithFilesRAG.Models;
using ChatWithFilesRAG.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChatWithFilesRAG.Controllers;

public class RagController : Controller
{
    private readonly RagService _ragService;

    public RagController(RagService ragService)
    {
        _ragService = ragService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(new RagViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(RagViewModel model, CancellationToken cancellationToken)
    {
        var result = await _ragService.ProcessAsync(model.UploadFile, model.Question, cancellationToken).ConfigureAwait(false);
        model.Answer = result.Answer;
        model.ErrorMessage = result.ErrorMessage;
        model.ChunksIndexed = result.ChunksIndexed;
        model.RetrievedChunks = result.RetrievedChunks.ToList();

        return View(model);
    }
}
