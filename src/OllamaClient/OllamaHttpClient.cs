namespace OllamaClient;

using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;

using Models;
using Extensions;
using OllamaClient.Exceptions;

/// <inheritdoc cref="IOllamaHttpClient"/>
public class OllamaHttpClient(IHttpClientFactory httpClientFactory) : IOllamaHttpClient
{
    /// <inheritdoc/>
    public async Task<CopyResponse> Copy(CopyRequest copyRequest, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync("api/copy", copyRequest, (response) => new CopyResponse() { IsSuccessful = response!.IsSuccessStatusCode }, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<CreateModelResponse> Create(CreateModelRequest request, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<CreateModelResponse, CreateModelRequest>("api/create", request, null, cancellationToken);
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<CreateModelResponse> Create(CreateModelStreamRequest request, CancellationToken cancellationToken)
    {
        return StreamingPostAsJsonAsync<CreateModelResponse, CreateModelStreamRequest>("create", request, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<DeleteResponse> Delete(DeleteRequest deleteRequest, CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        var request = new HttpRequestMessage(HttpMethod.Delete, "api/delete")
        {
            Content = System.Net.Http.Json.JsonContent.Create(deleteRequest)
        };
        var response = await httpClient.SendAsync(request, cancellationToken);
        return new DeleteResponse { IsSuccessful = response.IsSuccessStatusCode };
    }

    /// <inheritdoc/>
    public async Task<VersionResponse> GetVersion(CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        var response = await httpClient.GetAsync("api/version", cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException(await response.Content.ReadAsStringAsync());
        }

        return (await response.Content.ReadFromJsonAsync<VersionResponse>(cancellationToken))!;
    }

    /// <inheritdoc/>
    public async Task<PsResponse> GetRunningModels(CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        var response = await httpClient.GetAsync("api/ps", cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException(await response.Content.ReadAsStringAsync());
        }

        return (await response.Content.ReadFromJsonAsync<PsResponse>(cancellationToken))!;
    }

    /// <inheritdoc/>
    public async Task<StatusResponse> GetStatus(CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        var response = await httpClient.GetAsync("api/status", cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException(await response.Content.ReadAsStringAsync());
        }

        return (await response.Content.ReadFromJsonAsync<StatusResponse>(cancellationToken))!;
    }

    /// <inheritdoc/>
    public async Task<bool> BlobExists(string digest, CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        using var request = new HttpRequestMessage(HttpMethod.Head, $"api/blobs/{digest}");
        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException($"HEAD api/blobs/{digest} failed with {(int)response.StatusCode} {response.ReasonPhrase}");
        }

        return true;
    }

    /// <inheritdoc/>
    public async Task PushBlob(string digest, Stream content, CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        using var body = new StreamContent(content);
        var response = await httpClient.PostAsync($"api/blobs/{digest}", body, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException(await response.Content.ReadAsStringAsync());
        }
    }

    /// <inheritdoc/>
    public async Task<GenerateResponse> Generate(GenerateRequest request, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<GenerateResponse, GenerateRequest>("api/generate", request, null, cancellationToken);
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<GenerateResponse> Generate(GenerateStreamRequest request, CancellationToken cancellationToken)
    {
        return StreamingPostAsJsonAsync<GenerateResponse, GenerateStreamRequest>("generate", request, cancellationToken);
    }

    /// <inheritdoc/>
    [Obsolete("Use Embed(EmbedRequest, CancellationToken) instead. The /api/embeddings endpoint is legacy and does not support batch input.")]
    public async Task<EmbeddingsResponse> GetEmbeddings(EmbeddingsRequest embeddingsRequest, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<EmbeddingsResponse, EmbeddingsRequest>("api/embeddings", embeddingsRequest, default, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<EmbedResponse> Embed(EmbedRequest embedRequest, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<EmbedResponse, EmbedRequest>("api/embed", embedRequest, default, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<GetModelsResponse> GetModels(CancellationToken cancellationToken)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        var response = await httpClient.GetAsync($"api/tags", cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException(await response.Content.ReadAsStringAsync());
        }

        return (await response.Content.ReadFromJsonAsync<GetModelsResponse>(cancellationToken))!;
    }

    /// <inheritdoc/>
    public async Task<PullResponse> Pull(PullRequest pullRequest, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<PullResponse, PullRequest>("api/pull", pullRequest, null, cancellationToken);
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<PullResponse> Pull(PullStreamRequest pullRequest, CancellationToken cancellationToken)
    {
        return StreamingPostAsJsonAsync<PullResponse, PullStreamRequest>("pull", pullRequest, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<PushResponse> Push(PushRequest pushRequest, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<PushResponse, PushRequest>("api/push", pushRequest, null, cancellationToken);
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<PushResponse> Push(PushStreamRequest pushRequest, CancellationToken cancellationToken)
    {
        return StreamingPostAsJsonAsync<PushResponse, PushStreamRequest>("push", pushRequest, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<ChatResponse> SendChat(ChatRequest chatRequest, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<ChatResponse, ChatRequest>("api/chat", chatRequest, default, cancellationToken);
    }

    /// <inheritdoc/>
    public IAsyncEnumerable<ChatResponse> SendChat(ChatStreamRequest chatRequest, CancellationToken cancellationToken)
    {
        return StreamingPostAsJsonAsync<ChatResponse, ChatStreamRequest>("chat", chatRequest, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<ShowResponse> Show(ShowRequest showRequest, CancellationToken cancellationToken)
    {
        return await PostAsJsonAsync<ShowResponse, ShowRequest>("api/show", showRequest, null, cancellationToken);
    }

    /// <inheritdoc/>
    public Task<SystemOneResponse> SystemOne(SystemOneRequest request, CancellationToken cancellationToken)
    {
        return PostAsJsonAsync<SystemOneResponse, SystemOneRequest>("v1/systemone", request, cancellationToken: cancellationToken);
    }

    private async Task<TResult> PostAsJsonAsync<TResult, TRequest>(string path, TRequest value, Func<HttpResponseMessage, TResult>? factory = null, CancellationToken cancellationToken = default)
    {
        using var httpClient = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        using var response = await httpClient.PostAsJsonAsync(path, value, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException(await response.Content.ReadAsStringAsync(cancellationToken));
        }

        return (factory != null ? factory(response) : (await response.Content.ReadFromJsonAsync<TResult>(cancellationToken))!);
    }

    private async IAsyncEnumerable<TResult> StreamingPostAsJsonAsync<TResult, TRequest>(string action, TRequest request, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    where TRequest : StreamingRequest
    {
        using var client = httpClientFactory.CreateClient(nameof(OllamaHttpClient));
        var response = await client.PostAsJsonAsync($"api/{action}", request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new OllamaException(await response.Content.ReadAsStringAsync());
        }

        await foreach (var value in response.Content.ReadFromNdjsonAsync<TResult>(cancellationToken))
        {
            yield return value;
        }
    }
}
