# 📄 Chat With Files — RAG (Retrieval-Augmented Generation)

A lightweight **ASP.NET Core MVC** web application that lets you upload a document (`.txt` or `.docx`), automatically indexes its content into a vector database, and lets you **ask natural-language questions about it** — with answers grounded strictly in the uploaded content.

Built with **Microsoft Semantic Kernel**, **OpenAI** (chat + embeddings), and **Qdrant** as the vector store.

---

## 🚀 Live Repository
🔗 **GitHub:** [github.com/mazing74/RAG](https://github.com/mazing74/RAG)

> Live demo / deployed URL: _add link here once deployed_

---

## 🧠 What This Project Does

1. **Upload** a `.txt` or `.docx` file through a simple web form.
2. The file is **split into overlapping text chunks** (300 characters, 50-character overlap) to preserve context across boundaries.
3. Each chunk is converted into a **vector embedding** using OpenAI's `text-embedding-3-small` model.
4. Embeddings are stored in a **Qdrant** vector database collection.
5. When a question is asked, it is embedded the same way, and the **top-3 most similar chunks** are retrieved from Qdrant (cosine similarity).
6. The retrieved chunks are injected into a **prompt template** and sent to an OpenAI chat model (`gpt-4o-mini`) via Semantic Kernel, which is instructed to **answer only from the provided context** — reducing hallucination.
7. The answer, along with the retrieved source chunks, is displayed back to the user.

This is a classic **RAG (Retrieval-Augmented Generation)** pipeline: *Chunk → Embed → Store → Retrieve → Generate*.

---

## 🏗️ Architecture

```
User Upload (.txt / .docx)
        │
        ▼
 RagController (MVC)
        │
        ▼
   RagService  ──────────────► Chunking (300 chars, 50 overlap)
        │
        ├──► EmbeddingService ──► OpenAI Embeddings API (text-embedding-3-small)
        │
        ├──► VectorDbService  ──► Qdrant (vector storage + cosine similarity search)
        │
        └──► Semantic Kernel  ──► OpenAI Chat API (gpt-4o-mini) — context-grounded answer
```

---

## 🛠️ Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core MVC (.NET 10) |
| AI Orchestration | Microsoft Semantic Kernel 1.30 |
| LLM & Embeddings | OpenAI (`gpt-4o-mini`, `text-embedding-3-small`) |
| Vector Database | Qdrant (via `Qdrant.Client`) |
| Document Parsing | `DocumentFormat.OpenXml` (for `.docx` extraction) |
| Frontend | Razor Views + Bootstrap + jQuery |

---

## 📂 Project Structure

```
RAG/
├── Controllers/
│   ├── HomeController.cs
│   └── RagController.cs          # Upload + Q&A endpoint
├── Services/
│   ├── RagService.cs             # Core RAG pipeline (chunk → embed → store → retrieve → answer)
│   ├── EmbeddingService.cs       # Wraps OpenAI embedding generation
│   └── VectorDbService.cs        # Qdrant collection management & similarity search
├── Models/
│   ├── ChunkRecord.cs            # Text chunk + vector representation
│   ├── OpenAIOptions.cs          # OpenAI configuration (API key, models)
│   ├── QdrantOptions.cs          # Qdrant connection configuration
│   ├── RagResult.cs              # Answer + retrieved chunks + status
│   └── RagViewModel.cs           # Form-binding model for the UI
├── Views/
│   └── Rag/Index.cshtml          # Upload form + Q&A UI
├── Program.cs                    # DI setup: Semantic Kernel, OpenAI, Qdrant
└── appsettings.json
```

---

## ⚙️ Setup & Run Locally

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A running **Qdrant** instance (locally via Docker, or [Qdrant Cloud](https://qdrant.tech/))
- An **OpenAI API key**

### 1. Clone the repository
```bash
git clone https://github.com/mazing74/RAG.git
cd RAG/RAG
```

### 2. Run Qdrant locally (Docker)
```bash
docker run -p 6333:6333 -p 6334:6334 qdrant/qdrant
```

### 3. Configure secrets (never commit your API key!)
```bash
dotnet user-secrets init
dotnet user-secrets set "OpenAI:ApiKey" "your-openai-api-key"
```

### 4. Run the app
```bash
dotnet run
```

Then open the local URL shown in the console and upload a `.txt` or `.docx` file to start asking questions.

---

## 🔒 Security Notes
- API keys are **not** stored in `appsettings.json` — use **User Secrets** locally or **environment variables** / a secret manager in production.
- Only `.txt` and `.docx` files are accepted for upload.

---

## 📌 Possible Improvements
- [ ] Support additional file types (PDF, Markdown)
- [ ] Add conversation history / multi-turn chat
- [ ] Persist uploaded documents metadata (source tracking per chunk)
- [ ] Add Docker Compose for one-command setup (app + Qdrant)
- [ ] Add authentication for multi-user document isolation

---

## 📜 License
_Add your preferred license here (e.g., MIT)._
