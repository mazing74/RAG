using ChatWithFilesRAG.Models;
using ChatWithFilesRAG.Services;
using Microsoft.Extensions.Options;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using Microsoft.SemanticKernel.Embeddings;
using Qdrant.Client;

namespace ChatWithFilesRAG
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllersWithViews();

            builder.Services.Configure<OpenAIOptions>(builder.Configuration.GetSection(OpenAIOptions.SectionName));
            builder.Services.Configure<QdrantOptions>(builder.Configuration.GetSection(QdrantOptions.SectionName));

            builder.Services.AddSingleton(sp =>
            {
                var options = sp.GetRequiredService<IOptions<QdrantOptions>>().Value;
                return new QdrantClient(options.Host, options.Port);
            });

            builder.Services.AddSingleton<ITextEmbeddingGenerationService>(sp =>
            {
                var options = sp.GetRequiredService<IOptions<OpenAIOptions>>().Value;
                return new OpenAITextEmbeddingGenerationService(options.EmbeddingModel, options.ApiKey);
            });

            builder.Services.AddSingleton<EmbeddingService>();
            builder.Services.AddSingleton<VectorDbService>();
            builder.Services.AddSingleton<RagService>();

            builder.Services.AddSingleton(sp =>
            {
                var options = sp.GetRequiredService<IOptions<OpenAIOptions>>().Value;
                var kernel = Kernel.CreateBuilder()
                    .AddOpenAIChatCompletion(options.ChatModel, options.ApiKey)
                    .Build();

                kernel.Plugins.AddFromObject(sp.GetRequiredService<EmbeddingService>());
                kernel.Plugins.AddFromObject(sp.GetRequiredService<VectorDbService>());
                return kernel;
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
            }
            app.UseRouting();

            app.UseAuthorization();

            app.MapStaticAssets();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Rag}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.Run();
        }
    }
}
