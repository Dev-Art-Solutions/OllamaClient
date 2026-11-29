namespace OllamaClient.Models;

using System.Text.Json.Serialization;

/// <summary>
/// Thinking controls advertised by a model in <c>/api/show</c>.
/// </summary>
public class ModelThinking
{
    /// <summary>
    /// Boolean controls and named effort levels accepted by the model.
    /// </summary>
    [JsonPropertyName("values")]
    public List<ThinkValue> Values { get; set; } = [];

    /// <summary>
    /// The value Ollama uses when a request omits <c>think</c>.
    /// </summary>
    [JsonPropertyName("default")]
    public ThinkValue Default { get; set; }
}
