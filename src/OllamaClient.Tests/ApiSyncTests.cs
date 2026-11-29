namespace OllamaClient.Tests;

using System.Net;
using System.Text;
using System.Text.Json;
using Moq;
using OllamaClient.Models;

/// <summary>
/// Wire-format checks for the fields and endpoints added to match the Ollama API as of v0.40.
/// Payloads use live captures where noted and fixtures for specific API behavior.
/// </summary>
public class ApiSyncTests
{
    [Fact]
    public void ChatResponseParsesDoneReasonLogprobsAndCachedCount()
    {
        // Captured from Ollama with "logprobs": true, "top_logprobs": 2.
        const string json = """
        {"model":"qwen2.5:0.5b","created_at":"2026-10-12T13:06:57.2871448Z","message":{"role":"assistant","content":"Hello!"},"done":true,"done_reason":"length","logprobs":[{"token":"Hello","logprob":-0.05254403129220009,"bytes":[72,101,108,108,111],"top_logprobs":[{"token":"Hello","logprob":-0.05254403129220009,"bytes":[72,101,108,108,111]},{"token":"Hi","logprob":-3.212080478668213,"bytes":[72,105]}]},{"token":"!","logprob":-0.008427867665886879,"bytes":[33],"top_logprobs":[{"token":"!","logprob":-0.008427867665886879,"bytes":[33]},{"token":",","logprob":-5.259746074676514,"bytes":[44]}]}],"total_duration":205137900,"load_duration":6356300,"prompt_eval_count":31,"prompt_eval_cached_count":30,"prompt_eval_duration":189907000,"eval_count":2,"eval_duration":4935000}
        """;

        var response = JsonSerializer.Deserialize<ChatResponse>(json)!;

        Assert.Equal("length", response.DoneReason);
        Assert.Equal(30, response.PromptEvalCachedCount);
        Assert.Equal(2, response.Logprobs!.Count);
        Assert.Equal("Hello", response.Logprobs[0].Token);
        Assert.Equal([72, 101, 108, 108, 111], response.Logprobs[0].Bytes!);
        Assert.Equal("Hi", response.Logprobs[0].TopLogprobs![1].Token);
    }

    [Fact]
    public void ChatResponseReadsThinkingAndToolCallIdsFromTheMessage()
    {
        const string json = """
        {"model":"m","created_at":"2026-10-12T13:00:00Z","message":{"role":"assistant","content":"","thinking":"The user wants the weather.","tool_calls":[{"id":"call_1","function":{"index":0,"name":"get_weather","arguments":{"city":"Sofia"}}}]},"done":true}
        """;

        var response = JsonSerializer.Deserialize<ChatResponse>(json)!;

        Assert.Equal("The user wants the weather.", response.Message!.Thinking);
#pragma warning disable CS0618 // the obsolete top-level property must forward to the message
        Assert.Equal("The user wants the weather.", response.Thinking);
#pragma warning restore CS0618
        var call = Assert.Single(response.Message.ToolCalls!);
        Assert.Equal("call_1", call.Id);
        Assert.Equal(0, call.Function.Index);
        Assert.Equal("Sofia", call.Function.Arguments.GetProperty("city").GetString());
    }

    [Fact]
    public void RunningModelParsesContextLength()
    {
        // Captured from GET /api/ps.
        const string json = """
        {"models":[{"name":"ornith-1.5:35b","model":"ornith-1.5:35b","size":23210376556,"digest":"9f3b89b2521908dd2e6f7a11fa368e62c8f89e1075f22604e4d1a76dd1240fcc","details":{"parent_model":"","format":"gguf","family":"qwen35moe","families":["qwen35moe"],"parameter_size":"35.5B","quantization_level":"Q4_K_M"},"expires_at":"2026-10-12T16:11:57.5455997+03:00","size_vram":22257032231,"context_length":65536}]}
        """;

        var model = Assert.Single(JsonSerializer.Deserialize<PsResponse>(json)!.Models);

        Assert.Equal(65536, model.ContextLength);
        Assert.Equal("", model.Details!.ParentModel);
    }

    [Fact]
    public void LegacyEmbeddingsResponseReadsTheEmbeddingField()
    {
        // /api/embeddings answers with "embedding" (singular); reading "embeddings" left the vector empty.
        const string json = """{"embedding":[0.39,0.44,-4.29]}""";

        var response = JsonSerializer.Deserialize<EmbeddingsResponse>(json)!;

        Assert.Equal(3, response.Embedding.Length);
    }

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public void ThinkSerializesABoolean(bool think, string expected)
    {
        var json = JsonSerializer.SerializeToElement(new ChatRequest { Model = "m", Think = think });

        Assert.Equal(expected, json.GetProperty("think").GetRawText());
    }

    [Fact]
    public void ThinkSerializesAnEffortLevel()
    {
        var json = JsonSerializer.SerializeToElement(new GenerateRequest { Model = "m", Think = ThinkValue.High });

        Assert.Equal("high", json.GetProperty("think").GetString());
    }

    [Fact]
    public void UnsetThinkAndNewOptionalFieldsAreOmitted()
    {
        var json = JsonSerializer.SerializeToElement(new ChatRequest { Model = "m" });

        foreach (var name in new[] { "think", "truncate", "shift", "logprobs", "top_logprobs" })
        {
            Assert.False(json.TryGetProperty(name, out _), $"{name} should be omitted when unset");
        }
    }

    [Fact]
    public void CreateRequestSendsModelAndFromWithoutTheLegacyFields()
    {
        var json = JsonSerializer.SerializeToElement(new CreateModelRequest
        {
            Model = "mario",
            From = "llama3.2",
            System = "You are Mario.",
            Parameters = new() { ["temperature"] = 0.2 },
        });

        Assert.Equal("mario", json.GetProperty("model").GetString());
        Assert.Equal("llama3.2", json.GetProperty("from").GetString());
        Assert.Equal(0.2, json.GetProperty("parameters").GetProperty("temperature").GetDouble());
        Assert.False(json.TryGetProperty("name", out _));
        Assert.False(json.TryGetProperty("modelfile", out _));
    }

    [Fact]
    public async Task GetStatusReadsCloudStatus()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{"cloud":{"disabled":false,"source":"none"}}""");

        var status = await CreateClient(handler).GetStatus(default);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("/api/status", handler.Path);
        Assert.False(status.Cloud.Disabled);
        Assert.Equal("none", status.Cloud.Source);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, true)]
    [InlineData(HttpStatusCode.NotFound, false)]
    public async Task BlobExistsSendsHeadAndMapsTheStatus(HttpStatusCode status, bool expected)
    {
        var handler = new RecordingHandler(status, "");

        var exists = await CreateClient(handler).BlobExists("sha256:abc", default);

        Assert.Equal(HttpMethod.Head, handler.Method);
        Assert.Equal("/api/blobs/sha256:abc", handler.Path);
        Assert.Equal(expected, exists);
    }

    [Fact]
    public async Task PushBlobPostsTheContent()
    {
        var handler = new RecordingHandler(HttpStatusCode.Created, "");

        await CreateClient(handler).PushBlob("sha256:abc", new MemoryStream(Encoding.UTF8.GetBytes("GGUF")), default);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("/api/blobs/sha256:abc", handler.Path);
        Assert.Equal("GGUF", handler.Body);
    }

    [Fact]
    public async Task PushBlobThrowsOnADigestMismatch()
    {
        var handler = new RecordingHandler(HttpStatusCode.BadRequest, """{"error":"digest mismatch"}""");

        await Assert.ThrowsAsync<Exceptions.OllamaException>(
            () => CreateClient(handler).PushBlob("sha256:abc", new MemoryStream([1]), default));
    }

    [Fact]
    public async Task ShowReadsThinkingControlsTemplateSourceAndVoices()
    {
        const string json = """
        {"thinking":{"values":[false,true,"high"],"default":"high"},
         "template_source":"gguf_chat_template","voices":["voice_a","voice_b"]}
        """;
        var handler = new RecordingHandler(HttpStatusCode.OK, json);

        var show = await CreateClient(handler).Show(new ShowRequest { Model = "m" }, default);

        Assert.Equal("/api/show", handler.Path);
        Assert.Equal("gguf_chat_template", show.TemplateSource);
        Assert.Equal(["voice_a", "voice_b"], show.Voices);
        var thinking = Assert.IsType<ModelThinking>(show.Thinking);
        Assert.Equal<ThinkValue>([false, true, ThinkValue.High], thinking.Values);
        Assert.Equal(ThinkValue.High, thinking.Default);
    }

    [Fact]
    public void ShowParsesOlderResponsesWithoutNewMetadata()
    {
        var show = JsonSerializer.Deserialize<ShowResponse>("""{"capabilities":["completion"]}""")!;

        Assert.Equal("completion", Assert.Single(show.Capabilities!));
        Assert.Null(show.Thinking);
        Assert.Null(show.TemplateSource);
        Assert.Null(show.Voices);
    }

    [Fact]
    public async Task SystemOnePostsNamedQuestionsAndReadsTheirAnswers()
    {
        const string json = """
        {
            "model":"nimble",
            "answers":{
                "category":{"type":"choice","choice":"general","probabilities":{"general":1,"other":0},"confidence":1},
                "urgent":{"type":"noul","noul":0},
                "severity":{"type":"score","score":0.25,"legend":{"0":"low","1":"high"},"probabilities":{"0":0.75,"1":0.25},"confidence":0.2}
            },
            "usage":{"input_tokens":42,"output_tokens":3},
            "prompt_eval_cached_count":7
        }
        """;
        var handler = new RecordingHandler(HttpStatusCode.OK, json);
        IOllamaHttpClient client = CreateClient(handler);
        var request = new SystemOneRequest
        {
            Model = "nimble",
            State = JsonSerializer.SerializeToElement(new { subject = "Test ticket" }),
            KeepAlive = JsonSerializer.SerializeToElement(0),
            Questions = new()
            {
                ["category"] = new()
                {
                    Type = "choice",
                    Instructions = JsonSerializer.SerializeToElement("Choose a category."),
                    Criteria = JsonSerializer.SerializeToElement(new { general = "General question", other = (string?)null }),
                },
                ["urgent"] = new()
                {
                    Type = "noul",
                    Instructions = JsonSerializer.SerializeToElement("Is the ticket urgent?"),
                },
                ["severity"] = new()
                {
                    Type = "score",
                    Instructions = JsonSerializer.SerializeToElement("Rate the severity."),
                    Criteria = JsonSerializer.SerializeToElement(new[] { "low", "high" }),
                },
            },
        };

        var result = await client.SystemOne(request, default);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("/v1/systemone", handler.Path);
        using var body = JsonDocument.Parse(handler.Body!);
        var root = body.RootElement;
        Assert.Equal("nimble", root.GetProperty("model").GetString());
        Assert.Equal("Test ticket", root.GetProperty("state").GetProperty("subject").GetString());
        Assert.Equal(0, root.GetProperty("keep_alive").GetInt32());
        Assert.False(root.TryGetProperty("images", out _));
        var questions = root.GetProperty("questions");
        Assert.Equal(JsonValueKind.Null, questions.GetProperty("category").GetProperty("criteria").GetProperty("other").ValueKind);
        Assert.False(questions.GetProperty("urgent").TryGetProperty("criteria", out _));
        Assert.Equal("high", questions.GetProperty("severity").GetProperty("criteria")[1].GetString());

        Assert.Equal("nimble", result.Model);
        Assert.Equal("general", result.Answers["category"].Choice);
        Assert.Equal(1d, result.Answers["category"].Probabilities!["general"]);
        Assert.Equal(0d, result.Answers["urgent"].Noul);
        Assert.Equal(0.25, result.Answers["severity"].Score);
        Assert.Equal("high", result.Answers["severity"].Legend!["1"]);
        Assert.Equal(42, result.Usage.InputTokens);
        Assert.Equal(3, result.Usage.OutputTokens);
        Assert.Equal(7, result.PromptEvalCachedCount);
    }

    private static OllamaHttpClient CreateClient(HttpMessageHandler handler)
    {
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>()))
            .Returns(() => new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("http://localhost:11434/") });
        return new OllamaHttpClient(factory.Object);
    }

    private sealed class RecordingHandler(HttpStatusCode status, string responseBody) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }

        public string? Path { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Path = request.RequestUri!.AbsolutePath;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(responseBody, Encoding.UTF8, "application/json") };
        }
    }
}
